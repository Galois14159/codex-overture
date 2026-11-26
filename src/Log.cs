using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace CodexOverture
{
    internal static class Log
    {
        private const int MaxBytes = 256 * 1024;
        private static readonly object Gate = new object();
        private static readonly string FilePath = Path.Combine(Path.GetTempPath(), "CodexOverture.log");

        internal static void Write(string message)
        {
            try
            {
                lock (Gate)
                {
                    string line = DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture) + " " + message + Environment.NewLine;
                    byte[] bytes = Encoding.UTF8.GetBytes(line);
                    using (var stream = new FileStream(FilePath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite))
                    {
                        if (stream.Length > MaxBytes - bytes.Length) stream.SetLength(0);
                        stream.Seek(0, SeekOrigin.End);
                        stream.Write(bytes, 0, bytes.Length);
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // A file step whose failure must not fail what it is part of: it is only logged.
        internal static void Try(string what, Action step)
        {
            try { step(); }
            catch (IOException error) { Write(what + " failed: " + error.Message); }
            catch (UnauthorizedAccessException error) { Write(what + " failed: " + error.Message); }
        }
    }
}
