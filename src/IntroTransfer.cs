using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace CodexOverture
{
    // Moves a file, unchanged, into the Codex page as a Blob URL stored in a window variable:
    // the intro in window.__overtureIntroUrl, the background (image or video) in
    // window.__overtureWallpaperUrl. Base64 chunks keep each CDP message small, and the page
    // decodes each chunk as it arrives; the approach follows Terra Skin Studio (MIT).
    internal static class IntroTransfer
    {
        // Each chunk is encoded and decoded on its own; this size keeps a message at 512 KB of text.
        internal const int ChunkBytes = 384 * 1024;
        internal const string IntroVariable = "__overtureIntroUrl";
        internal const string WallpaperVariable = "__overtureWallpaperUrl";
        internal const string PreviewVideoVariable = "__overturePreviewVideoUrl";

        // Encoded chunk by chunk, so a large file never exists as one huge base64 string.
        internal static IEnumerable<string> Chunks(byte[] data)
        {
            for (int start = 0; start < data.Length; start += ChunkBytes)
                yield return Convert.ToBase64String(data, start, Math.Min(ChunkBytes, data.Length - start));
        }

        internal static string PushScript(string chunk, string variable)
        {
            return "(function(t){var b=new Uint8Array(t.length);for(var i=0;i<t.length;i++)b[i]=t.charCodeAt(i);" +
                "window." + variable + "Chunks.push(b);return true;})(atob(" + Json.Write(chunk) + "))";
        }

        internal static string BlobScript(int byteCount, string mimeType, string variable = IntroVariable)
        {
            string target = "window." + variable;
            string staging = "window." + variable + "Chunks";
            return "(function(){var parts=" + staging + "||[];" + staging + "=null;" +
                "var total=0;for(var i=0;i<parts.length;i++)total+=parts[i].length;" +
                "if(total!==" + byteCount + ")return false;" +
                "if(" + target + ")URL.revokeObjectURL(" + target + ");" +
                target + "=URL.createObjectURL(new Blob(parts,{type:" + Json.Write(mimeType) + "}));return true;})()";
        }

        internal static string MimeType(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                default: return "video/mp4";
            }
        }

        internal static Task SendAsync(CdpClient cdp, string path)
        {
            return SendAsync(cdp, path, IntroVariable);
        }

        internal static async Task SendAsync(CdpClient cdp, string path, string variable)
        {
            byte[] data = File.ReadAllBytes(path);
            if (data.Length > AssetLibrary.MaxMediaBytes) throw new InvalidDataException("The file is larger than 128 MB.");
            await cdp.EvaluateAsync("window." + variable + "Chunks=[];true");
            foreach (string chunk in Chunks(data))
                await cdp.EvaluateAsync(PushScript(chunk, variable), TimeSpan.FromSeconds(15));
            object built = await cdp.EvaluateAsync(BlobScript(data.Length, MimeType(path), variable), TimeSpan.FromSeconds(60));
            if (!true.Equals(built)) throw new CdpException("The file did not arrive completely.");
        }

        // The background file is sent once; skin.js finds it by key (file name and time stamp)
        // and asks again after a page reload has lost it.
        internal static async Task EnsureWallpaperAsync(CdpClient cdp, string path, string key)
        {
            object present = await cdp.EvaluateAsync("window.__overtureWallpaperKey===" + Json.Write(key) +
                "&&Boolean(window." + WallpaperVariable + ")");
            if (true.Equals(present)) return;
            await SendAsync(cdp, path, WallpaperVariable);
            await cdp.EvaluateAsync("window.__overtureWallpaperKey=" + Json.Write(key) + ";true");
        }

        // Names the file's contents, not its name: a rename keeps the size and the write time, so
        // the page keeps the copy it has and a layout change afterwards does not start over.
        internal static string WallpaperKey(string relativePath, string path)
        {
            var file = new FileInfo(path);
            return Path.GetExtension(relativePath).ToLowerInvariant() + "|" + file.Length + "|" + file.LastWriteTimeUtc.Ticks;
        }
    }
}
