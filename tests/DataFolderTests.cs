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
    }
}
