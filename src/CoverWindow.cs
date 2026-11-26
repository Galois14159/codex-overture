using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CodexOverture
{
    // Covers the Codex window with the intro's first frame from the moment the window
    // appears until the page-side intro is on screen. Made and drawn off screen while Codex
    // starts (Prepare), so it is up the moment the window appears (Cover). Owned by the
    // Codex window, so it stays directly above it. Clicks pass through to Codex, which brings it to the
    // foreground; the page-side intro already blocks input.
    internal sealed class CoverWindow : Window
    {
        private static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(160);
        private IntPtr owner;
        private readonly DispatcherTimer follow;
        private IntPtr handle;

        internal CoverWindow(string posterPath)
        {
            ShowActivated = false;
            ShowInTaskbar = false;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            AllowsTransparency = true;
            Background = Brushes.Black;
            Left = -32000;
            Top = -32000;
            Width = 1;
            Height = 1;

            var surface = new Grid { Background = Brushes.Black, ClipToBounds = true };
            BitmapSource poster = Load(posterPath);
            if (poster != null)
            {
                // Same layout as the page: the whole frame centred on black.
                surface.Children.Add(new Image { Source = poster, Stretch = Stretch.Uniform });
            }
            Content = surface;

            follow = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(32) };
            follow.Tick += delegate { FollowOwner(); };
        }

        // Shown off screen: WPF starts and draws the frame before Codex's window is there.
        internal void Prepare()
        {
            Show();
        }

        internal void Cover(IntPtr codexWindow)
        {
            owner = codexWindow;
            new WindowInteropHelper(this).Owner = owner;
            FollowOwner();
            follow.Start();
        }

        internal Task FadeOutAsync()
        {
            var done = new TaskCompletionSource<bool>();
            var fade = new DoubleAnimation(Opacity, 0, FadeTime);
            fade.Completed += delegate
            {
                Close();
                done.TrySetResult(true);
            };
            BeginAnimation(OpacityProperty, fade);
            return done.Task;
        }

        protected override void OnSourceInitialized(EventArgs args)
        {
            base.OnSourceInitialized(args);
            handle = new WindowInteropHelper(this).Handle;
            // A still image needs no GPU; skipping the Direct3D device saves roughly 100 MB.
            HwndSource.FromHwnd(handle).CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
            long style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GwlExStyle).ToInt64();
            NativeMethods.SetWindowLongPtr(handle, NativeMethods.GwlExStyle,
                new IntPtr(style | NativeMethods.WsExNoActivate | NativeMethods.WsExToolWindow | NativeMethods.WsExTransparent));
        }

        protected override void OnClosed(EventArgs args)
        {
            follow.Stop();
            base.OnClosed(args);
        }

        private void FollowOwner()
        {
            // Closing Codex to the tray hides its window, and Windows only hides owned windows
            // along with a minimised owner, so the cover would stay on the desktop.
            bool shown = NativeMethods.IsWindowVisible(owner);
            if (shown != (Visibility == Visibility.Visible)) Visibility = shown ? Visibility.Visible : Visibility.Hidden;
            if (!shown) return;
            NativeMethods.Rect area;
            if (NativeMethods.DwmGetWindowAttribute(owner, NativeMethods.DwmaExtendedFrameBounds, out area,
                    Marshal.SizeOf(typeof(NativeMethods.Rect))) != 0
                || area.Right <= area.Left || area.Bottom <= area.Top)
            {
                var origin = new NativeMethods.Point();
                if (!NativeMethods.GetClientRect(owner, out area) || !NativeMethods.ClientToScreen(owner, ref origin)) return;
                area = new NativeMethods.Rect
                {
                    Left = origin.X,
                    Top = origin.Y,
                    Right = origin.X + area.Right,
                    Bottom = origin.Y + area.Bottom
                };
            }
            // Compared with where the cover really is: moving onto a screen with another scale
            // makes WPF resize it by that ratio afterwards, and the next tick puts it right.
            NativeMethods.Rect now;
            if (NativeMethods.GetWindowRect(handle, out now) && area.Left == now.Left && area.Top == now.Top
                && area.Right == now.Right && area.Bottom == now.Bottom)
                return;
            NativeMethods.SetWindowPos(handle, IntPtr.Zero, area.Left, area.Top,
                area.Right - area.Left, area.Bottom - area.Top, NativeMethods.SwpNoZOrderNoActivate);
        }

        private static BitmapSource Load(string path)
        {
            if (path == null || !File.Exists(path)) return null;
            try
            {
                using (FileStream stream = File.OpenRead(path))
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (NotSupportedException) { return null; }
            // A cached poster cut short (say, by a crash while it was written) shows no cover.
            catch (FileFormatException) { return null; }
        }
    }
}
