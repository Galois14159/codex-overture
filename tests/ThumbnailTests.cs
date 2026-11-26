using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace CodexOverture.Tests
{
    internal static class ThumbnailTests
    {
        private static BitmapFrame Decode(string dataUrl)
        {
            byte[] bytes = Convert.FromBase64String(dataUrl.Substring(dataUrl.IndexOf(',') + 1));
            return BitmapDecoder.Create(new MemoryStream(bytes), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        }

        private static AssetLibrary LibraryWith(string name, int width, int height)
        {
            string root = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "backgrounds"));
            TestFiles.WritePng(Path.Combine(root, "backgrounds", name), width, height);
            return new AssetLibrary(root);
        }

        private static T Wait<T>(Task<T> task)
        {
            if (!task.Wait(10000)) throw new Exception("thumbnail did not finish");
            return task.Result;
        }

        [Test]
        private static void LargeImagesAreScaledDown()
        {
            AssetLibrary library = LibraryWith("big.png", 2000, 1000);
            string url = Wait(new Thumbnails(library).GetAsync("backgrounds/big.png", false));
            Assert.True(url.StartsWith("data:image/jpeg;base64,", StringComparison.Ordinal), "jpeg data url");
            BitmapFrame frame = Decode(url);
            Assert.Equal(Thumbnails.Width, frame.PixelWidth, "width");
            Assert.Equal(240, frame.PixelHeight, "keeps the aspect ratio");
        }

        [Test]
        private static void SmallImagesKeepTheirSize()
        {
            AssetLibrary library = LibraryWith("small.png", 100, 50);
            Assert.Equal(100, Decode(Wait(new Thumbnails(library).GetAsync("backgrounds/small.png", false))).PixelWidth, "width");
        }

        [Test]
        private static void AnIntroUsesItsPoster()
        {
            string root = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "intros"));
            File.WriteAllBytes(Path.Combine(root, "intros", "hi.mp4"), new byte[16]);
            Directory.CreateDirectory(Path.Combine(root, "cache", "intros"));
            TestFiles.WritePng(Path.Combine(root, "cache", "intros", "hi.mp4.poster.png"), 64, 36);
            string url = Wait(new Thumbnails(new AssetLibrary(root)).GetAsync("intros/hi.mp4", true));
            Assert.Equal(64, Decode(url).PixelWidth, "poster width");
        }

        [Test]
        private static void AMissingAssetHasNoPreview()
        {
            AssetLibrary library = LibraryWith("sea.png", 8, 8);
            Assert.True(Wait(new Thumbnails(library).GetAsync("backgrounds/gone.png", false)) == null, "null");
        }

        [Test]
        private static void PruneDropsPostersOfRemovedVideos()
        {
            AssetLibrary library = LibraryWith("sea.png", 8, 8);
            string waves = Path.Combine(library.Root, "backgrounds", "waves.mp4");
            File.WriteAllBytes(waves, new byte[16]);
            string kept = library.PosterFor(waves);
            Assert.Equal(Path.Combine(library.Root, "cache", "backgrounds", "waves.mp4.poster.png"), kept, "cache path");
            string dropped = Path.Combine(library.CacheFolder, "intros", "old.mp4.poster.png");
            Directory.CreateDirectory(Path.GetDirectoryName(kept));
            Directory.CreateDirectory(Path.GetDirectoryName(dropped));
            File.WriteAllText(kept, "x");
            File.WriteAllText(dropped, "x");
            library.PruneCache();
            Assert.True(File.Exists(kept), "kept");
            Assert.True(!File.Exists(dropped), "dropped");
            Assert.Equal(2, library.List(false).Count, "cache posters are not backgrounds");
        }

        [Test]
        private static void TheMenuAnswersPreviewRequests()
        {
            AssetLibrary library = LibraryWith("sea.png", 8, 8);
            var page = new PreviewPage();
            var menu = new MenuController(library, page, () => IntPtr.Zero);
            var message = new Dictionary<string, object> { { "type", "preview" }, { "id", "backgrounds/sea.png" }, { "kind", "background" } };
            if (!menu.HandleAsync(message).Wait(10000)) throw new Exception("menu request did not finish");
            Assert.Equal("backgrounds/sea.png|True", page.Last, "preview sent");
            Assert.True(page.State == null, "no menu state for a preview");
        }

        private sealed class PreviewPage : ISkinPage
        {
            internal string Last;
            internal object State;

            public Task ApplySkinAsync(Preferences preferences, bool evaluateNow) { return Task.FromResult(0); }

            public Task SendMenuStateAsync(object state)
            {
                State = state;
                return Task.FromResult(0);
            }

            public Task SendPreviewAsync(string id, string dataUrl)
            {
                Last = id + "|" + (dataUrl != null);
                return Task.FromResult(0);
            }

            public Task SendVideoAsync(string id, string videoPath)
            {
                return Task.FromResult(0);
            }
        }
    }
}
