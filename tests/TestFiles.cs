using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CodexOverture.Tests
{
    internal static class TestFiles
    {
        // Removed by TestRunner when the run ends.
        internal static readonly string Parent = Path.Combine(Path.GetTempPath(), "overture-tests");

        internal static string TempRoot()
        {
            string root = Path.Combine(Parent, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        // The clip in tests\fixtures: 4.8 s at 30 fps, 144 frames, frame n starting at (n - 1) / 30 s.
        internal static string SampleVideo
        {
            get { return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "fixtures", "sample.mp4")); }
        }

        // A library whose backgrounds folder holds these 8×8 PNGs.
        internal static AssetLibrary Backgrounds(params string[] names)
        {
            string root = TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "backgrounds"));
            foreach (string name in names) WritePng(Path.Combine(root, "backgrounds", name), 8, 8);
            return new AssetLibrary(root);
        }

        internal static void Run(MenuController menu, IDictionary<string, object> message)
        {
            if (!menu.HandleAsync(message).Wait(10000)) throw new Exception("menu request did not finish");
        }

        internal static void WritePng(string path, int width, int height)
        {
            int stride = width * 4;
            var pixels = new byte[stride * height];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = 200;
                pixels[i + 1] = 120;
                pixels[i + 2] = 40;
                pixels[i + 3] = 255;
            }
            BitmapSource image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (FileStream file = File.Create(path)) encoder.Save(file);
        }
    }

    // Stands in for the Codex page and records what the menu sends it.
    internal sealed class FakePage : ISkinPage
    {
        internal readonly List<string> Calls = new List<string>();
        internal readonly List<string> Previews = new List<string>();
        internal IDictionary<string, object> State;
        internal string LoopVideo;
        internal Preferences LastApplied;
        internal bool LastEvaluateNow;

        // Set to make the page fail to take the skin, as a timeout or a reload would.
        internal bool FailApply;

        public Task ApplySkinAsync(Preferences preferences, bool evaluateNow)
        {
            if (FailApply) throw new InvalidOperationException("CDP Runtime.evaluate timed out.");
            Calls.Add((preferences.Background ?? "none") + "|" + preferences.Strength + "|" + evaluateNow);
            LastApplied = preferences;
            LastEvaluateNow = evaluateNow;
            return Task.FromResult(0);
        }

        public Task SendMenuStateAsync(object state)
        {
            State = (IDictionary<string, object>)state;
            return Task.FromResult(0);
        }

        public Task SendPreviewAsync(string id, string dataUrl)
        {
            Previews.Add(id + "|" + (dataUrl != null));
            return Task.FromResult(0);
        }

        public Task SendVideoAsync(string id, string videoPath)
        {
            LoopVideo = id + "|" + (videoPath == null ? "none" : Path.GetFileName(videoPath));
            return Task.FromResult(0);
        }
    }
}
