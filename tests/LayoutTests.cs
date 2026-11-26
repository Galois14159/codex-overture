using System.Collections.Generic;
using System.IO;

namespace CodexOverture.Tests
{
    internal static class LayoutTests
    {
        [Test]
        private static void LayoutDefaultsToTheChatCard()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Assert.Equal(Preferences.CardLayout, library.Load().Layout, "default layout");
        }

        [Test]
        private static void LayoutIsSavedAndUnknownValuesFallBack()
        {
            var library = new AssetLibrary(TestFiles.TempRoot());
            Preferences preferences = library.Load();
            preferences.Layout = Preferences.WindowLayout;
            library.Save(preferences);
            Assert.Equal(Preferences.WindowLayout, library.Load().Layout, "saved layout");
            File.WriteAllText(Path.Combine(library.Root, "settings.json"), "{\"layout\":\"sideways\"}");
            Assert.Equal(Preferences.CardLayout, library.Load().Layout, "unknown layout");
        }

        [Test]
        private static void SkinConfigCarriesTheLayout()
        {
            string script = PageScripts.Build("skin.js", PageScripts.SkinConfig(null, false, 0.5, Preferences.WindowLayout));
            Assert.True(script.Contains("\"layout\":\"window\""), "layout serialized");
        }

        [Test]
        private static void MenuChangesTheLayoutAndReappliesTheSkin()
        {
            AssetLibrary library = TestFiles.Backgrounds("sea.png");
            var page = new FakePage();
            var menu = new MenuController(library, page, () => System.IntPtr.Zero);
            TestFiles.Run(menu, new Dictionary<string, object> { { "type", "layout" }, { "value", "window" } });
            Assert.Equal(Preferences.WindowLayout, library.Load().Layout, "saved");
            Assert.Equal("window|True", page.LastApplied.Layout + "|" + page.LastEvaluateNow, "skin re-applied now with the new layout");
            Assert.Equal("window", (string)page.State["layout"], "menu state");
        }
    }
}
