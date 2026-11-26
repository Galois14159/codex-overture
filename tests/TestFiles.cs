using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CodexOverture.Tests
{
    internal static class TestFiles
    {
        internal static string TempRoot()
        {
            string root = Path.Combine(Path.GetTempPath(), "overture-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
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
}
