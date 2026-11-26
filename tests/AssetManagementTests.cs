using System.IO;

namespace CodexOverture.Tests
{
    internal static class AssetManagementTests
    {
        private static AssetLibrary LibraryWith(out string root, params string[] files)
        {
            root = TestFiles.TempRoot();
            foreach (string file in files)
            {
                string path = Path.Combine(root, file);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, file);
            }
            return new AssetLibrary(root);
        }

        [Test]
        private static void RenameKeepsTheExtensionAndMovesTheLoopAndPoster()
        {
            string root;
            AssetLibrary library = LibraryWith(out root, "intros/a.mp4", "cache/intros/a.mp4.poster.png");
            Preferences loops = library.Load();
            loops.Loops["intros/a.mp4"] = 40;
            library.Save(loops);
            Asset renamed = library.Rename("intros/a.mp4", "  生日快乐 ", true);
            Assert.Equal("intros/生日快乐.mp4", renamed.RelativePath, "new path");
            Assert.Equal(40, library.LoopFrame("intros/生日快乐.mp4"), "loop frame follows");
            Assert.Equal(0, library.LoopFrame("intros/a.mp4"), "old name has no loop");
            Assert.True(File.Exists(Path.Combine(root, "cache", "intros", "生日快乐.mp4.poster.png")), "cached poster follows");
            Assert.True(!File.Exists(Path.Combine(root, "cache", "intros", "a.mp4.poster.png")), "old poster gone");
            Assert.True(!File.Exists(Path.Combine(root, "intros", "a.mp4")), "old file gone");
        }

        [Test]
        private static void RenameThatOnlyChangesCaseKeepsThePoster()
        {
            string root;
            AssetLibrary library = LibraryWith(out root, "intros/Sea.mp4", "cache/intros/Sea.mp4.poster.png");
            Asset renamed = library.Rename("intros/Sea.mp4", "sea", true);
            Assert.Equal("intros/sea.mp4", renamed.RelativePath, "new path");
            Assert.Equal("sea.mp4", Path.GetFileName(Directory.GetFiles(Path.Combine(root, "intros"))[0]), "file renamed");
            Assert.Equal("sea.mp4.poster.png", Path.GetFileName(Directory.GetFiles(Path.Combine(root, "cache", "intros"))[0]),
                "poster kept and renamed");
        }

        [Test]
        private static void RenameUpdatesTheSelection()
        {
            string root;
            AssetLibrary library = LibraryWith(out root, "backgrounds/sea.png");
            Preferences preferences = library.Load();
            preferences.Background = "backgrounds/sea.png";
            library.Save(preferences);
            library.Rename("backgrounds/sea.png", "海边", false);
            Assert.Equal("backgrounds/海边.png", library.Load().Background, "selection follows the rename");
        }

        [Test]
        private static void RenameRejectsBadNames()
        {
            string root;
            AssetLibrary library = LibraryWith(out root, "backgrounds/a.png", "backgrounds/b.png");
            Assert.Equal("名字不能为空。",
                Assert.Throws<InvalidDataException>(() => library.Rename("backgrounds/a.png", "   ", false)).Message, "empty");
            Assert.True(Assert.Throws<InvalidDataException>(() => library.Rename("backgrounds/a.png", "x/y", false))
                .Message.Contains("不能包含"), "invalid characters");
            Assert.Equal("已经有一个叫「b」的背景了。",
                Assert.Throws<InvalidDataException>(() => library.Rename("backgrounds/a.png", "B", false)).Message, "duplicate");
            Assert.True(File.Exists(Path.Combine(root, "backgrounds", "a.png")), "file untouched");
        }

        [Test]
        private static void RenameToTheSameNameChangesNothing()
        {
            string root;
            AssetLibrary library = LibraryWith(out root, "backgrounds/a.png");
            Assert.Equal("backgrounds/a.png", library.Rename("backgrounds/a.png", "a", false).RelativePath, "same path");
        }

        [Test]
        private static void RenameOfAMissingAssetFails()
        {
            string root;
            AssetLibrary library = LibraryWith(out root);
            Assert.Throws<FileNotFoundException>(() => library.Rename("backgrounds/none.png", "x", false));
        }

        [Test]
        private static void DeleteRemovesTheLoopAndPosterAndClearsTheSelection()
        {
            string root;
            AssetLibrary library = LibraryWith(out root, "intros/a.mp4", "cache/intros/a.mp4.poster.png", "intros/b.mp4");
            Preferences preferences = library.Load();
            preferences.Intro = "intros/a.mp4";
            preferences.Loops["intros/a.mp4"] = 40;
            library.Save(preferences);
            library.Delete("intros/a.mp4", true);
            Assert.True(!File.Exists(Path.Combine(root, "intros", "a.mp4")), "video deleted");
            Assert.Equal(0, library.LoopFrame("intros/a.mp4"), "loop frame dropped");
            Assert.True(!File.Exists(Path.Combine(root, "cache", "intros", "a.mp4.poster.png")), "cached poster deleted");
            Assert.True(File.Exists(Path.Combine(root, "intros", "b.mp4")), "other intro kept");
            Assert.True(library.Load().Intro == null, "selection falls back to none");
        }

        [Test]
        private static void DeleteOfAnotherAssetKeepsTheSelection()
        {
            string root;
            AssetLibrary library = LibraryWith(out root, "backgrounds/a.png", "backgrounds/b.png");
            Preferences preferences = library.Load();
            preferences.Background = "backgrounds/a.png";
            library.Save(preferences);
            library.Delete("backgrounds/b.png", false);
            Assert.Equal("backgrounds/a.png", library.Load().Background, "selection kept");
        }
    }
}
