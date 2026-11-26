using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace CodexOverture
{
    // Developer checks: "Codex Overture.exe --diag <name>". Output goes to %TEMP%\CodexOverture-diag.txt.
    internal static class Diagnostics
    {
        internal static readonly string ReportPath = Path.Combine(Path.GetTempPath(), "CodexOverture-diag.txt");

        internal static int Run(AssetLibrary library, string[] args)
        {
            File.WriteAllText(ReportPath, "", Encoding.UTF8);
            string name = args.Length > 0 ? args[0] : "";
            try
            {
                switch (name)
                {
                    case "launch":
                        return Launch();
                    case "shot":
                        return WithPage(ShotAsync);
                    case "menu":
                        return WithPage(cdp => MenuAsync(cdp, library));
                    case "splash":
                        return WithPage(cdp => SplashAsync(cdp, library));
                    case "cover":
                        return Cover(library);
                    default:
                        Write("unknown diagnostic: " + name);
                        return 2;
                }
            }
            catch (Exception error)
            {
                Write("error: " + error);
                return 1;
            }
        }

        private static void Write(string line)
        {
            File.AppendAllText(ReportPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + line + Environment.NewLine, Encoding.UTF8);
        }

        private static int Launch()
        {
            string package = CodexApp.PackageFullName();
            Write("package: " + (package ?? "(not installed)"));
            if (package == null) return 1;
            if (CodexApp.MainProcessIds().Count > 0)
            {
                Write("Codex is running. Quit it from the tray icon first.");
                return 2;
            }

            var clock = Stopwatch.StartNew();
            uint activated = CodexApp.Activate(true);
            Write("activated pid " + activated + " at " + clock.ElapsedMilliseconds + " ms");
            bool window = false, port = false, page = false;
            string lastError = null;
            while (clock.Elapsed < TimeSpan.FromSeconds(40) && !(window && page))
            {
                if (!window)
                {
                    foreach (int id in CodexApp.MainProcessIds())
                    {
                        if (CodexApp.FindMainWindow(id) == IntPtr.Zero) continue;
                        window = true;
                        Write("main window visible at " + clock.ElapsedMilliseconds + " ms (main pid " + id + ")");
                        break;
                    }
                }
                if (!port && CodexApp.IsCdpPortOpen(100))
                {
                    port = true;
                    Write("CDP port open at " + clock.ElapsedMilliseconds + " ms");
                }
                if (port && !page)
                {
                    try
                    {
                        string list = CdpTargets.FetchList(CodexApp.CdpPort, 500);
                        PageTarget target = CdpTargets.SelectAppPage(list, CodexApp.CdpPort, null);
                        if (target != null)
                        {
                            page = true;
                            Write("app page at " + clock.ElapsedMilliseconds + " ms: " + target.Url);
                            Write("targets: " + list);
                        }
                    }
                    catch (WebException error)
                    {
                        if (error.Message != lastError) Write("target list failed: " + error.Message);
                        lastError = error.Message;
                    }
                }
                Thread.Sleep(20);
            }
            if (!window) Write("no main window within 40 s");
            if (!page) Write("no app page within 40 s");
            return window && page ? 0 : 1;
        }

        private static int WithPage(Func<CdpClient, Task> body)
        {
            PageTarget target = CodexApp.FindAppPage(2000, null);
            if (target == null)
            {
                Write("no Codex page on port " + CodexApp.CdpPort + "; start Codex with --diag launch or Codex Overture first");
                return 1;
            }
            using (CdpClient cdp = CdpClient.ConnectAsync(new Uri(target.WebSocketUrl), TimeSpan.FromSeconds(5)).GetAwaiter().GetResult())
            {
                cdp.Start();
                body(cdp).GetAwaiter().GetResult();
            }
            return 0;
        }

        private static async Task ShotAsync(CdpClient cdp)
        {
            IDictionary<string, object> result = await cdp.SendAsync("Page.captureScreenshot",
                new Dictionary<string, object> { { "format", "png" } }, TimeSpan.FromSeconds(15));
            string file = Path.Combine(Path.GetTempPath(), "CodexOverture-shot.png");
            File.WriteAllBytes(file, Convert.FromBase64String(Json.Str(result, "data")));
            Write("screenshot: " + file);
        }

        private static async Task MenuAsync(CdpClient cdp, AssetLibrary library)
        {
            await cdp.SendAsync("Runtime.enable");
            Write("menu: " + Json.Write(await cdp.EvaluateAsync(PageScripts.Build("menu.js", new Dictionary<string, object>()))));
            await cdp.EvaluateAsync("window.__overture.menu.setState(" +
                Json.Write(MenuController.BuildState(library, library.Load(), "")) + ")");
            await Task.Delay(500);
            Write("placement: " + await cdp.EvaluateAsync("(() => { const h = document.getElementById('overture-menu-host'); " +
                "if (!h) return 'missing'; const r = h.getBoundingClientRect(); return (h.classList.contains('floating') ? " +
                "'floating ' : 'docked ') + Math.round(r.left) + ',' + Math.round(r.top) + ' ' + Math.round(r.width) + 'x' + Math.round(r.height); })()"));
            await cdp.EvaluateAsync("document.getElementById('overture-menu-host').shadowRoot.querySelector('.trigger').click()");
            await Task.Delay(300);
            await ShotAsync(cdp);
        }

        private static async Task SplashAsync(CdpClient cdp, AssetLibrary library)
        {
            string intro = library.Resolve(library.Load().Intro, true);
            if (intro == null)
            {
                Write("no intro selected");
                return;
            }
            var ready = new TaskCompletionSource<bool>();
            var done = new TaskCompletionSource<string>();
            cdp.EventReceived += (method, parameters) =>
            {
                if (method != "Runtime.bindingCalled") return;
                string payload = Json.Str(parameters, "payload");
                Write("page: " + payload);
                string type = Json.Str(Json.ReadObject(payload), "type");
                if (type == "splash-ready") ready.TrySetResult(true);
                if (type == "splash-done") done.TrySetResult(payload);
            };
            await cdp.SendAsync("Runtime.enable");
            await cdp.SendAsync("Runtime.addBinding", new Dictionary<string, object> { { "name", PageScripts.BindingName } });
            await cdp.EvaluateAsync("window.__overture=window.__overture||{};" +
                "if(window.__overture.skinApplied===undefined)window.__overture.skinApplied=true;true");
            var clock = Stopwatch.StartNew();
            await IntroTransfer.SendAsync(cdp, intro);
            Write("transferred " + new FileInfo(intro).Length + " bytes in " + clock.ElapsedMilliseconds + " ms");
            Write("splash: " + Json.Write(await cdp.EvaluateAsync(
                PageScripts.Build("splash.js", PageScripts.SplashConfig(library.LoopStart(intro), Mp4Info.VideoEnd(intro))))));
            if (await Task.WhenAny(ready.Task, Task.Delay(15000)) != ready.Task)
            {
                Write("no splash-ready within 15 s");
                return;
            }
            Write("ready at " + clock.ElapsedMilliseconds + " ms");
            Write("play: " + await cdp.EvaluateAsync("window.__overture.splash.play()"));
            if (await Task.WhenAny(done.Task, Task.Delay(120000)) == done.Task)
                Write("done at " + clock.ElapsedMilliseconds + " ms");
            else
                Write("no splash-done within 120 s");
        }

        private static int Cover(AssetLibrary library)
        {
            int pid = CodexApp.MainProcessIds().FirstOrDefault();
            IntPtr window = pid == 0 ? IntPtr.Zero : CodexApp.FindMainWindow(pid);
            if (window == IntPtr.Zero)
            {
                Write("Codex window not found");
                return 1;
            }
            string intro = library.Resolve(library.Load().Intro, true);
            string poster = intro == null ? null : PosterMaker.Ensure(intro, TimeSpan.FromSeconds(5), library.PosterFor(intro));
            Write("poster: " + (poster ?? "(none)"));
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Startup += async (sender, e) =>
            {
                var cover = new CoverWindow(poster);
                cover.Prepare();
                cover.Cover(window);
                await Task.Delay(3000);
                await cover.FadeOutAsync();
                app.Shutdown();
            };
            return app.Run();
        }
    }
}
