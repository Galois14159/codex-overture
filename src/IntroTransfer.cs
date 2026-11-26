using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace CodexOverture
{
    // Moves a file, unchanged, into the Codex page as a Blob URL stored in a window variable:
    // the intro in window.__overtureIntroUrl, the background (image or video) in
    // window.__overtureWallpaperUrl. The file goes as base64 chunks, a few in flight at once,
    // and the page decodes each as it arrives; the approach follows Terra Skin Studio (MIT).
    internal static class IntroTransfer
    {
        // Each chunk is encoded and decoded on its own. Large ones mean few round trips to a page
        // that is busy starting; a message is under 3 MB of text.
        internal const int ChunkBytes = 2 * 1024 * 1024;
        // Sent before the earlier ones are answered: Codex's page, busy as it starts, otherwise
        // sits idle between chunks, and the next chunk is built while the page decodes this one.
        private const int InFlight = 4;
        internal const string IntroVariable = "__overtureIntroUrl";
        internal const string WallpaperVariable = "__overtureWallpaperUrl";
        internal const string PreviewVideoVariable = "__overturePreviewVideoUrl";

        // Encoded chunk by chunk, so a large file never exists as one huge base64 string.
        internal static IEnumerable<string> Chunks(byte[] data)
        {
            for (int start = 0; start < data.Length; start += ChunkBytes)
                yield return Convert.ToBase64String(data, start, Math.Min(ChunkBytes, data.Length - start));
        }

        // Chunks in flight may arrive in any order, so each goes into its own place. Base64 needs
        // no escaping in a script, and skipping the JSON writer for it saves a second per 40 MB.
        internal static string PushScript(string chunk, string variable, int index)
        {
            return "(function(t){var b;if(Uint8Array.fromBase64)b=Uint8Array.fromBase64(t);" +
                "else{t=atob(t);b=new Uint8Array(t.length);for(var i=0;i<t.length;i++)b[i]=t.charCodeAt(i);}" +
                "window." + variable + "Chunks[" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]=b;return true;})(\"" + chunk + "\")";
        }

        internal static string BlobScript(int byteCount, string mimeType, string variable = IntroVariable)
        {
            string target = "window." + variable;
            string staging = "window." + variable + "Chunks";
            return "(function(){var parts=" + staging + "||[];" + staging + "=null;" +
                "var total=0;for(var i=0;i<parts.length;i++){if(!parts[i])return false;total+=parts[i].length;}" +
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
            var sending = new List<Task>();
            int index = 0;
            foreach (string chunk in Chunks(data))
            {
                sending.Add(cdp.EvaluateAsync(PushScript(chunk, variable, index++), TimeSpan.FromSeconds(30)));
                if (sending.Count < InFlight) continue;
                Task done = await Task.WhenAny(sending);
                sending.Remove(done);
                await done;
            }
            await Task.WhenAll(sending);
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
