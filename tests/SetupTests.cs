using System;
using System.IO;

namespace CodexOverture.Tests
{
    internal static class SetupTests
    {
        private static string FakeExe(string root, string folder)
        {
            string directory = Path.Combine(root, folder);
            Directory.CreateDirectory(directory);
            string exe = Path.Combine(directory, "Codex Overture.exe");
            File.WriteAllBytes(exe, new byte[0]);
            return exe;
        }

        private static string[] ShortcutPaths(string root)
        {
            string desktop = Path.Combine(root, "desktop");
            string start = Path.Combine(root, "start");
            Directory.CreateDirectory(desktop);
            Directory.CreateDirectory(start);
            return new[] { Path.Combine(desktop, Setup.ShortcutFile), Path.Combine(start, Setup.ShortcutFile) };
        }

        [Test]
        private static void FirstRunCreatesShortcuts()
        {
            string root = TestFiles.TempRoot();
            string exe = FakeExe(root, "app");
            string[] paths = ShortcutPaths(root);
            var library = new AssetLibrary(Path.GetDirectoryName(exe));
            Setup.EnsureShortcuts(library, paths, exe);
            foreach (string path in paths) Assert.Equal(exe, Shortcut.ReadTarget(path), "target of " + path);
            Assert.True(library.Load().SetupDone, "setup recorded");
        }

        [Test]
        private static void DeletedShortcutStaysDeletedAfterSetup()
        {
            string root = TestFiles.TempRoot();
            string exe = FakeExe(root, "app");
            string[] paths = ShortcutPaths(root);
            var library = new AssetLibrary(Path.GetDirectoryName(exe));
            Setup.EnsureShortcuts(library, paths, exe);
            File.Delete(paths[0]);
            Setup.EnsureShortcuts(library, paths, exe);
            Assert.True(!File.Exists(paths[0]), "deleted shortcut not recreated");
        }

        [Test]
        private static void ShortcutToAnOldFolderIsRepaired()
        {
            string root = TestFiles.TempRoot();
            string[] paths = ShortcutPaths(root);
            string oldExe = FakeExe(root, "old");
            Setup.EnsureShortcuts(new AssetLibrary(Path.GetDirectoryName(oldExe)), paths, oldExe);
            string newExe = FakeExe(root, "new");
            var moved = new AssetLibrary(Path.GetDirectoryName(newExe));
            Setup.EnsureShortcuts(moved, paths, newExe);
            Assert.Equal(newExe, Shortcut.ReadTarget(paths[1]), "repaired target");
        }

        [Test]
        private static void UninstallRemovesOnlyOurShortcuts()
        {
            string root = TestFiles.TempRoot();
            string exe = FakeExe(root, "app");
            string[] paths = ShortcutPaths(root);
            Setup.EnsureShortcuts(new AssetLibrary(Path.GetDirectoryName(exe)), paths, exe);
            string otherDirectory = Path.Combine(root, "other");
            Directory.CreateDirectory(otherDirectory);
            string other = Path.Combine(otherDirectory, Setup.ShortcutFile);
            Shortcut.Create(other, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "notepad.exe"), "other");
            int removed = Setup.Uninstall(new[] { paths[0], paths[1], other });
            Assert.Equal(2, removed, "removed count");
            Assert.True(File.Exists(other), "unrelated shortcut kept");
        }
    }
}
