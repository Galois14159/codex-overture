using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CodexOverture.Tests
{
    internal static class OrderTests
    {
        private static AssetLibrary LibraryWith(params string[] names)
        {
            string root = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "backgrounds"));
            foreach (string name in names) TestFiles.WritePng(Path.Combine(root, "backgrounds", name), 8, 8);
            return new AssetLibrary(root);
        }

        private static string Names(AssetLibrary library)
        {
            return string.Join(",", library.Ordered(false, library.Load()).Select(asset => asset.DisplayName));
        }

        [Test]
        private static void WithoutAnOrderAssetsAreByName()
        {
            Assert.Equal("a,b,c", Names(LibraryWith("c.png", "a.png", "b.png")), "by name");
        }

        [Test]
        private static void TheSavedOrderComesFirstAndNewAssetsFollow()
        {
            AssetLibrary library = LibraryWith("a.png", "b.png", "c.png");
            library.SetOrder(false, new[] { "backgrounds/c.png", "backgrounds/a.png" });
            Assert.Equal("c,a,b", Names(library), "saved, then the rest by name");
            TestFiles.WritePng(Path.Combine(library.Root, "backgrounds", "0.png"), 8, 8);
            Assert.Equal("c,a,0,b", Names(library), "a file added outside the menu goes after the ordered ones, by name");
        }

        [Test]
        private static void RenameKeepsThePlaceEvenWithoutASavedOrder()
        {
            AssetLibrary library = LibraryWith("a.png", "b.png", "c.png");
            library.Rename("backgrounds/a.png", "龙娘", false);
            Assert.Equal("龙娘,b,c", Names(library), "renamed in place, not re-sorted by name");
        }

        [Test]
        private static void AnImportGoesLastAndStaysThereWhenRenamed()
        {
            AssetLibrary library = LibraryWith("b.png", "c.png");
            string source = Path.Combine(TestFiles.TempRoot(), "a.png");
            TestFiles.WritePng(source, 8, 8);
            library.Import(source, false);
            Assert.Equal("b,c,a", Names(library), "last, next to the import row");
            library.Rename("backgrounds/a.png", "0", false);
            Assert.Equal("b,c,0", Names(library), "still last after a rename");
        }

        [Test]
        private static void RenameKeepsThePlaceAndDeleteDropsIt()
        {
            AssetLibrary library = LibraryWith("a.png", "b.png", "c.png");
            library.SetOrder(false, new[] { "backgrounds/c.png", "backgrounds/b.png", "backgrounds/a.png" });
            library.Rename("backgrounds/b.png", "中", false);
            Assert.Equal("c,中,a", Names(library), "renamed in place");
            library.Delete("backgrounds/c.png", false);
            Assert.Equal("中,a", Names(library), "deleted");
            Assert.Equal("backgrounds/中.png,backgrounds/a.png", string.Join(",", library.Load().BackgroundOrder), "saved order cleaned");
        }

        [Test]
        private static void TheMenuSavesAndShowsTheOrder()
        {
            AssetLibrary library = LibraryWith("a.png", "b.png");
            var page = new MenuControllerTests.FakePage();
            var menu = new MenuController(library, page, () => IntPtr.Zero);
            var message = new Dictionary<string, object>
            {
                { "type", "reorder" }, { "kind", "background" },
                { "ids", new object[] { "backgrounds/b.png", "backgrounds/a.png" } }
            };
            if (!menu.HandleAsync(message).Wait(5000)) throw new Exception("menu request did not finish");
            Assert.Equal("b,a", Names(library), "saved");
            var items = (object[])MenuController.BuildState(library, library.Load(), "")["backgrounds"];
            Assert.Equal("b", (string)((IDictionary<string, object>)items[0])["name"], "menu state in that order");
        }
    }
}
