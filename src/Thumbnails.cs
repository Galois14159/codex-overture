using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace CodexOverture
{
    // Small JPEG previews for the menu, as data URLs. Images are scaled down; videos use their
    // cached first frame (AssetLibrary.PosterFor).
    internal sealed class Thumbnails
    {
        // Twice the 240 px the preview is shown at, for 200% displays.
        internal const int Width = 480;
        private static readonly TimeSpan PosterTimeout = TimeSpan.FromSeconds(10);

        private readonly AssetLibrary library;
        private readonly Dictionary<string, string> cache = new Dictionary<string, string>();

        internal Thumbnails(AssetLibrary library)
        {
            this.library = library;
        }

        // Null when the asset is gone or no preview could be made.
        internal async Task<string> GetAsync(string relativePath, bool intro)
        {
            string path = library.Resolve(relativePath, intro);
            // A file over the limit copied in by hand: not read in full just for a thumbnail.
            if (path == null || AssetLibrary.TooBig(path)) return null;
            string key = path + "|" + File.GetLastWriteTimeUtc(path).Ticks;
            string url;
            if (cache.TryGetValue(key, out url)) return url;
            string source = path;
            if (AssetLibrary.IsVideo(path))
            {
                string poster = library.PosterFor(path);
                source = await Task.Run(() => PosterMaker.EnsureInChild(path, PosterTimeout, poster));
                if (source == null) return null;
            }
            url = await OnStaThread(() => Encode(source));
            cache[key] = url;
            return url;
        }

        private static string Encode(string imagePath)
        {
            int width;
            ushort orientation = 1;
            using (FileStream stream = File.OpenRead(imagePath))
            {
                BitmapFrame first = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
                width = first.PixelWidth;
                orientation = Orientation(first);
            }
            var image = new BitmapImage();
            using (FileStream stream = File.OpenRead(imagePath))
            {
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                if (width > Width) image.DecodePixelWidth = Width;
                image.EndInit();
            }
            image.Freeze();
            BitmapSource upright = Upright(image, orientation);
            var encoder = new JpegBitmapEncoder { QualityLevel = 85 };
            encoder.Frames.Add(BitmapFrame.Create(upright));
            using (var output = new MemoryStream())
            {
                encoder.Save(output);
                return "data:image/jpeg;base64," + Convert.ToBase64String(output.ToArray());
            }
        }

        // A phone photo stores its pixels as the sensor saw them and an EXIF orientation (1 to 8)
        // saying how to turn them. Chromium applies it to the background; WPF does not.
        private static ushort Orientation(BitmapFrame frame)
        {
            var metadata = frame.Metadata as BitmapMetadata;
            if (metadata == null) return 1;
            try
            {
                object value = metadata.GetQuery("/app1/ifd/{ushort=274}");
                return value is ushort ? (ushort)value : (ushort)1;
            }
            catch (NotSupportedException) { return 1; }
            catch (ArgumentException) { return 1; }
            catch (InvalidOperationException) { return 1; }
        }

        private static BitmapSource Upright(BitmapSource image, ushort orientation)
        {
            // Rotation is clockwise; the mirrored orientations flip after turning.
            double angle = 0, scaleX = 1, scaleY = 1;
            switch (orientation)
            {
                case 2: scaleX = -1; break;
                case 3: angle = 180; break;
                case 4: scaleY = -1; break;
                case 5: angle = 90; scaleX = -1; break;
                case 6: angle = 90; break;
                case 7: angle = 90; scaleY = -1; break;
                case 8: angle = 270; break;
                default: return image;
            }
            var turn = new System.Windows.Media.TransformGroup();
            turn.Children.Add(new System.Windows.Media.RotateTransform(angle));
            turn.Children.Add(new System.Windows.Media.ScaleTransform(scaleX, scaleY));
            var upright = new TransformedBitmap(image, turn);
            upright.Freeze();
            return upright;
        }

        // WPF imaging wants an STA thread; the launcher's own one must stay free for the UI.
        private static Task<T> OnStaThread<T>(Func<T> work)
        {
            var done = new TaskCompletionSource<T>();
            var thread = new Thread(() =>
            {
                try { done.SetResult(work()); }
                catch (Exception error) { done.SetException(error); }
                // WPF imaging gives the thread a Dispatcher with a hidden window, which a thread
                // that just ends never frees: a little memory lost per thumbnail otherwise.
                finally { System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown(); }
            });
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return done.Task;
        }
    }
}
