using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace CodexOverture.Tests
{
    internal static class PosterMakerTests
    {
        private static string CopyDefaultIntro()
        {
            string source = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "fixtures", "sample.mp4"));
            string target = Path.Combine(TestFiles.TempRoot(), "intro.mp4");
            File.Copy(source, target);
            return target;
        }

        private static string PosterPath(string video)
        {
            return Path.Combine(Path.GetDirectoryName(video), "cache", "intro.mp4.poster.png");
        }

        [Test]
        private static void CreatesAFirstFramePoster()
        {
            string video = CopyDefaultIntro();
            string poster = PosterMaker.Ensure(video, TimeSpan.FromSeconds(10), PosterPath(video));
            Assert.Equal(PosterPath(video), poster, "poster path");
            BitmapFrame frame;
            using (FileStream stream = File.OpenRead(poster))
                frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
            Assert.Equal(1280, frame.PixelWidth, "width");
            Assert.Equal(720, frame.PixelHeight, "height");
        }

        [Test]
        private static void ReusesAFreshPoster()
        {
            string video = CopyDefaultIntro();
            string poster = PosterMaker.Ensure(video, TimeSpan.FromSeconds(10), PosterPath(video));
            DateTime written = File.GetLastWriteTimeUtc(poster);
            Assert.Equal(poster, PosterMaker.Ensure(video, TimeSpan.FromSeconds(10), PosterPath(video)), "same path");
            Assert.Equal(written, File.GetLastWriteTimeUtc(poster), "not rewritten");
        }
    }
}
