using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace CodexOverture
{
    internal interface ISkinPage
    {
        // evaluateNow false only re-registers the script for later page loads; the page
        // already shows the change (used for the strength slider).
        Task ApplySkinAsync(Preferences preferences, bool evaluateNow);

        Task SendMenuStateAsync(object state);

        // dataUrl is null when no preview could be made.
        Task SendPreviewAsync(string id, string dataUrl);

        // Sends a video into the page for the hover preview and the loop control. A null path
        // tells the page the video is not coming.
        Task SendVideoAsync(string id, string videoPath);
    }

    // Handles requests from the 「皮肤」 menu. The page never touches files.
    internal sealed class MenuController
    {
        private readonly AssetLibrary library;
        private readonly ISkinPage page;
        private readonly Func<IntPtr> codexWindow;
        // The picker's modal loop keeps handling page messages: a second click on 导入 would open a
        // second picker inside the first.
        private bool picking;
        private readonly Thumbnails thumbnails;

        internal MenuController(AssetLibrary library, ISkinPage page, Func<IntPtr> codexWindow)
        {
            this.library = library;
            this.page = page;
            this.codexWindow = codexWindow;
            thumbnails = new Thumbnails(library);
        }

        internal static Dictionary<string, object> BuildState(AssetLibrary library, Preferences preferences, string notice)
        {
            return new Dictionary<string, object>
            {
                { "backgrounds", BackgroundItems(library.Ordered(false, preferences), preferences) },
                { "intros", IntroItems(library, library.Ordered(true, preferences), preferences) },
                { "background", preferences.Background },
                { "intro", preferences.Intro },
                { "strength", preferences.Strength },
                { "layout", preferences.Layout },
                { "message", notice ?? "" }
            };
        }

        internal async Task HandleAsync(IDictionary<string, object> message)
        {
            string type = Json.Str(message, "type");
            // Hovering needs no settings. Reading them first could fail (settings.json held by
            // another program), and the page would wait for a video answer that never came.
            if (type == "preview")
            {
                await SendPreviewAsync(Json.Str(message, "id"), Json.Str(message, "kind") == "intro");
                return;
            }
            if (type == "video")
            {
                await SendVideoAnswerAsync(Json.Str(message, "id"), Json.Str(message, "kind") == "intro");
                return;
            }
            string notice = "";
            try
            {
                Preferences preferences = library.Load();
                switch (type)
                {
                    case "menu-ready":
                        break;
                    case "menu-open":
                        library.PruneCache();
                        break;
                    case "reorder":
                    {
                        // The page already shows the new order.
                        object ids;
                        message.TryGetValue("ids", out ids);
                        var list = ids as object[] ?? new object[0];
                        library.SetOrder(Json.Str(message, "kind") == "intro", list.Select(id => id as string));
                        return;
                    }
                    case "loop":
                    {
                        // The page already shows the value; only failures come back as a notice.
                        double? frame = Json.Num(message, "frame");
                        library.SetLoopFrame(Json.Str(message, "id"), frame.HasValue ? (int)Math.Round(frame.Value) : 0);
                        return;
                    }
                    case "select-background":
                    {
                        string id = Json.Str(message, "id");
                        string path = id == null ? null : library.Resolve(id, false);
                        if (id != null && path == null)
                        {
                            notice = "找不到这张背景图。";
                            break;
                        }
                        // Only imports check the size; a file copied into the folder by hand is
                        // listed too, and could not be sent into the page.
                        if (path != null && AssetLibrary.TooBig(path))
                        {
                            notice = "这个背景超过 128 MB，用不了。";
                            break;
                        }
                        preferences.Background = id;
                        library.Save(preferences);
                        notice = await ApplyKeptAsync(id == null
                            ? "已改为「无」，但背景这次没能撤下，下次打开 Codex 时会恢复原样。"
                            : "背景已选好，但这次没能显示出来，下次打开 Codex 时会再试。");
                        break;
                    }
                    case "wallpaper-missing":
                        // The page reloaded and lost its background file; send it again. Nobody asked
                        // for this, so a failure is only logged.
                        await ApplyKeptAsync("");
                        return;
                    case "layout":
                        preferences.Layout = Json.Str(message, "value");
                        library.Save(preferences);
                        notice = await ApplyKeptAsync("铺满方式已保存，但这次没能显示出来，下次打开 Codex 时会再试。");
                        break;
                    case "strength":
                    {
                        // Each background keeps its own strength; the page names which one.
                        string id = Json.Str(message, "id") ?? preferences.Background;
                        double? value = Json.Num(message, "value");
                        if (id == null || !value.HasValue || library.Resolve(id, false) == null) break;
                        preferences.Strengths[id] = value.Value;
                        library.Save(preferences);
                        await page.ApplySkinAsync(library.Load(), false);
                        // The page already shows the value; a new state would rebuild the slider
                        // under the user's next drag or key press.
                        return;
                    }
                    case "select-intro":
                    {
                        string id = Json.Str(message, "id");
                        string path = id == null ? null : library.Resolve(id, true);
                        if (id != null && path == null)
                        {
                            notice = "找不到这个开场动画。";
                            break;
                        }
                        if (path != null && AssetLibrary.TooBig(path))
                        {
                            notice = "这个开场动画超过 128 MB，用不了。";
                            break;
                        }
                        preferences.Intro = id;
                        library.Save(preferences);
                        break;
                    }
                    case "import-background":
                        notice = Import(false);
                        break;
                    case "import-intro":
                        notice = Import(true);
                        break;
                    case "rename-background":
                    case "rename-intro":
                        // The page holds the image itself, not its file name: nothing to re-apply.
                        notice = "已改名为「" + library.Rename(Json.Str(message, "id"), Json.Str(message, "name"),
                            type == "rename-intro").DisplayName + "」。";
                        break;
                    case "delete-background":
                    case "delete-intro":
                    {
                        bool video = type == "delete-intro";
                        string id = Json.Str(message, "id");
                        string name = library.List(video).Where(asset => asset.RelativePath == id)
                            .Select(asset => asset.DisplayName).FirstOrDefault();
                        bool wasSelected = string.Equals(video ? preferences.Intro : preferences.Background, id,
                            StringComparison.OrdinalIgnoreCase);
                        library.Delete(id, video);
                        notice = "已删除「" + (name ?? id) + "」。";
                        // Deleted either way; the page may just not show Codex's own look yet.
                        if (wasSelected && !video) notice += await ApplyKeptAsync("背景这次没能撤下，下次打开 Codex 时会恢复原样。");
                        break;
                    }
                    default:
                        return;
                }
            }
            catch (InvalidDataException error)
            {
                notice = error.Message;
            }
            catch (Exception error)
            {
                // Our own messages are Chinese and name no paths; the system's may be English, hold a
                // full path, or come from the page connection. The log keeps the details.
                Log.Write("menu request " + Json.Str(message, "type") + " failed: " + error);
                notice = Explain(error);
            }
            // A state always goes back: the page shows a choice before it is confirmed, and only this
            // corrects it. Settings that cannot be read now are reported, and the lists still come
            // from the folders.
            Preferences current;
            try { current = library.Load(); }
            catch (Exception error)
            {
                Log.Write("reading settings for the menu failed: " + error.Message);
                if (notice.Length == 0) notice = Explain(error);
                current = new Preferences();
            }
            await page.SendMenuStateAsync(BuildState(library, current, notice));
        }

        internal static string Explain(Exception error)
        {
            var missing = error as FileNotFoundException;
            if (missing != null && missing.FileName == null) return error.Message;
            if (error is UnauthorizedAccessException) return "没有权限读写这个文件，操作没有完成。";
            if (error is PathTooLongException) return "文件名或文件夹路径太长，操作没有完成。";
            if (error is FileNotFoundException || error is DirectoryNotFoundException) return "找不到这个文件，操作没有完成。";
            if (error is IOException)
            {
                switch (error.HResult & 0xFFFF)
                {
                    case 32: // ERROR_SHARING_VIOLATION
                    case 33: // ERROR_LOCK_VIOLATION
                        return "文件正被其他程序使用，请稍后再试。";
                    case 39: // ERROR_HANDLE_DISK_FULL
                    case 112: // ERROR_DISK_FULL
                        return "磁盘空间不够，操作没有完成。";
                }
                return "读写文件时出了问题，操作没有完成。";
            }
            return "操作没有完成，请再试一次。";
        }

        // The choice is saved already; a page that cannot show it now says so rather than failing.
        private async Task<string> ApplyKeptAsync(string notShown)
        {
            bool shown = false;
            try
            {
                await page.ApplySkinAsync(library.Load(), true);
                shown = true;
            }
            catch (Exception error) { Log.Write("applying the skin failed: " + error.Message); }
            return shown ? "" : notShown;
        }

        // The page waits for an answer either way, so a failure is answered as a missing video
        // rather than a notice.
        private async Task SendVideoAnswerAsync(string id, bool intro)
        {
            bool sent = false;
            try
            {
                string path = library.Resolve(id, intro);
                if (path != null && (!AssetLibrary.IsVideo(path) || AssetLibrary.TooBig(path))) path = null;
                await page.SendVideoAsync(id, path);
                sent = true;
            }
            catch (Exception error) { Log.Write("sending " + id + " failed: " + error.Message); }
            if (!sent)
            {
                try { await page.SendVideoAsync(id, null); }
                catch (Exception error) { Log.Write("answering for " + id + " failed: " + error.Message); }
            }
        }

        // Previews never show a notice: a missing one just leaves the bubble empty.
        private async Task SendPreviewAsync(string id, bool intro)
        {
            string url = null;
            try { url = await thumbnails.GetAsync(id, intro); }
            catch (Exception error) { Log.Write("preview of " + id + " failed: " + error.Message); }
            await page.SendPreviewAsync(id, url);
        }

        // Intros also carry what the loop control needs: the frame count, the video's end in
        // seconds, and the saved loop frame.
        private static object[] IntroItems(AssetLibrary library, IList<Asset> assets, Preferences preferences)
        {
            return assets.Select(asset =>
            {
                string path = library.Resolve(asset.RelativePath, true);
                VideoFrames frames = path == null ? null : Mp4Info.ReadFrames(path);
                int loop;
                preferences.Loops.TryGetValue(asset.RelativePath, out loop);
                return (object)new Dictionary<string, object>
                {
                    { "id", asset.RelativePath },
                    { "name", asset.DisplayName },
                    { "video", true },
                    { "frames", frames == null ? 0 : frames.Count },
                    { "end", frames == null ? 0 : frames.End },
                    { "loop", loop }
                };
            }).ToArray();
        }

        // Backgrounds carry their own strength, so the slider can show it as soon as one is picked.
        private static object[] BackgroundItems(IList<Asset> assets, Preferences preferences)
        {
            return assets.Select(asset => (object)new Dictionary<string, object>
            {
                { "id", asset.RelativePath },
                { "name", asset.DisplayName },
                { "video", AssetLibrary.IsVideo(asset.RelativePath) },
                { "strength", preferences.StrengthOf(asset.RelativePath) }
            }).ToArray();
        }

        private string Import(bool video)
        {
            if (picking) return "";
            picking = true;
            try { return ImportPicked(video); }
            finally { picking = false; }
        }

        private string ImportPicked(bool video)
        {
            var picker = new OpenFileDialog
            {
                Filter = AssetLibrary.ImportFilter(video),
                CheckFileExists = true
            };
            // An invisible pixel in the middle of Codex, owned by Codex, opens the dialog above
            // Codex on Codex's screen. Parked off-screen at -32000, it sent the dialog to the
            // primary screen.
            var owner = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = System.Windows.Media.Brushes.Transparent,
                ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Width = 1,
                Height = 1
            };
            IntPtr codex = codexWindow();
            var helper = new WindowInteropHelper(owner) { Owner = codex };
            helper.EnsureHandle();
            NativeMethods.Rect area;
            if (codex != IntPtr.Zero && NativeMethods.DwmGetWindowAttribute(codex, NativeMethods.DwmaExtendedFrameBounds,
                    out area, System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.Rect))) == 0)
                NativeMethods.SetWindowPos(helper.Handle, IntPtr.Zero, (area.Left + area.Right) / 2,
                    (area.Top + area.Bottom) / 2, 1, 1, NativeMethods.SwpNoZOrderNoActivate);
            owner.Show();
            bool chosen;
            try { chosen = picker.ShowDialog(owner) == true; }
            finally
            {
                // Windows would hand the focus to whatever was active before Codex, which then
                // covers Codex as if it had been minimized. Bring Codex back while we may.
                if (codex != IntPtr.Zero) NativeMethods.SetForegroundWindow(codex);
                owner.Close();
            }
            if (!chosen) return "";

            Asset asset = library.Import(picker.FileName, video);
            if (video)
            {
                string path = library.Resolve(asset.RelativePath, true);
                if (path != null) PosterMaker.EnsureInChild(path, TimeSpan.FromSeconds(5), library.PosterFor(path));
            }
            return "已导入「" + asset.DisplayName + "」。";
        }
    }
}
