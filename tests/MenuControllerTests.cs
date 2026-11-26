using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace CodexOverture.Tests
{
    internal static class MenuControllerTests
    {
        internal sealed class FakePage : ISkinPage
        {
            internal readonly List<string> Calls = new List<string>();
            internal IDictionary<string, object> State;
            internal readonly List<string> Previews = new List<string>();

            // Set to make the page fail to take the skin, as a timeout or a reload would.
            internal bool FailApply;

            public Task ApplySkinAsync(Preferences preferences, bool evaluateNow)
            {
                if (FailApply) throw new InvalidOperationException("CDP Runtime.evaluate timed out.");
                Calls.Add((preferences.Background ?? "none") + "|" + preferences.Strength + "|" + evaluateNow);
                return Task.FromResult(0);
            }

            public Task SendMenuStateAsync(object state)
            {
                State = (IDictionary<string, object>)state;
                return Task.FromResult(0);
            }
            public Task SendPreviewAsync(string id, string dataUrl)
            {
                Previews.Add(id + "|" + (dataUrl != null));
                return Task.FromResult(0);
            }

            internal string LoopVideo;

            public Task SendVideoAsync(string id, string videoPath)
            {
                LoopVideo = id + "|" + (videoPath == null ? "none" : Path.GetFileName(videoPath));
                return Task.FromResult(0);
            }
        }

        private static AssetLibrary LibraryWithBackground(out string id)
        {
            string root = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "backgrounds"));
            TestFiles.WritePng(Path.Combine(root, "backgrounds", "sea.png"), 8, 8);
            id = "backgrounds/sea.png";
            return new AssetLibrary(root);
        }

        private static Dictionary<string, object> Message(string type, string key, object value)
        {
            var message = new Dictionary<string, object> { { "type", type } };
            if (key != null) message.Add(key, value);
            return message;
        }

        private static void Run(MenuController menu, Dictionary<string, object> message)
        {
            if (!menu.HandleAsync(message).Wait(5000)) throw new Exception("menu request did not finish");
        }

        [Test]
        private static void SelectingBackgroundSavesAndAppliesSkin()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            var page = new FakePage();
            Run(new MenuController(library, page, () => IntPtr.Zero), Message("select-background", "id", id));
            Assert.Equal(id, library.Load().Background, "saved background");
            Assert.Equal(id + "|0.5|True", page.Calls[0], "skin applied now");
            Assert.Equal("", (string)page.State["message"], "no notice");
        }

        [Test]
        private static void UnknownBackgroundIsRejected()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            var page = new FakePage();
            Run(new MenuController(library, page, () => IntPtr.Zero), Message("select-background", "id", "backgrounds/missing.png"));
            Assert.True(library.Load().Background == null, "background unchanged");
            Assert.Equal(0, page.Calls.Count, "skin untouched");
            Assert.Equal("找不到这张背景图。", (string)page.State["message"], "notice");
        }

        [Test]
        private static void StrengthIsClampedAndOnlyReregistered()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            var page = new FakePage();
            Preferences preferences = library.Load();
            preferences.Background = id;
            library.Save(preferences);
            var strength = new Dictionary<string, object> { { "type", "strength" }, { "id", id }, { "value", 1.7 } };
            Run(new MenuController(library, page, () => IntPtr.Zero), strength);
            Assert.Equal(1.0, library.Load().Strength, "clamped strength");
            Assert.Equal(id + "|1|False", page.Calls[0], "registered without re-evaluating");
            Assert.True(page.State == null, "no new state: it would rebuild the slider being dragged");
        }

        [Test]
        private static void ASystemErrorShowsAPlainNoticeWithoutThePath()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            var page = new FakePage();
            string path = Path.Combine(library.Root, "backgrounds", "sea.png");
            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                Run(new MenuController(library, page, () => IntPtr.Zero), Message("delete-background", "id", id));
            string notice = (string)page.State["message"];
            Assert.Equal("文件正被其他程序使用，请稍后再试。", notice, "plain notice");
            Assert.True(File.Exists(path), "not deleted");
        }

        [Test]
        private static void AHoverVideoIsAnsweredEvenWithTheSettingsHeld()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            library.Save(library.Load());
            var page = new FakePage();
            using (new FileStream(Path.Combine(library.Root, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.None))
                Run(new MenuController(library, page, () => IntPtr.Zero),
                    new Dictionary<string, object> { { "type", "video" }, { "id", "intros/none.mp4" }, { "kind", "intro" } });
            Assert.Equal("intros/none.mp4|none", page.LoopVideo, "answered with no video");
            Assert.True(page.State == null, "no notice for a hover");
        }

        [Test]
        private static void HeldSettingsStillAnswerWithANotice()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            library.Save(library.Load());
            var page = new FakePage();
            using (new FileStream(Path.Combine(library.Root, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.None))
                Run(new MenuController(library, page, () => IntPtr.Zero), Message("select-background", "id", id));
            Assert.True(page.State != null, "a state went back");
            Assert.Equal("文件正被其他程序使用，请稍后再试。", (string)page.State["message"], "the notice says why");
            Assert.True(page.State["background"] == null, "the unsaved choice is not shown as made");
            Assert.Equal(1, ((object[])page.State["backgrounds"]).Length, "the list still comes from the folder");
        }

        // Read sharing only: Load works, Save cannot replace the file.
        private static FileStream HoldForWriting(AssetLibrary library)
        {
            return new FileStream(Path.Combine(library.Root, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.Read);
        }

        [Test]
        private static void ARenameWhoseSettingsCannotBeSavedIsUndone()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            Preferences preferences = library.Load();
            preferences.Background = id;
            preferences.Strengths[id] = 0.8;
            library.Save(preferences);
            var page = new FakePage();
            using (HoldForWriting(library))
                Run(new MenuController(library, page, () => IntPtr.Zero),
                    new Dictionary<string, object> { { "type", "rename-background" }, { "id", id }, { "name", "海" } });
            Assert.True(File.Exists(Path.Combine(library.Root, "backgrounds", "sea.png")), "file back under its old name");
            Assert.True(!File.Exists(Path.Combine(library.Root, "backgrounds", "海.png")), "no file under the new name");
            Assert.Equal(id, library.Load().Background, "still selected");
            Assert.Equal(0.8, library.Load().StrengthOf(id), "strength kept");
            Assert.True(((string)page.State["message"]).Length > 0 && !((string)page.State["message"]).StartsWith("已改名", StringComparison.Ordinal), "not reported as done");
        }

        [Test]
        private static void ADeleteWhoseSettingsCannotBeSavedSaysDeleted()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            Preferences preferences = library.Load();
            preferences.Background = id;
            library.Save(preferences);
            var page = new FakePage();
            using (HoldForWriting(library))
                Run(new MenuController(library, page, () => IntPtr.Zero), Message("delete-background", "id", id));
            Assert.True(((string)page.State["message"]).StartsWith("已删除「sea」。", StringComparison.Ordinal), "deleted is said");
            Assert.True(page.Calls.Count > 0, "the background was taken off the page");
            Assert.True(library.Load().Background == null, "no longer selected");
        }

        [Test]
        private static void ReimportingAfterAnUnsavedDeleteStartsFresh()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            Preferences preferences = library.Load();
            preferences.Background = id;
            preferences.Strengths[id] = 0.9;
            library.Save(preferences);
            using (HoldForWriting(library))
                Run(new MenuController(library, new FakePage(), () => IntPtr.Zero), Message("delete-background", "id", id));
            string source = Path.Combine(TestFiles.TempRoot(), "sea.png");
            TestFiles.WritePng(source, 8, 8);
            library.Import(source, false);
            Preferences after = library.Load();
            Assert.True(after.Background == null, "the new sea is not selected by the old entry");
            Assert.Equal(Preferences.DefaultStrength, after.StrengthOf(id), "nor given the old strength");
        }

        [Test]
        private static void AReimportThatCannotWriteAwayTheOldEntriesIsUndone()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            Preferences preferences = library.Load();
            preferences.Background = id;
            preferences.Strengths[id] = 0.9;
            library.Save(preferences);
            string source = Path.Combine(TestFiles.TempRoot(), "sea.png");
            TestFiles.WritePng(source, 8, 8);
            IOException refused = null;
            using (HoldForWriting(library))
            {
                Run(new MenuController(library, new FakePage(), () => IntPtr.Zero), Message("delete-background", "id", id));
                try { library.Import(source, false); }
                catch (IOException error) { refused = error; }
            }
            Assert.True(refused != null, "the import says it did not happen");
            Assert.True(!File.Exists(Path.Combine(library.Root, "backgrounds", "sea.png")), "the new file is not left in");
            Assert.True(library.Load().Background == null, "nothing is selected");
            Assert.Equal("文件正被其他程序使用，请稍后再试。", MenuController.Explain(refused), "the notice it gets");
        }

        [Test]
        private static void AnUndoneImportSaysWhatStoppedTheSave()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            Preferences preferences = library.Load();
            preferences.Background = id;
            library.Save(preferences);
            string settings = Path.Combine(library.Root, "settings.json");
            string source = Path.Combine(TestFiles.TempRoot(), "sea.png");
            TestFiles.WritePng(source, 8, 8);
            Exception refused = null;
            File.SetAttributes(settings, FileAttributes.ReadOnly);
            try
            {
                Run(new MenuController(library, new FakePage(), () => IntPtr.Zero), Message("delete-background", "id", id));
                try { library.Import(source, false); }
                catch (Exception error) { refused = error; }
            }
            finally { File.SetAttributes(settings, FileAttributes.Normal); }
            Assert.True(refused != null, "undone");
            Assert.Equal("没有权限读写这个文件，操作没有完成。", MenuController.Explain(refused), "the notice names the real cause");
        }

        [Test]
        private static void AnImportUnderAnEarlierVersionsSharedStrengthStillGoesIn()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            File.WriteAllText(Path.Combine(library.Root, "settings.json"), "{\"strength\":0.3}");
            string source = Path.Combine(TestFiles.TempRoot(), "sky.png");
            TestFiles.WritePng(source, 8, 8);
            using (HoldForWriting(library))
                library.Import(source, false);
            Assert.True(File.Exists(Path.Combine(library.Root, "backgrounds", "sky.png")), "imported");
        }

        [Test]
        private static void AnImportWithSettingsHeldStillGoesIn()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            library.Save(library.Load());
            string source = Path.Combine(TestFiles.TempRoot(), "sky.png");
            TestFiles.WritePng(source, 8, 8);
            using (HoldForWriting(library))
                library.Import(source, false);
            Assert.True(File.Exists(Path.Combine(library.Root, "backgrounds", "sky.png")), "imported");
        }

        [Test]
        private static void ABusyFirstFrameDoesNotTurnADeleteIntoAnError()
        {
            string root = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "intros"));
            Directory.CreateDirectory(Path.Combine(root, "cache", "intros"));
            File.WriteAllText(Path.Combine(root, "intros", "a.mp4"), "x");
            string poster = Path.Combine(root, "cache", "intros", "a.mp4.poster.png");
            File.WriteAllText(poster, "x");
            var library = new AssetLibrary(root);
            var page = new FakePage();
            using (new FileStream(poster, FileMode.Open, FileAccess.Read, FileShare.None))
                Run(new MenuController(library, page, () => IntPtr.Zero), Message("delete-intro", "id", "intros/a.mp4"));
            Assert.Equal("已删除「a」。", (string)page.State["message"], "deleted is said");
            Assert.True(!File.Exists(Path.Combine(root, "intros", "a.mp4")), "deleted");
        }

        [Test]
        private static void SystemErrorsAreNamedForWhatTheyAre()
        {
            Assert.Equal("磁盘空间不够，操作没有完成。", MenuController.Explain(new IOException("disk", unchecked((int)0x80070070))), "disk full");
            Assert.Equal("文件正被其他程序使用，请稍后再试。", MenuController.Explain(new IOException("busy", unchecked((int)0x80070020))), "in use");
            Assert.Equal("读写文件时出了问题，操作没有完成。", MenuController.Explain(new IOException("other")), "other I/O");
            Assert.Equal("文件名或文件夹路径太长，操作没有完成。", MenuController.Explain(new PathTooLongException()), "too long");
            Assert.Equal("找不到这个文件，操作没有完成。", MenuController.Explain(new FileNotFoundException("x", "C:\a.png")), "system not found");
            Assert.Equal("找不到这张背景图。", MenuController.Explain(new FileNotFoundException("找不到这张背景图。")), "our own message");
        }

        [Test]
        private static void DeletingTheShownBackgroundSaysDeletedEvenIfThePageLags()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            Preferences preferences = library.Load();
            preferences.Background = id;
            library.Save(preferences);
            var page = new FakePage { FailApply = true };
            Run(new MenuController(library, page, () => IntPtr.Zero), Message("delete-background", "id", id));
            Assert.True(((string)page.State["message"]).StartsWith("已删除「sea」。", StringComparison.Ordinal), "deleted is said");
            Assert.True(!File.Exists(Path.Combine(library.Root, "backgrounds", "sea.png")), "deleted");
        }

        [Test]
        private static void AnOversizedBackgroundCopiedInByHandCannotBeChosen()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            string big = Path.Combine(library.Root, "backgrounds", "huge.jpg");
            using (var file = new FileStream(big, FileMode.CreateNew)) file.SetLength(AssetLibrary.MaxMediaBytes + 1);
            var page = new FakePage();
            Run(new MenuController(library, page, () => IntPtr.Zero), Message("select-background", "id", "backgrounds/huge.jpg"));
            Assert.True(library.Load().Background == null, "not saved as the background");
            Assert.Equal(0, page.Calls.Count, "nothing sent into the page");
            Assert.True(((string)page.State["message"]).Contains("128 MB"), "the menu says why");
        }

        [Test]
        private static void ChoosingAnIntroSavesWithoutANotice()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            var page = new FakePage();
            Run(new MenuController(library, page, () => IntPtr.Zero), Message("select-intro", "id", null));
            Assert.True(library.Load().Intro == null, "intro cleared");
            Assert.Equal("", (string)page.State["message"], "no notice");
        }

        private static Dictionary<string, object> Request(string type, string id, string name)
        {
            var message = new Dictionary<string, object> { { "type", type }, { "id", id } };
            if (name != null) message.Add("name", name);
            return message;
        }

        [Test]
        private static void RenamingTheSelectedBackgroundKeepsItSelected()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            var page = new FakePage();
            var menu = new MenuController(library, page, () => IntPtr.Zero);
            Run(menu, Message("select-background", "id", id));
            Run(menu, Request("rename-background", id, "海边"));
            Assert.Equal("backgrounds/海边.png", library.Load().Background, "selection follows");
            Assert.Equal("已改名为「海边」。", (string)page.State["message"], "notice");
            Assert.Equal(1, page.Calls.Count, "the image did not change, so the skin is not re-applied");
        }

        [Test]
        private static void RenameErrorsAreShownInTheMenu()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            var page = new FakePage();
            Run(new MenuController(library, page, () => IntPtr.Zero), Request("rename-background", id, " "));
            Assert.Equal("名字不能为空。", (string)page.State["message"], "notice");
        }

        [Test]
        private static void DeletingTheSelectedBackgroundRestoresTheOriginalLook()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            var page = new FakePage();
            var menu = new MenuController(library, page, () => IntPtr.Zero);
            Run(menu, Message("select-background", "id", id));
            Run(menu, Request("delete-background", id, null));
            Assert.True(library.Load().Background == null, "back to the original background");
            Assert.Equal("none|0.5|True", page.Calls[1], "skin removed now");
            Assert.Equal("已删除「sea」。", (string)page.State["message"], "notice");
            Assert.Equal(0, ((object[])page.State["backgrounds"]).Length, "list updated");
        }

        [Test]
        private static void DeletingAnotherBackgroundLeavesTheSkinAlone()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            TestFiles.WritePng(Path.Combine(library.Root, "backgrounds", "sky.png"), 8, 8);
            var page = new FakePage();
            var menu = new MenuController(library, page, () => IntPtr.Zero);
            Run(menu, Message("select-background", "id", id));
            Run(menu, Request("delete-background", "backgrounds/sky.png", null));
            Assert.Equal(id, library.Load().Background, "selection kept");
            Assert.Equal(1, page.Calls.Count, "skin untouched");
        }

        [Test]
        private static void StateListsAssetsAndSelection()
        {
            string id;
            AssetLibrary library = LibraryWithBackground(out id);
            Preferences preferences = library.Load();
            preferences.Background = id;
            Dictionary<string, object> state = MenuController.BuildState(library, preferences, "hi");
            var backgrounds = (object[])state["backgrounds"];
            Assert.Equal(1, backgrounds.Length, "one background");
            Assert.Equal("sea", (string)((IDictionary<string, object>)backgrounds[0])["name"], "display name");
            Assert.Equal(id, (string)state["background"], "selection");
            Assert.Equal("hi", (string)state["message"], "message");
        }
    }
}
