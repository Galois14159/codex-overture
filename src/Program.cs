using System;
using System.Linq;
using System.Threading;
using System.Windows;

namespace CodexOverture
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            AssetLibrary library = AssetLibrary.OpenData(AppDomain.CurrentDomain.BaseDirectory);
            if (args.Length > 0 && args[0] == "--diag") return Diagnostics.Run(library, args.Skip(1).ToArray());
            if (args.Length == 4 && args[0] == "--poster")
                return PosterMaker.Ensure(args[1], TimeSpan.FromMilliseconds(int.Parse(args[2])), args[3]) == null ? 1 : 0;
            try
            {
                if (args.Length == 1 && args[0] == "--uninstall")
                {
                    int removed = Setup.Uninstall(Setup.ShortcutPaths());
                    MessageBox.Show("已移除 " + removed + " 个 Codex Overture 快捷方式。\n现在可以删除整个 Codex Overture 文件夹。",
                        "Codex Overture", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }
                return Launch(library);
            }
            catch (Exception error)
            {
                Log.Write("fatal: " + error);
                MessageBox.Show(error.Message, "Codex Overture", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }

        private static int Launch(AssetLibrary library)
        {
            using (var instance = new Mutex(false, @"Local\CodexOverture.Launcher"))
            {
                if (!TryAcquire(instance))
                {
                    // The running launcher already serves this Codex; just bring Codex forward. While
                    // it is still getting ready to start Codex, starting one here would lack CDP.
                    if (CodexApp.MainProcessIds().Count > 0) CodexApp.Activate(false);
                    return 0;
                }
                try
                {
                    if (CodexApp.PackageFullName() == null)
                    {
                        MessageBox.Show("没有找到商店版 Codex。请先从 Microsoft Store 安装 Codex。", "Codex Overture",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return 1;
                    }
                    // Shortcuts are a convenience: a blocked Desktop or a read-only folder must not stop Codex.
                    try { Setup.EnsureShortcuts(library, Setup.ShortcutPaths(), Setup.ExePath); }
                    catch (Exception error) { Log.Write("shortcuts: " + error); }
                    CodexState state = CodexApp.GetState();
                    var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    if (state == CodexState.RunningWithoutCdp)
                    {
                        if (!QuitPrompt.WaitForQuit())
                        {
                            CodexApp.Activate(false);
                            return 0;
                        }
                        state = CodexState.NotRunning;
                    }

                    var launcher = new Launcher(library, app);
                    bool coldStart = state == CodexState.NotRunning;
                    // Not app.Startup: it is queued when the Application is created, so the
                    // QuitPrompt dialog's message loop would raise it before we subscribe.
                    app.Dispatcher.BeginInvoke(new Action(() => launcher.Start(coldStart)));
                    return app.Run();
                }
                finally
                {
                    instance.ReleaseMutex();
                }
            }
        }

        private static bool TryAcquire(Mutex instance)
        {
            try { return instance.WaitOne(0); }
            catch (AbandonedMutexException) { return true; }
        }
    }
}
