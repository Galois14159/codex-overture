using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CodexOverture.Tests
{
    internal static class VideoDurationTests
    {
        private static byte[] Box(string type, params byte[][] content)
        {
            byte[] body = content.SelectMany(part => part).ToArray();
            return BigEndian((uint)(body.Length + 8)).Concat(Encoding.ASCII.GetBytes(type)).Concat(body).ToArray();
        }

        private static byte[] BigEndian(uint value)
        {
            return new[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value };
        }

        private static byte[] Mvhd(uint timescale, uint duration)
        {
            // version 0, flags, creation and modification times, then timescale and duration.
            return Box("mvhd", new byte[12], BigEndian(timescale), BigEndian(duration), new byte[80]);
        }

        // An MP4 skeleton: ftyp, then mdat, then moov at the end as many encoders write it.
        private static string WriteMp4(string name, uint timescale, uint duration)
        {
            string path = Path.Combine(TestFiles.TempRoot(), name);
            byte[] ftyp = Box("ftyp", Encoding.ASCII.GetBytes("isom"), new byte[4], Encoding.ASCII.GetBytes("isommp41"));
            byte[] mdat = Box("mdat", new byte[64]);
            byte[] moov = Box("moov", Mvhd(timescale, duration));
            File.WriteAllBytes(path, ftyp.Concat(mdat).Concat(moov).ToArray());
            return path;
        }

        [Test]
        private static void ReadsTheMovieDuration()
        {
            Assert.Equal(31.0, Mp4Info.ReadDurationSeconds(WriteMp4("a.mp4", 1000, 31000)).Value, "31 s");
            Assert.Equal(12.5, Mp4Info.ReadDurationSeconds(WriteMp4("b.mp4", 600, 7500)).Value, "12.5 s");
            Assert.True(!Mp4Info.ReadDurationSeconds(WriteMp4("c.mp4", 1000, 0)).HasValue, "unknown duration");
        }

        [Test]
        private static void ReadsTheSampleVideo()
        {
            string sample = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "fixtures", "sample.mp4"));
            double seconds = Mp4Info.ReadDurationSeconds(sample).Value;
            Assert.True(seconds > 1 && seconds < 30, "sample is a short clip: " + seconds);
        }

        [Test]
        private static void VideosLongerThan30SecondsAreRejected()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Assert.Equal("开场视频不能超过 30 秒。",
                Assert.Throws<InvalidDataException>(() => library.Import(WriteMp4("long.mp4", 1000, 45000), true)).Message, "intro");
            Assert.Equal("背景视频不能超过 30 秒。",
                Assert.Throws<InvalidDataException>(() => library.Import(WriteMp4("long.mp4", 1000, 45000), false)).Message, "background");
            Assert.Equal(0, library.List(true).Count + library.List(false).Count, "nothing imported");
        }

        [Test]
        private static void A30SecondClipWithEncoderSlackIsAccepted()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Assert.Equal("intros/clip.mp4", library.Import(WriteMp4("clip.mp4", 1000, 30040), true).RelativePath, "30.04 s");
        }

        [Test]
        private static void AVideoWithoutADurationIsRejected()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Assert.Equal("无法读取这个视频的时长。",
                Assert.Throws<InvalidDataException>(() => library.Import(WriteMp4("odd.mp4", 1000, 0), false)).Message, "message");
        }
    }
}
