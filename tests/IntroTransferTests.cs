using System;
using System.Linq;

namespace CodexOverture.Tests
{
    internal static class IntroTransferTests
    {
        [Test]
        private static void ChunksRejoinToTheOriginal()
        {
            var bytes = new byte[1000000];
            new Random(7).NextBytes(bytes);
            string[] chunks = IntroTransfer.Chunks(bytes).ToArray();
            Assert.Equal(3, chunks.Length, "chunk count");
            byte[] rejoined = chunks.SelectMany(Convert.FromBase64String).ToArray();
            Assert.True(rejoined.SequenceEqual(bytes), "rejoined");
        }

        [Test]
        private static void ChunksDecodeIndependently()
        {
            Assert.Equal(0, IntroTransfer.ChunkBytes % 3, "chunk size is a multiple of 3 bytes, so no padding mid-stream");
        }

        [Test]
        private static void BlobScriptChecksTheByteCount()
        {
            Assert.True(IntroTransfer.BlobScript(123, "video/mp4").Contains("total!==123"), "length check");
        }

        [Test]
        private static void FilesKeepTheirOwnType()
        {
            Assert.Equal("image/png", IntroTransfer.MimeType("backgrounds/a.png"), "png");
            Assert.Equal("image/jpeg", IntroTransfer.MimeType("backgrounds/a.JPG"), "jpg");
            Assert.Equal("image/jpeg", IntroTransfer.MimeType("backgrounds/a.jpeg"), "jpeg");
            Assert.Equal("video/mp4", IntroTransfer.MimeType("intros/a.mp4"), "mp4");
            Assert.True(IntroTransfer.BlobScript(5, "image/png").Contains("type:\"image/png\""), "blob type");
        }

        [Test]
        private static void PushScriptDecodesIntoTheStagingList()
        {
            string script = IntroTransfer.PushScript("AAAA", IntroTransfer.WallpaperVariable);
            Assert.True(script.Contains("window.__overtureWallpaperUrlChunks.push(") && script.Contains("atob(\"AAAA\")"), "push");
        }
    }
}
