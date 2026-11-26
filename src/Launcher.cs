using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;

namespace CodexOverture
{
    // Lives as long as the Codex it serves: starts Codex with CDP, covers the window with the
    // intro's first frame, injects skin, menu and intro, and answers menu requests until
    // Codex exits. Every failure leaves Codex usable without the skin.
    internal sealed class Launcher
    {
        private static readonly TimeSpan PageTimeout = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan SplashReadyTimeout = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan ForegroundTimeout = TimeSpan.FromSeconds(45);

        private readonly AssetLibrary library;
        private readonly Application app;
        private PageSession page;
        private MenuController menu;
        private CoverWindow cover;
        private Process codex;
        // One reattach loop at a time.
        private bool reattaching;
        private int codexProcessId;
        private string targetId;
        private TaskCompletionSource<bool> splashReady;

        internal Launcher(AssetLibrary library, Application app)
        {
            this.library = library;
            this.app = app;
        }

        internal async void Start(bool coldStart)
        {
            try
            {
                // The intro is extra: if its settings or first frame cannot be read, Codex still opens.
                string intro = null, poster = null;
                try { if (coldStart) intro = library.Resolve(library.Load().Intro, true); }
                catch (Exception error) { Log.Write("intro unavailable: " + error.Message); }
                try { if (intro != null) poster = PosterMaker.EnsureInChild(intro, TimeSpan.FromSeconds(5), library.PosterFor(intro)); }
                catch (Exception error) { Log.Write("first frame unavailable: " + error.Message); }
                // Bringing a running Codex forward starts a second ChatGPT.exe for a moment, which
                // hands over to the first and exits; the one to watch is the one already there.
                List<int> running = coldStart ? null : CodexApp.MainProcessIds();
                uint activated;
                try
                {
                    // We started from a user's click; pass the foreground right on to Codex.
                    NativeMethods.AllowSetForegroundWindow(NativeMethods.AsfwAny);
                    activated = CodexApp.Activate(coldStart);
                }
                catch (Exception error)
                {
                    // Marshal.ThrowExceptionForHR maps some failures to other types than COMException.
                    Log.Write("activation failed: " + error.Message);
                    MessageBox.Show("没能打开 Codex。请确认 Codex 已从 Microsoft Store 安装好，再试一次。\n详细信息写在 %TEMP%\\CodexOverture.log。",
                        "Codex Overture", MessageBoxButton.OK, MessageBoxImage.Error);
                    app.Shutdown();
                    return;
                }

                codexProcessId = await FindCodexProcessAsync(coldStart ? (int)activated : 0, running);
                if (codexProcessId == 0)
                {
                    Log.Write("Codex process not found");
                    app.Shutdown();
                    return;
                }
                Log.Write((coldStart ? "Codex started with CDP, pid " : "Codex already running with CDP, pid ") + codexProcessId);
                WatchCodexExit();

                Task coverShown = intro == null ? (Task)Task.FromResult(0) : ShowCoverAsync(poster);
                PageTarget target = await WaitForPageAsync();
                await coverShown;
                if (target == null)
                {
                    // A slow first start (say, after a Store update): skip the intro and keep
                    // looking for the page, as after a reload.
                    Log.Write("no Codex page on the CDP port yet; skipping the intro and retrying");
                    CloseCover();
                    OnDisconnected();
                    return;
                }
                await AttachAsync(target);
                if (intro != null) await PlayIntroAsync(intro);
            }
            catch (Exception error)
            {
                Log.Write("launch failed: " + error);
                CloseCover();
                // Until Codex's exit is watched nothing would end this hidden process, and it
                // would hold the single-instance lock, so later clicks open Codex without skin.
                if (codex == null) app.Shutdown();
                // The first attach failed (a timeout, or the page navigated meanwhile): retry as
                // after a reload instead of leaving Codex without skin for the session.
                else if (page == null) OnDisconnected();
            }
        }

        private static async Task<int> FindCodexProcessAsync(int activated, List<int> running)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed < TimeSpan.FromSeconds(10))
            {
                List<int> mains = CodexApp.MainProcessIds();
                if (mains.Contains(activated)) return activated;
                if (running != null)
                {
                    int before = mains.FirstOrDefault(running.Contains);
                    if (before != 0) return before;
                }
                if (mains.Count > 0) return mains[0];
                await Task.Delay(100);
            }
            return 0;
        }

        private async Task ShowCoverAsync(string poster)
        {
            var clock = Stopwatch.StartNew();
            // Ready before Codex's window is: made when it appears, the cover came a few hundred
            // milliseconds late, and Codex's own start screen showed meanwhile.
            cover = new CoverWindow(poster);
            cover.Prepare();
            long prepared = clock.ElapsedMilliseconds;
            while (clock.Elapsed < PageTimeout && cover != null)
            {
                IntPtr window = CodexApp.FindMainWindow(codexProcessId);
                if (window != IntPtr.Zero)
                {
                    cover.Cover(window);
                    NativeMethods.SetForegroundWindow(window);
                    Log.Write("cover shown at " + clock.ElapsedMilliseconds + " ms (ready at " + prepared + " ms)" + Mem());
                    return;
                }
                await Task.Delay(15);
            }
            CloseCover();
        }

        private async Task<PageTarget> WaitForPageAsync()
        {
            var clock = Stopwatch.StartNew();
            string remembered = targetId;
            while (clock.Elapsed < PageTimeout)
            {
                PageTarget target = await Task.Run(() => CodexApp.FindAppPage(500, remembered, true));
                if (target != null) return target;
                await Task.Delay(100);
            }
            return null;
        }

        private async Task AttachAsync(PageTarget target)
        {
            var session = new PageSession(library, app.Dispatcher);
            session.MessageReceived += OnPageMessage;
            try
            {
                await session.AttachAsync(target);
                session.Disconnected += OnDisconnected;
                page = session;
                targetId = target.Id;
                menu = new MenuController(library, session, () => CodexApp.FindMainWindow(codexProcessId));
                // The menu must go in even when the background cannot (a file that cannot be read,
                // a transfer that times out): it is the way to pick another one. A closed socket
                // fails the menu too, and that still ends the attach.
                bool skinFailed = false;
                var clock = Stopwatch.StartNew();
                try { await session.ApplySkinAsync(library.Load(), true); }
                catch (Exception error)
                {
                    Log.Write("background not applied: " + error.Message);
                    // The intro waits for the skin before it fades; without one it would hold until its
                    // 90 s timeout. Codex's own look stands in.
                    skinFailed = true;
                }
                if (skinFailed)
                {
                    try { await session.Cdp.EvaluateAsync("(window.__overture=window.__overture||{}).skinApplied=true"); }
                    catch (Exception error) { Log.Write("marking the skin as done failed: " + error.Message); }
                }
                long skinned = clock.ElapsedMilliseconds;
                await session.InstallMenuAsync();
                Log.Write("attached to " + target.Url + " (skin " + skinned + " ms, menu " + (clock.ElapsedMilliseconds - skinned) + " ms)" + Mem());
            }
            catch (Exception)
            {
                // Unsubscribe first: disposing closes the socket, and its Disconnected would start
                // a second reattach loop next to the one that called us.
                session.Disconnected -= OnDisconnected;
                session.MessageReceived -= OnPageMessage;
                if (page == session)
                {
                    page = null;
                    menu = null;
                }
                session.Dispose();
                throw;
            }
        }

        private async Task PlayIntroAsync(string intro)
        {
            string failure = null;
            try
            {
                splashReady = new TaskCompletionSource<bool>();
                // Where the wait behind the cover goes, for the log.
                var clock = Stopwatch.StartNew();
                await IntroTransfer.SendAsync(page.Cdp, intro);
                long sent = clock.ElapsedMilliseconds;
                var started = await page.Cdp.EvaluateAsync(
                    PageScripts.Build("splash.js", PageScripts.SplashConfig(library.LoopStart(intro), Mp4Info.VideoEnd(intro))),
                    TimeSpan.FromSeconds(10)) as IDictionary<string, object>;
                object ok;
                if (started == null || !started.TryGetValue("ok", out ok) || !true.Equals(ok))
                    failure = "the intro did not start: " + Json.Write(started);
                else if (!await CompletesWithin(splashReady.Task, SplashReadyTimeout))
                    failure = "the first frame was not ready";
                else if (!await WaitUntilSeenAsync())
                    failure = "Codex stayed behind other windows";
                else
                {
                    Log.Write("intro sent in " + sent + " ms, first frame ready and in view at " + clock.ElapsedMilliseconds + " ms");
                    if (cover != null)
                    {
                        CoverWindow fading = cover;
                        cover = null;
                        await fading.FadeOutAsync();
                    }
                    object audio = await page.Cdp.EvaluateAsync(
                        "window.__overture && window.__overture.splash ? window.__overture.splash.play() : 'gone'",
                        TimeSpan.FromSeconds(10));
                    Log.Write("intro playing: " + audio + Mem());
                }
            }
            catch (Exception error)
            {
                failure = error.Message;
            }
            if (failure == null) return;

            Log.Write("intro skipped: " + failure);
            CloseCover();
            try
            {
                if (page != null)
                    await page.Cdp.EvaluateAsync("window.__overture && window.__overture.splash && window.__overture.splash.remove('aborted')");
            }
            catch (Exception)
            {
                // The page is gone or reloading; nothing is left to remove.
            }
        }

        // The intro waits until Codex can be seen, so it never plays behind other windows.
        private async Task<bool> WaitUntilSeenAsync()
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed < ForegroundTimeout)
            {
                if (CodexApp.IsForeground(codexProcessId) || CodexApp.IsInFront(codexProcessId))
                {
                    if (clock.ElapsedMilliseconds > 500) Log.Write("Codex came into view after " + clock.ElapsedMilliseconds + " ms");
                    return true;
                }
                await Task.Delay(50);
            }
            return false;
        }

        private static async Task<bool> CompletesWithin(Task task, TimeSpan timeout)
        {
            return await Task.WhenAny(task, Task.Delay(timeout)) == task;
        }

        private async void OnPageMessage(IDictionary<string, object> message)
        {
            string type = Json.Str(message, "type");
            if (type == "splash-ready")
            {
                if (splashReady != null) splashReady.TrySetResult(true);
                return;
            }
            if (type == "splash-done")
            {
                // The launcher idles for the rest of the session; hand back what startup used.
                GC.Collect();
                GC.WaitForPendingFinalizers();
                NativeMethods.EmptyWorkingSet(Process.GetCurrentProcess().Handle);
                Log.Write("intro finished: " + Json.Str(message, "reason") + Mem());
                return;
            }
            try
            {
                if (menu != null) await menu.HandleAsync(message);
            }
            catch (Exception error)
            {
                Log.Write("menu request failed: " + error.Message);
            }
        }

        private async void OnDisconnected()
        {
            if (page != null)
            {
                page.Disconnected -= OnDisconnected;
                page.MessageReceived -= OnPageMessage;
                page.Dispose();
                page = null;
            }
            menu = null;
            if (reattaching) return;
            reattaching = true;
            try
            {
                while (codex != null && !codex.HasExited)
                {
                    await Task.Delay(1000);
                    PageTarget target = await WaitForPageAsync();
                    if (target == null) continue;
                    try
                    {
                        await AttachAsync(target);
                        Log.Write("reattached to the Codex page");
                        return;
                    }
                    catch (Exception error)
                    {
                        Log.Write("reattach failed: " + error.Message);
                    }
                }
            }
            finally
            {
                reattaching = false;
            }
        }

        private void WatchCodexExit()
        {
            try
            {
                codex = Process.GetProcessById(codexProcessId);
                codex.EnableRaisingEvents = true;
                codex.Exited += delegate { app.Dispatcher.BeginInvoke(new Action(() => app.Shutdown())); };
                if (codex.HasExited) app.Shutdown();
            }
            catch (Exception error)
            {
                // Gone already (ArgumentException), or between the lookup and the watch, where
                // .NET Framework throws InvalidOperationException or Win32Exception: nothing is
                // left to serve, and a process left running would hold the single-instance lock.
                Log.Write("Codex exited before it could be watched: " + error.Message);
                app.Shutdown();
            }
        }

        // Appended to startup log lines so memory regressions show up in the log.
        private static string Mem()
        {
            using (var self = Process.GetCurrentProcess())
                return " [managed " + GC.GetTotalMemory(false) / 1048576 + " MB, private " + self.PrivateMemorySize64 / 1048576 + " MB]";
        }

        private void CloseCover()
        {
            if (cover == null) return;
            cover.Close();
            cover = null;
        }
    }
}
