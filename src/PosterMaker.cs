using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CodexOverture
{
    // A video's first frame as a PNG, written where the caller says (AssetLibrary.PosterFor).
    // The native cover shows the intro's until the page-side intro is on screen, and the menu
    // uses them as previews.
    internal static class PosterMaker
    {
        // Decoding loads Media Foundation, which stays resident (over 130 MB) for the life of
        // the process. The launcher runs for hours, so it renders posters in a short-lived child.
        internal static string EnsureInChild(string videoPath, TimeSpan timeout, string poster)
        {
            if (IsFresh(videoPath, poster)) return poster;
            var start = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,
                "--poster \"" + videoPath + "\" " + (int)timeout.TotalMilliseconds + " \"" + poster + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process child = Process.Start(start))
            {
                if (!child.WaitForExit((int)timeout.TotalMilliseconds + 5000))
                {
                    try { child.Kill(); }
                    catch (InvalidOperationException) { }
                    return null;
                }
            }
            return IsFresh(videoPath, poster) ? poster : null;
        }

        private static bool IsFresh(string videoPath, string poster)
        {
            return File.Exists(poster) && File.GetLastWriteTimeUtc(poster) >= File.GetLastWriteTimeUtc(videoPath);
        }

        // Pumps a nested dispatcher frame, so call it on a WPF (STA) thread. Returns null
        // when no frame could be rendered; the cover then stays black.
        internal static string Ensure(string videoPath, TimeSpan timeout, string poster)
        {
            if (IsFresh(videoPath, poster)) return poster;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(poster)));

            var media = new MediaElement
            {
                LoadedBehavior = MediaState.Manual,
                UnloadedBehavior = MediaState.Manual,
                ScrubbingEnabled = true,
                IsMuted = true,
                Stretch = Stretch.Fill
            };
            var window = new Window
            {
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -32000,
                Top = -32000,
                SizeToContent = SizeToContent.WidthAndHeight,
                Content = media
            };
            var frame = new DispatcherFrame();
            string result = null;
            var settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
            settle.Tick += delegate
            {
                settle.Stop();
                try { result = Save(media, poster); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                frame.Continue = false;
            };
            media.MediaOpened += delegate
            {
                media.Width = media.NaturalVideoWidth;
                media.Height = media.NaturalVideoHeight;
                media.Pause();
                media.Position = TimeSpan.FromMilliseconds(1);
                settle.Start();
            };
            media.MediaFailed += delegate { frame.Continue = false; };
            var limit = new DispatcherTimer { Interval = timeout };
            limit.Tick += delegate
            {
                limit.Stop();
                frame.Continue = false;
            };
            limit.Start();
            window.Show();
            media.Source = new Uri(Path.GetFullPath(videoPath));
            media.Pause();
            Dispatcher.PushFrame(frame);
            limit.Stop();
            settle.Stop();
            media.Close();
            window.Close();
            return result;
        }

        private static string Save(MediaElement media, string poster)
        {
            int width = media.NaturalVideoWidth, height = media.NaturalVideoHeight;
            if (width <= 0 || height <= 0) return null;
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(media);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            // A name of its own: two children may render the same video at once (the menu's
            // thumbnail and an import). Whichever finishes last wins; both frames are the same.
            string staged = poster + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream file = File.Create(staged)) encoder.Save(file);
                if (File.Exists(poster)) File.Replace(staged, poster, null);
                else File.Move(staged, poster);
            }
            catch (IOException)
            {
                // Fine if the other child got there first.
                if (!File.Exists(poster)) throw;
            }
            finally
            {
                if (File.Exists(staged)) File.Delete(staged);
            }
            return poster;
        }
    }
}
