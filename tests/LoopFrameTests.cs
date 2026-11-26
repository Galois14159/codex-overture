using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace CodexOverture.Tests
{
    internal static class LoopFrameTests
    {
        // The fixture is 4.8 s at 30 fps: 144 frames, frame n starting at (n - 1) / 30 s.
        private static string Sample()
        {
            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "fixtures", "sample.mp4"));
        }

        private static AssetLibrary LibraryWithIntro(string name, out string path)
        {
            string root = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(root, "intros"));
            path = Path.Combine(root, "intros", name);
            File.Copy(Sample(), path);
            return new AssetLibrary(root);
        }

        // The sample with one field of its stts box overwritten; offset counts from the box type.
        private static string SampleWithStts(int offset, uint value)
        {
            byte[] bytes = File.ReadAllBytes(Sample());
            int at = -1;
            for (int i = 0; i + 4 <= bytes.Length && at < 0; i++)
                if (bytes[i] == 's' && bytes[i + 1] == 't' && bytes[i + 2] == 't' && bytes[i + 3] == 's') at = i;
            for (int k = 0; k < 4; k++) bytes[at + offset + k] = (byte)(value >> (24 - 8 * k));
            string path = Path.Combine(TestFiles.TempRoot(), "damaged.mp4");
            File.WriteAllBytes(path, bytes);
            return path;
        }

        [Test]
        private static void ADamagedFrameTableIsRejectedInsteadOfFillingMemory()
        {
            // Box layout after "stts": version and flags, entry count, then (count, delta) pairs.
            Assert.True(Mp4Info.ReadFrames(SampleWithStts(12, 0xFFFFFFFF)) == null, "a run of four billion frames");
            Assert.True(Mp4Info.ReadFrames(SampleWithStts(8, 0x7FFFFFFF)) == null, "more entries than the box holds");
        }

        [Test]
        private static void ReadsTheSampleFrames()
        {
            VideoFrames frames = Mp4Info.ReadFrames(Sample());
            Assert.Equal(144, frames.Count, "frame count");
            // Chromium reports this frame at 2.8667 s (measured in Edge, the same engine as Codex).
            Assert.True(Math.Abs(frames.StartOf(87) - 86 / 30.0) < 1e-6, "frame 87 starts at 2.8667 s");
            Assert.True(Math.Abs(frames.End - 4.8) < 1e-6, "ends at 4.8 s");
        }

        [Test]
        private static void FrameAtPicksTheFrameOnScreen()
        {
            VideoFrames frames = Mp4Info.ReadFrames(Sample());
            Assert.Equal(85, frames.FrameAt(2.8), "a frame's own start");
            Assert.Equal(87, frames.FrameAt(2.8834), "between two frames: the earlier one");
            Assert.Equal(1, frames.FrameAt(0), "start");
            Assert.Equal(144, frames.FrameAt(99), "past the end");
        }

        [Test]
        private static void SeekTimeLandsInsideTheFrame()
        {
            VideoFrames frames = Mp4Info.ReadFrames(Sample());
            double seek = frames.SeekTimeOf(85);
            Assert.True(seek > frames.StartOf(85) && seek < frames.StartOf(86), "inside frame 85: " + seek);
            Assert.Equal(85, frames.FrameAt(seek), "round trip");
        }

        [Test]
        private static void NonVideoFilesHaveNoFrames()
        {
            string file = Path.Combine(TestFiles.TempRoot(), "fake.mp4");
            File.WriteAllText(file, "not a video");
            Assert.True(Mp4Info.ReadFrames(file) == null, "null");
        }

        [Test]
        private static void EachIntroKeepsItsOwnLoop()
        {
            string a;
            AssetLibrary library = LibraryWithIntro("a.mp4", out a);
            File.Copy(a, Path.Combine(library.Root, "intros", "b.mp4"));
            Assert.Equal(85, library.SetLoopFrame("intros/a.mp4", 85), "saved");
            Assert.Equal(85, library.LoopFrame("intros/a.mp4"), "a");
            Assert.Equal(0, library.LoopFrame("intros/b.mp4"), "b untouched, defaults to no loop");
            TimeSpan? start = library.LoopStart(a);
            Assert.True(start.HasValue && Math.Abs(start.Value.TotalSeconds - Mp4Info.ReadFrames(a).SeekTimeOf(85)) < 1e-6, "seek time");
            Assert.True(!library.LoopStart(Path.Combine(library.Root, "intros", "b.mp4")).HasValue, "b does not loop");
        }

        [Test]
        private static void LoopFramesAreClampedAndZeroClears()
        {
            string a;
            AssetLibrary library = LibraryWithIntro("a.mp4", out a);
            Assert.Equal(144, library.SetLoopFrame("intros/a.mp4", 500), "clamped to the last frame");
            Assert.True(library.LoopStart(a).HasValue, "the last frame can loop");
            Assert.Equal(0, library.SetLoopFrame("intros/a.mp4", -3), "negative means no loop");
            Assert.True(!library.Load().Loops.ContainsKey("intros/a.mp4"), "entry removed");
        }

        [Test]
        private static void SettingsStoreLoopsAsAPlainObject()
        {
            string a;
            AssetLibrary library = LibraryWithIntro("a.mp4", out a);
            library.SetLoopFrame("intros/a.mp4", 85);
            string json = File.ReadAllText(Path.Combine(library.Root, "settings.json"));
            Assert.True(json.Contains("\"loops\":{\"intros\\/a.mp4\":85}"), json);
        }

        [Test]
        private static void OldLoopFilesMoveIntoSettings()
        {
            string app = TestFiles.TempRoot();
            Directory.CreateDirectory(Path.Combine(app, "data", "intros"));
            File.Copy(Sample(), Path.Combine(app, "data", "intros", "hi.mp4"));
            File.WriteAllText(Path.Combine(app, "data", "intros", "hi.loop.json"), "{\"loopStart\":2.8}");
            AssetLibrary library = AssetLibrary.OpenData(app);
            Assert.Equal(85, library.LoopFrame("intros/hi.mp4"), "2.8 s is frame 85");
            Assert.True(!File.Exists(Path.Combine(app, "data", "intros", "hi.loop.json")), "file removed");
        }

        [Test]
        private static void TheMenuSavesLoopsAndSendsTheVideo()
        {
            string a;
            AssetLibrary library = LibraryWithIntro("a.mp4", out a);
            var page = new LoopPage();
            var menu = new MenuController(library, page, () => IntPtr.Zero);
            Run(menu, new Dictionary<string, object> { { "type", "loop" }, { "id", "intros/a.mp4" }, { "frame", 30.0 } });
            Assert.Equal(30, library.LoopFrame("intros/a.mp4"), "saved");
            Assert.True(page.State == null, "no state push on success");
            Run(menu, new Dictionary<string, object> { { "type", "video" }, { "id", "intros/a.mp4" }, { "kind", "intro" } });
            Assert.Equal("intros/a.mp4|a.mp4", page.LoopVideo, "video sent");
            Run(menu, new Dictionary<string, object> { { "type", "video" }, { "id", "intros/gone.mp4" }, { "kind", "intro" } });
            Assert.Equal("intros/gone.mp4|none", page.LoopVideo, "a missing video is answered with none");
            Assert.True(page.State == null, "no notice for a missing preview video");
            var state = MenuController.BuildState(library, library.Load(), "");
            var intro = (IDictionary<string, object>)((object[])state["intros"])[0];
            Assert.Equal(144, (int)intro["frames"], "frames in state");
            Assert.Equal(30, (int)intro["loop"], "loop in state");
        }

        private static void Run(MenuController menu, Dictionary<string, object> message)
        {
            if (!menu.HandleAsync(message).Wait(10000)) throw new Exception("menu request did not finish");
        }

        private sealed class LoopPage : ISkinPage
        {
            internal object State;
            internal string LoopVideo;

            public Task ApplySkinAsync(Preferences preferences, bool evaluateNow) { return Task.FromResult(0); }

            public Task SendMenuStateAsync(object state)
            {
                State = state;
                return Task.FromResult(0);
            }

            public Task SendPreviewAsync(string id, string dataUrl) { return Task.FromResult(0); }

            public Task SendVideoAsync(string id, string videoPath)
            {
                LoopVideo = id + "|" + (videoPath == null ? "none" : Path.GetFileName(videoPath));
                return Task.FromResult(0);
            }
        }
    }
}
