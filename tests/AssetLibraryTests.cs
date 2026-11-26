using System;
using System.IO;

namespace CodexOverture.Tests
{
    internal static class AssetLibraryTests
    {
        [Test]
        private static void LoadWithoutSettingsUsesDefaultStrength()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Preferences preferences = library.Load();
            Assert.Equal(0.5, preferences.Strength, "strength");
            Assert.True(preferences.Background == null, "missing default background resolves to null");
        }
   

        [Test]
        private static void ImportRejectsIntrosOver128Megabytes()
        {
            string root = TestFiles.TempRoot();
            string source = Path.Combine(root, "big.mp4");
            using (FileStream file = File.Create(source)) file.SetLength(AssetLibrary.MaxMediaBytes + 1);
            var library = new AssetLibrary(root);
            InvalidDataException error = Assert.Throws<InvalidDataException>(() => library.Import(source, true));
            Assert.Equal("开场视频不能超过 128 MB。", error.Message, "message mentions the limit");
            Assert.Equal(0, library.List(true).Count, "nothing imported");
        }
    }
}
