using System.IO;

namespace CodexOverture.Tests
{
    internal static class DataFolderTests
    {
        [Test]
        private static void ANewCopyStartsWithNothingSelected()
        {
            AssetLibrary library = AssetLibrary.OpenData(TestFiles.TempRoot());
            Preferences preferences = library.Load();
            Assert.True(preferences.Background == null && preferences.Intro == null, "original look, no intro");
            Assert.Equal(0, library.List(false).Count + library.List(true).Count, "no assets");
        }

        [Test]
        private static void DataLivesInItsOwnFolder()
        {
            string app = TestFiles.TempRoot();
            AssetLibrary library = AssetLibrary.OpenData(app);
            Assert.Equal(Path.Combine(app, "data"), library.Root, "root");
            library.Save(library.Load());
            Assert.True(File.Exists(Path.Combine(app, "data", "settings.json")), "settings inside data");
            Assert.True(!File.Exists(Path.Combine(app, "settings.json")), "nothing beside the exe");
        }

        [Test]
        private static void EarlierLayoutIsMovedIntoData()
        {
            string app = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(app, "backgrounds"));
            Directory.CreateDirectory(Path.Combine(app, "intros"));
            TestFiles.WritePng(Path.Combine(app, "backgrounds", "sea.png"), 8, 8);
            File.WriteAllText(Path.Combine(app, "intros", "hi.loop.json"), "{\"loopStart\":1}");
            File.WriteAllText(Path.Combine(app, "settings.json"), "{\"background\":\"backgrounds/sea.png\",\"strength\":0.7}");

            AssetLibrary library = AssetLibrary.OpenData(app);
            Preferences preferences = library.Load();
            Assert.Equal("backgrounds/sea.png", preferences.Background, "selection kept");
            Assert.Equal(0.7, preferences.Strength, "strength kept");
            Assert.True(File.Exists(Path.Combine(app, "data", "intros", "hi.loop.json")), "intros moved");
            Assert.True(!Directory.Exists(Path.Combine(app, "backgrounds")) && !File.Exists(Path.Combine(app, "settings.json")), "old places empty");
        }

        [Test]
        private static void OldIntroPostersMoveIntoTheCache()
        {
            string app = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(app, "data", "intros"));
            File.WriteAllBytes(Path.Combine(app, "data", "intros", "hi.mp4"), new byte[16]);
            TestFiles.WritePng(Path.Combine(app, "data", "intros", "hi.poster.png"), 8, 8);
            AssetLibrary.OpenData(app);
            Assert.True(File.Exists(Path.Combine(app, "data", "cache", "intros", "hi.mp4.poster.png")), "moved");
            Assert.True(!File.Exists(Path.Combine(app, "data", "intros", "hi.poster.png")), "nothing left beside the video");
        }

        [Test]
        private static void MovingNeverOverwritesData()
        {
            string app = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(app, "data", "backgrounds"));
            File.WriteAllText(Path.Combine(app, "data", "settings.json"), "{\"layout\":\"window\"}");
            TestFiles.WritePng(Path.Combine(app, "data", "backgrounds", "sea.png"), 8, 8);
            Directory.CreateDirectory(Path.Combine(app, "backgrounds"));
            TestFiles.WritePng(Path.Combine(app, "backgrounds", "sea.png"), 16, 16);
            TestFiles.WritePng(Path.Combine(app, "backgrounds", "sky.png"), 8, 8);
            File.WriteAllText(Path.Combine(app, "settings.json"), "{\"layout\":\"card\"}");

            AssetLibrary library = AssetLibrary.OpenData(app);
            Assert.Equal(Preferences.WindowLayout, library.Load().Layout, "data settings win");
            Assert.True(File.Exists(Path.Combine(app, "data", "backgrounds", "sky.png")), "new file brought over");
            Assert.True(File.Exists(Path.Combine(app, "backgrounds", "sea.png")), "clashing file left in place");
        }
    }
}
