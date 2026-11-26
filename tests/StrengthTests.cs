using System;
using System.Collections.Generic;
using System.IO;

namespace CodexOverture.Tests
{
    internal static class StrengthTests
    {
        private static AssetLibrary LibraryWith(params string[] names)
        {
            string root = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "backgrounds"));
            foreach (string name in names) TestFiles.WritePng(Path.Combine(root, "backgrounds", name), 8, 8);
            return new AssetLibrary(root);
        }

        private static void SetStrength(AssetLibrary library, string id, double value)
        {
            Preferences preferences = library.Load();
            preferences.Strengths[id] = value;
            library.Save(preferences);
        }

        [Test]
        private static void EachBackgroundKeepsItsOwnStrength()
        {
            AssetLibrary library = LibraryWith("sea.png", "sky.png");
            SetStrength(library, "backgrounds/sea.png", 0.2);
            SetStrength(library, "backgrounds/sky.png", 0.9);
            Preferences preferences = library.Load();
            Assert.Equal(0.2, preferences.StrengthOf("backgrounds/sea.png"), "sea");
            Assert.Equal(0.9, preferences.StrengthOf("backgrounds/sky.png"), "sky");
            preferences.Background = "backgrounds/sky.png";
            Assert.Equal(0.9, preferences.Strength, "the one in use");
        }

        [Test]
        private static void NewBackgroundsStartAtTheDefault()
        {
            AssetLibrary library = LibraryWith("sea.png");
            Assert.Equal(Preferences.DefaultStrength, library.Load().StrengthOf("backgrounds/sea.png"), "default");
        }

        [Test]
        private static void TheOldSharedStrengthBecomesEachBackgroundsOwn()
        {
            AssetLibrary library = LibraryWith("sea.png", "sky.png");
            File.WriteAllText(Path.Combine(library.Root, "settings.json"), "{\"background\":\"backgrounds/sea.png\",\"strength\":0.63}");
            Preferences preferences = library.Load();
            Assert.Equal(0.63, preferences.StrengthOf("backgrounds/sea.png"), "sea");
            Assert.Equal(0.63, preferences.StrengthOf("backgrounds/sky.png"), "sky");
            library.Save(preferences);
            string json = File.ReadAllText(Path.Combine(library.Root, "settings.json"));
            Assert.True(!json.Contains("\"strength\":"), "old field not written back: " + json);
            Assert.True(json.Contains("\"strengths\":{"), "per-background field written: " + json);
            Assert.Equal(0.63, library.Load().StrengthOf("backgrounds/sky.png"), "survives a reload");
        }

        [Test]
        private static void StrengthsAreClamped()
        {
            AssetLibrary library = LibraryWith("sea.png");
            SetStrength(library, "backgrounds/sea.png", 1.7);
            Assert.Equal(1.0, library.Load().StrengthOf("backgrounds/sea.png"), "upper");
            SetStrength(library, "backgrounds/sea.png", -2);
            Assert.Equal(0.0, library.Load().StrengthOf("backgrounds/sea.png"), "lower");
        }

        [Test]
        private static void RenameAndDeleteCarryTheStrength()
        {
            AssetLibrary library = LibraryWith("sea.png", "sky.png");
            SetStrength(library, "backgrounds/sea.png", 0.3);
            library.Rename("backgrounds/sea.png", "海", false);
            Assert.Equal(0.3, library.Load().StrengthOf("backgrounds/海.png"), "follows the rename");
            Assert.True(!library.Load().Strengths.ContainsKey("backgrounds/sea.png"), "old name gone");
            library.Delete("backgrounds/海.png", false);
            Assert.True(!library.Load().Strengths.ContainsKey("backgrounds/海.png"), "dropped on delete");
        }

        [Test]
        private static void TheMenuShowsEachBackgroundsStrength()
        {
            AssetLibrary library = LibraryWith("sea.png", "sky.png");
            SetStrength(library, "backgrounds/sky.png", 0.8);
            var items = (object[])MenuController.BuildState(library, library.Load(), "")["backgrounds"];
            var byName = new Dictionary<string, double>();
            foreach (IDictionary<string, object> item in items) byName[(string)item["name"]] = (double)item["strength"];
            Assert.Equal(Preferences.DefaultStrength, byName["sea"], "sea default");
            Assert.Equal(0.8, byName["sky"], "sky own");
        }
    }
}
