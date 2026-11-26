using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CodexOverture.Tests
{
    internal static class BackgroundFormatTests
    {
        private static string Source(string name)
        {
            return Path.Combine(TestFiles.TempRoot(), name);
        }

        private static string WriteJpeg(string name)
        {
            string path = Source(name);
            var pixels = new byte[8 * 8 * 4];
            BitmapSource image = BitmapSource.Create(8, 8, 96, 96, PixelFormats.Bgra32, null, pixels, 32);
            var encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (FileStream file = File.Create(path)) encoder.Save(file);
            return path;
        }

        private static string CopyDefaultVideo(string name)
        {
            string source = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "fixtures", "sample.mp4"));
            string path = Source(name);
            File.Copy(source, path);
            return path;
        }

        [Test]
        private static void BackgroundsAcceptJpgAndMp4()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Assert.Equal("backgrounds/photo.jpg", library.Import(WriteJpeg("photo.jpg"), false).RelativePath, "jpg");
            Assert.Equal("backgrounds/scan.jpeg", library.Import(WriteJpeg("scan.jpeg"), false).RelativePath, "jpeg spelling");
            Assert.Equal("backgrounds/waves.mp4", library.Import(CopyDefaultVideo("waves.mp4"), false).RelativePath, "mp4");
            Assert.Equal("photo,scan,waves", string.Join(",", library.List(false).Select(a => a.DisplayName)), "listed together");
            Assert.True(library.Resolve("backgrounds/waves.mp4", false) != null, "mp4 background resolves");
        }

        [Test]
        private static void IntrosStillOnlyAcceptMp4()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Assert.Throws<InvalidDataException>(() => library.Import(WriteJpeg("photo.jpg"), true));
        }

        [Test]
        private static void ABrokenImageIsRejected()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            string fake = Source("fake.jpg");
            File.WriteAllText(fake, "not an image");
            Assert.True(Assert.Throws<InvalidDataException>(() => library.Import(fake, false)).Message.Contains("无法读取"), "message");
            Assert.Equal(0, library.List(false).Count, "nothing imported");
        }

        [Test]
        private static void OtherFormatsAreRejected()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            foreach (string name in new[] { "anim.gif", "sticker.webp", "photo.heic", "clip.mov" })
            {
                string path = Source(name);
                File.WriteAllText(path, "x");
                Assert.Equal("请选择 PNG、JPG 图片或 MP4 视频。",
                    Assert.Throws<InvalidDataException>(() => library.Import(path, false)).Message, name);
            }
        }

        [Test]
        private static void ImportAvoidsNamesTakenByAnotherFormat()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Directory.CreateDirectory(Path.Combine(library.Root, "backgrounds"));
            TestFiles.WritePng(Path.Combine(library.Root, "backgrounds", "sea.png"), 8, 8);
            Assert.Equal("backgrounds/sea (2).jpg", library.Import(WriteJpeg("sea.jpg"), false).RelativePath, "renamed");
        }

        [Test]
        private static void RenameRejectsANameTakenByAnotherFormat()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Directory.CreateDirectory(Path.Combine(library.Root, "backgrounds"));
            TestFiles.WritePng(Path.Combine(library.Root, "backgrounds", "sea.png"), 8, 8);
            library.Import(WriteJpeg("sky.jpg"), false);
            Assert.Equal("已经有一个叫「sea」的背景了。",
                Assert.Throws<InvalidDataException>(() => library.Rename("backgrounds/sky.jpg", "Sea", false)).Message, "duplicate");
        }

        [Test]
        private static void RenameKeepsTheBackgroundsOwnExtension()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            library.Import(CopyDefaultVideo("waves.mp4"), false);
            Assert.Equal("backgrounds/海浪.mp4", library.Rename("backgrounds/waves.mp4", "海浪", false).RelativePath, "renamed");
        }

        [Test]
        private static void VideoBackgroundsAreRecognised()
        {
            Assert.True(AssetLibrary.IsVideo("backgrounds/a.mp4"), "mp4");
            Assert.True(AssetLibrary.IsVideo("backgrounds/A.MP4"), "upper case");
            Assert.True(!AssetLibrary.IsVideo("backgrounds/a.png"), "png");
            Assert.True(!AssetLibrary.IsVideo(null), "none");
        }

        [Test]
        private static void MenuStateMarksVideoBackgrounds()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            library.Import(CopyDefaultVideo("waves.mp4"), false);
            library.Import(WriteJpeg("photo.jpg"), false);
            var items = (object[])MenuController.BuildState(library, library.Load(), "")["backgrounds"];
            var flags = items.Cast<IDictionary<string, object>>().ToDictionary(i => (string)i["name"], i => (bool)i["video"]);
            Assert.True(flags["waves"] && !flags["photo"], "video flags");
        }

        [Test]
        private static void BlobScriptCanTargetTheWallpaper()
        {
            Assert.True(IntroTransfer.BlobScript(5, "video/mp4", IntroTransfer.WallpaperVariable).Contains("window.__overtureWallpaperUrl"), "target variable");
            Assert.True(IntroTransfer.BlobScript(5, "video/mp4").Contains("window.__overtureIntroUrl"), "intro default");
        }

        [Test]
        private static void SkinConfigCarriesTheBackgroundKey()
        {
            string script = PageScripts.Build("skin.js", PageScripts.SkinConfig("backgrounds/waves.mp4|123", true, 0.5, Preferences.CardLayout));
            Assert.True(script.Contains("\"background\":\"backgrounds/waves.mp4|123\""), "background key");
            Assert.True(script.Contains("\"video\":true"), "video flag");
        }

        [Test]
        private static void ImagesOver128MegabytesAreRejected()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            string source = Source("huge.png");
            using (FileStream file = File.Create(source)) file.SetLength(AssetLibrary.MaxMediaBytes + 1);
            Assert.Equal("背景图片不能超过 128 MB。",
                Assert.Throws<InvalidDataException>(() => library.Import(source, false)).Message, "message");
        }

        [Test]
        private static void ImportedImagesStayByteForByte()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            string source = Source("big.png");
            TestFiles.WritePng(source, 3000, 20);
            Asset asset = library.Import(source, false);
            Assert.True(File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(library.Resolve(asset.RelativePath, false))), "unchanged copy");
        }
    }
}
