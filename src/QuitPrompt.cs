using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace CodexOverture
{
    // Codex is open without the skin. We never end Codex ourselves: a killed Codex leaves a
    // stale tray icon that keeps the next Codex out of the notification area. The user quits
    // it from the tray, and the skinned Codex opens as soon as the old one is gone.
    internal sealed class QuitPrompt : Window
    {
        private readonly DispatcherTimer poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };

        private QuitPrompt()
        {
            Title = "Codex Overture";
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Topmost = true;

            var panel = new StackPanel { Margin = new Thickness(24), MaxWidth = 420 };
            panel.Children.Add(new TextBlock
            {
                Text = "Codex 已经打开了，但不是从 Codex Overture 打开的，所以没有皮肤。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });
            panel.Children.Add(new TextBlock
            {
                Text = "想用皮肤的话，请在任务栏右下角的 Codex 图标上右键，选择「退出」。Codex 退出后会自动带着皮肤重新打开。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 16)
            });
            var skip = new Button
            {
                Content = "不用了",
                Padding = new Thickness(16, 4, 16, 4),
                HorizontalAlignment = HorizontalAlignment.Right,
                IsCancel = true
            };
            skip.Click += delegate { Close(); };
            panel.Children.Add(skip);
            Content = panel;

            poll.Tick += delegate
            {
                if (CodexApp.MainProcessIds().Count > 0) return;
                poll.Stop();
                DialogResult = true;
            };
            Loaded += delegate { poll.Start(); };
            Closed += delegate { poll.Stop(); };
        }

        // True once Codex has exited; false when the user chose to keep the open Codex.
        internal static bool WaitForQuit()
        {
            return new QuitPrompt().ShowDialog() == true;
        }
    }
}
