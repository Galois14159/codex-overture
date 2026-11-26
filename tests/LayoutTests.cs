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
            string root = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "backgrounds"));
            TestFiles.WritePng(Path.Combine(root, "backgrounds", "sea.png"), 8, 8);
            var library = new AssetLibrary(root);
            var page = new RecordingPage();
            var menu = new MenuController(library, page, () => System.IntPtr.Zero);
            menu.HandleAsync(new Dictionary<string, object> { { "type", "layout" }, { "value", "window" } }).Wait(5000);
            Assert.Equal(Preferences.WindowLayout, library.Load().Layout, "saved");
            Assert.Equal("window|True", page.Last, "skin re-applied now with the new layout");
            Assert.Equal("window", (string)page.State["layout"], "menu state");
        }

        private sealed class RecordingPage : ISkinPage
        {
            internal string Last;
            internal IDictionary<string, object> State;

            public System.Threading.Tasks.Task ApplySkinAsync(Preferences preferences, bool evaluateNow)
            {
                Last = preferences.Layout + "|" + evaluateNow;
                return System.Threading.Tasks.Task.FromResult(0);
            }

            public System.Threading.Tasks.Task SendMenuStateAsync(object state)
            {
                State = (IDictionary<string, object>)state;
                return System.Threading.Tasks.Task.FromResult(0);
            }

            public System.Threading.Tasks.Task SendPreviewAsync(string id, string dataUrl)
            {
                return System.Threading.Tasks.Task.FromResult(0);
            }

            public System.Threading.Tasks.Task SendVideoAsync(string id, string videoPath)
            {
                return System.Threading.Tasks.Task.FromResult(0);
            }
        }
    }
}
