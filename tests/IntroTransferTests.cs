using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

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
            Assert.Equal(1, chunks.Length, "chunk count");
            byte[] rejoined = chunks.SelectMany(Convert.FromBase64String).ToArray();
            Assert.True(rejoined.SequenceEqual(bytes), "rejoined");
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

        // The page scripts run for real in node: chunks arriving out of order, decoded with and
        // without Uint8Array.fromBase64, come back as the original file; a missing one fails.
        [Test]
        private static void ChunksArrivingInAnyOrderRebuildTheFile()
        {
            string node = FindNode();
            if (node == null) { Console.WriteLine("  (node not found; skipped)"); return; }
            var bytes = new byte[2 * IntroTransfer.ChunkBytes + 12345];
            new Random(11).NextBytes(bytes);
            string[] chunks = IntroTransfer.Chunks(bytes).ToArray();
            string variable = IntroTransfer.IntroVariable;
            var script = new StringBuilder();
            script.Append("const { resolveObjectURL } = require('buffer');");
            script.Append("async function run(native, skip) { window." + variable + "Chunks = [];");
            script.Append("if (native) Uint8Array.fromBase64 = t => new Uint8Array(Buffer.from(t, 'base64')); else delete Uint8Array.fromBase64;");
            for (int i = chunks.Length - 1; i >= 0; i--)
                script.Append("if (skip !== " + i + ") " + IntroTransfer.PushScript(chunks[i], variable, i) + ";");
            script.Append("if (!" + IntroTransfer.BlobScript(bytes.Length, "video/mp4") + ") return 'refused';");
            script.Append("const b = Buffer.from(await resolveObjectURL(window." + variable + ").arrayBuffer());");
            script.Append("return require('crypto').createHash('sha256').update(b).digest('hex'); }");
            script.Append("globalThis.window = globalThis; (async () => console.log([await run(true), await run(false), await run(false, 1)].join(' ')))();");
            string file = Path.Combine(TestFiles.TempRoot(), "transfer.js");
            File.WriteAllText(file, script.ToString());
            var start = new ProcessStartInfo(node, "\"" + file + "\"") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            string output;
            using (Process process = Process.Start(start))
            {
                output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
            }
            string expected;
            using (var sha = SHA256.Create())
                expected = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            Assert.Equal(expected + " " + expected + " refused", output, "native, fallback, a chunk missing");
        }

        private static string FindNode()
        {
            foreach (string folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                try
                {
                    string candidate = Path.Combine(folder.Trim('"'), "node.exe");
                    if (File.Exists(candidate)) return candidate;
                }
                catch (ArgumentException) { }
            }
            return null;
        }
    }
}
