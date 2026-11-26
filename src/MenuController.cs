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
                    case "preview":
                        await SendPreviewAsync(Json.Str(message, "id"), Json.Str(message, "kind") == "intro");
                        return;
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
                    case "video":
                    {
                        // The page waits for an answer either way, so a failure is reported as a
                        // missing video rather than a notice.
                        string id = Json.Str(message, "id");
                        string path = library.Resolve(id, Json.Str(message, "kind") == "intro");
                        if (path != null && (!AssetLibrary.IsVideo(path) || AssetLibrary.TooBig(path))) path = null;
                        bool sent = false;
                        try
                        {
                            await page.SendVideoAsync(id, path);
                            sent = true;
                        }
                        catch (Exception error) { Log.Write("sending " + id + " failed: " + error.Message); }
                        if (!sent) await page.SendVideoAsync(id, null);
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
                        await page.ApplySkinAsync(library.Load(), true);
                        break;
                    }
                    case "wallpaper-missing":
                        // The page reloaded and lost its background file; send it again.
                        await page.ApplySkinAsync(preferences, true);
                        return;
                    case "layout":
                        preferences.Layout = Json.Str(message, "value");
                        library.Save(preferences);
                        await page.ApplySkinAsync(library.Load(), true);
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
                        if (wasSelected && !video) await page.ApplySkinAsync(library.Load(), true);
                        notice = "已删除「" + (name ?? id) + "」。";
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
            catch (FileNotFoundException error)
            {
                notice = error.Message;
            }
            catch (Exception error)
            {
                notice = "操作没有完成：" + error.Message;
            }
            await page.SendMenuStateAsync(BuildState(library, library.Load(), notice));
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
