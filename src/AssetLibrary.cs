using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Windows.Media.Imaging;
using System.Xml;

namespace CodexOverture
{
    [DataContract]
    internal sealed class Preferences
    {
        internal const double DefaultStrength = 0.5;

        // How the background image is laid out: under the whole window, or only inside the chat card.
        internal const string WindowLayout = "window";
        internal const string CardLayout = "card";

        [DataMember(Name = "background")]
        internal string Background { get; set; }

        [DataMember(Name = "intro")]
        internal string Intro { get; set; }

        // Each background's strength (0 to 1), keyed by "backgrounds/<file>". A background that is
        // not listed uses DefaultStrength.
        [DataMember(Name = "strengths")]
        internal Dictionary<string, double> Strengths { get; set; }

        // The order the menu lists assets in, as the user dragged them: ids like "backgrounds/<file>".
        // Assets not listed (new imports) follow, by name.
        [DataMember(Name = "backgroundOrder")]
        internal List<string> BackgroundOrder { get; set; }

        [DataMember(Name = "introOrder")]
        internal List<string> IntroOrder { get; set; }

        internal List<string> OrderOf(bool video)
        {
            return video ? IntroOrder : BackgroundOrder;
        }

        // Earlier versions had one strength for every background. Read once, never written back.
        [DataMember(Name = "strength", EmitDefaultValue = false)]
        internal double? SharedStrength { get; set; }

        // The strength of the background in use.
        internal double Strength
        {
            get { return StrengthOf(Background); }
        }

        internal double StrengthOf(string background)
        {
            double value;
            return background != null && Strengths != null && Strengths.TryGetValue(background, out value) ? value : DefaultStrength;
        }

        [DataMember(Name = "setup")]
        internal bool SetupDone { get; set; }

        [DataMember(Name = "layout")]
        internal string Layout { get; set; }

        // Each intro's loop start as a frame number from 1, keyed by "intros/<file>". An intro
        // that is not listed, or listed with 0, does not loop.
        [DataMember(Name = "loops")]
        internal Dictionary<string, int> Loops { get; set; }

        internal Preferences()
        {
            Layout = CardLayout;
            Loops = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Strengths = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            BackgroundOrder = new List<string>();
            IntroOrder = new List<string>();
        }

        [OnDeserializing]
        private void SetDefaults(StreamingContext context)
        {
            Layout = CardLayout;
        }
    }

    // Earlier versions kept an intro's loop start in "<name>.loop.json" beside it.
    [DataContract]
    internal sealed class IntroLoop
    {
        [DataMember(Name = "loopStart")]
        internal double LoopStart { get; set; }
    }

    internal sealed class Asset
    {
        internal Asset(string folder, string fileName)
        {
            DisplayName = Path.GetFileNameWithoutExtension(fileName);
            RelativePath = folder + "/" + fileName;
        }

        internal string DisplayName { get; private set; }
        internal string RelativePath { get; private set; }
    }

    internal sealed class AssetLibrary
    {
        // Intros and backgrounds travel into the Codex page in one piece, see IntroTransfer.
        internal const long MaxMediaBytes = 128L * 1024 * 1024;
        internal const int MaxVideoSeconds = 30;

        // Imports refuse such files; one copied into data by hand is still listed.
        internal static bool TooBig(string path)
        {
            try { return new FileInfo(path).Length > MaxMediaBytes; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private const string LegacyLoopExtension = ".loop.json";

        // Settings hold a dictionary of loop frames; the simple format writes it as a plain
        // JSON object instead of a list of {Key, Value} pairs.
        private static readonly DataContractJsonSerializerSettings JsonSettings =
            new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true };

        // A background is a PNG or JPG image or a looping MP4; an intro is always an MP4.
        private static readonly string[] BackgroundExtensions = { ".png", ".jpg", ".jpeg", ".mp4" };
        private static readonly string[] IntroExtensions = { ".mp4" };

        internal static bool IsVideo(string path)
        {
            return path != null && string.Equals(Path.GetExtension(path), ".mp4", StringComparison.OrdinalIgnoreCase);
        }

        internal static string ImportFilter(bool video)
        {
            return video
                ? "MP4 视频 (*.mp4)|*.mp4"
                : "图片或视频 (*.png;*.jpg;*.jpeg;*.mp4)|*.png;*.jpg;*.jpeg;*.mp4";
        }

        private readonly string settingsPath;

        internal AssetLibrary(string root)
        {
            Root = Path.GetFullPath(root);
            settingsPath = Path.Combine(Root, "settings.json");
        }

        internal string Root { get; private set; }

        // Everything the user owns (settings and imported files) lives in "data" next to the exe.
        // A release contains no "data" folder, so unpacking an update over the old one leaves it
        // alone. Earlier versions kept these items beside the exe; they are moved in once.
        internal static AssetLibrary OpenData(string appFolder)
        {
            string data = Path.Combine(appFolder, "data");
            foreach (string name in new[] { "settings.json", "backgrounds", "intros" })
            {
                try { MoveIntoData(Path.Combine(appFolder, name), Path.Combine(data, name)); }
                catch (IOException error) { Log.Write("moving " + name + " into data failed: " + error.Message); }
                catch (UnauthorizedAccessException error) { Log.Write("moving " + name + " into data failed: " + error.Message); }
            }
            var library = new AssetLibrary(data);
            // Tidying files from earlier versions must never stop the launch.
            try
            {
                library.MoveOldPosters();
                library.MoveLoopFiles();
            }
            catch (IOException error) { Log.Write("tidying old files failed: " + error.Message); }
            catch (UnauthorizedAccessException error) { Log.Write("tidying old files failed: " + error.Message); }
            return library;
        }

        // Generated files (video first frames) live in data\cache, so the asset folders hold
        // only what the user imported. Deleting the cache is safe; posters are made again.
        internal string CacheFolder
        {
            get { return Path.Combine(Root, "cache"); }
        }

        // A video's first frame: data\cache\intros\<file>.poster.png or ...\backgrounds\...
        internal string PosterFor(string assetPath)
        {
            string folder = Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(assetPath)));
            return Path.Combine(CacheFolder, folder, Path.GetFileName(assetPath) + ".poster.png");
        }

        // Earlier versions kept "<name>.poster.png" next to each intro.
        private void MoveOldPosters()
        {
            string intros = Path.Combine(Root, "intros");
            if (!Directory.Exists(intros)) return;
            foreach (string old in Directory.GetFiles(intros, "*.poster.png"))
            {
                string video = old.Substring(0, old.Length - ".poster.png".Length) + ".mp4";
                string target = PosterFor(video);
                try
                {
                    if (File.Exists(target)) File.Delete(old);
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        File.Move(old, target);
                    }
                }
                catch (IOException error) { Log.Write("moving " + old + " into the cache failed: " + error.Message); }
                catch (UnauthorizedAccessException error) { Log.Write("moving " + old + " into the cache failed: " + error.Message); }
            }
        }

        // Drops cached posters whose video was renamed or deleted outside the menu.
        internal void PruneCache()
        {
            foreach (bool video in new[] { true, false })
            {
                string folder = Path.Combine(CacheFolder, Folder(video));
                if (!Directory.Exists(folder)) continue;
                var keep = new HashSet<string>(List(video).Select(asset => Path.GetFileName(asset.RelativePath) + ".poster.png"),
                    StringComparer.OrdinalIgnoreCase);
                foreach (string file in Directory.GetFiles(folder))
                {
                    if (keep.Contains(Path.GetFileName(file))) continue;
                    // A poster being written right now; a crashed child's leftovers go later.
                    if (file.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)
                        && File.GetLastWriteTimeUtc(file) > DateTime.UtcNow.AddMinutes(-1)) continue;
                    try { File.Delete(file); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static void MoveIntoData(string source, string destination)
        {
            if (File.Exists(source))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                if (!File.Exists(destination)) File.Move(source, destination);
                return;
            }
            if (!Directory.Exists(source) || IsLink(source)) return;
            if (!Directory.Exists(destination))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                Directory.Move(source, destination);
                return;
            }
            // Both exist: bring over what is not there yet, and keep anything that clashes.
            foreach (string file in Directory.GetFiles(source))
            {
                string target = Path.Combine(destination, Path.GetFileName(file));
                if (!File.Exists(target)) File.Move(file, target);
            }
            if (!Directory.EnumerateFileSystemEntries(source).Any()) Directory.Delete(source);
        }

        internal Preferences Load()
        {
            return Load(true);
        }

        // Unnormalized, the settings say what is written down, not what an earlier version's shared
        // strength or the files present make of it.
        private Preferences Load(bool normalize)
        {
            // Antivirus or a sync client may hold settings.json for a moment. Falling back to the
            // defaults instead would let the next save wipe the user's settings.
            for (int attempt = 1; ; attempt++)
            {
                try { return Read(normalize); }
                catch (IOException)
                {
                    if (attempt == 3) throw;
                }
                Thread.Sleep(100);
            }
        }

        private Preferences Read(bool normalize)
        {
            try
            {
                using (var stream = new FileStream(settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                {
                    var serializer = new DataContractJsonSerializer(typeof(Preferences), JsonSettings);
                    var preferences = (Preferences)serializer.ReadObject(stream);
                    return preferences == null ? Defaults() : normalize ? Normalize(preferences) : preferences;
                }
            }
            catch (FileNotFoundException) { return Defaults(); }
            catch (DirectoryNotFoundException) { return Defaults(); }
            catch (SerializationException) { return Defaults(); }
            catch (XmlException) { return Defaults(); }
        }

        internal void Save(Preferences preferences)
        {
            if (preferences == null)
                throw new ArgumentNullException("preferences");

            Directory.CreateDirectory(Root);
            string stagedPath = TemporaryPath(Root);
            try
            {
                using (var stream = new FileStream(stagedPath, FileMode.CreateNew, FileAccess.Write))
                {
                    var serializer = new DataContractJsonSerializer(typeof(Preferences), JsonSettings);
                    serializer.WriteObject(stream, Normalize(preferences));
                    stream.Flush(true);
                }

                // Like Load, a moment's wait for antivirus or a sync client holding settings.json:
                // a rename or delete has already moved the file by the time it saves.
                for (int attempt = 1; ; attempt++)
                {
                    try
                    {
                        if (File.Exists(settingsPath)) File.Replace(stagedPath, settingsPath, null);
                        else File.Move(stagedPath, settingsPath);
                        break;
                    }
                    catch (IOException)
                    {
                        if (attempt == 3) throw;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        if (attempt == 3) throw;
                    }
                    Thread.Sleep(100);
                }
            }
            finally
            {
                File.Delete(stagedPath);
            }
        }

        internal IList<Asset> List(bool video)
        {
            string folder = Folder(video);
            string directory = Path.Combine(Root, folder);
            if (!Directory.Exists(directory) || IsLink(directory))
                return new List<Asset>();

            return Directory.EnumerateFiles(directory)
                .Where(path => HasExtension(path, video) && !IsLink(path))
                .Select(path => new Asset(folder, Path.GetFileName(path)))
                .OrderBy(asset => asset.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        // The assets as the menu shows them: in the saved order, then any others by name.
        internal IList<Asset> Ordered(bool video, Preferences preferences)
        {
            IList<Asset> assets = List(video);
            List<string> order = preferences.OrderOf(video) ?? new List<string>();
            return assets
                .Select(asset => new { asset, at = order.FindIndex(id => string.Equals(id, asset.RelativePath, StringComparison.OrdinalIgnoreCase)) })
                .OrderBy(entry => entry.at < 0 ? int.MaxValue : entry.at)
                .Select(entry => entry.asset)
                .ToList();
        }

        // Saves the order the user dragged the assets into. Unknown ids are dropped.
        internal void SetOrder(bool video, IEnumerable<string> ids)
        {
            Preferences preferences = Load();
            List<string> order = preferences.OrderOf(video);
            order.Clear();
            order.AddRange(ids.Where(id => id != null));
            Save(preferences);
        }

        internal Asset Import(string source, bool video)
        {
            if (string.IsNullOrEmpty(source) || !HasExtension(source, video))
                throw new InvalidDataException(video ? "请选择 MP4 视频。" : "请选择 PNG、JPG 图片或 MP4 视频。");

            // Every file, image or video, travels into the Codex page unchanged and in one piece.
            if (new FileInfo(source).Length > MaxMediaBytes)
                throw new InvalidDataException((video ? "开场视频" : IsVideo(source) ? "背景视频" : "背景图片") + "不能超过 128 MB。");

            string folder = Folder(video);
            string directory = Path.Combine(Root, folder);
            Directory.CreateDirectory(directory);
            if (IsLink(directory))
                throw new InvalidDataException("素材文件夹不能是指向别处的链接，请把它换回普通文件夹。");

            // Read before the new file is in: entries for a deleted file of the same name (left by a
            // save that could not be written) are dropped now, and must not come back with the import.
            Preferences before = null;
            // Why settings.json could not be read or written, for the menu if the import is undone.
            Exception unsaved = null;
            try { before = Load(); }
            catch (IOException error) { Log.Write("reading settings before an import failed: " + error.Message); unsaved = error; }
            catch (UnauthorizedAccessException error) { Log.Write("reading settings before an import failed: " + error.Message); unsaved = error; }

            string stagedPath = TemporaryPath(directory);
            Asset imported = null;
            try
            {
                using (var input = File.OpenRead(source))
                using (var output = new FileStream(stagedPath, FileMode.CreateNew, FileAccess.Write))
                    input.CopyTo(output);

                string extension = Path.GetExtension(source).ToLowerInvariant();
                Validate(stagedPath, extension);
                if (IsVideo(source)) CheckDuration(stagedPath, video);

                string name = Path.GetFileNameWithoutExtension(source);
                for (int number = 1; ; number++)
                {
                    string suffix = number == 1 ? "" : " (" + number.ToString(CultureInfo.InvariantCulture) + ")";
                    string fileName = name + suffix + extension;
                    string destination = Path.Combine(directory, fileName);
                    // The menu shows names without extensions, so "sea.png" also takes "sea.jpg".
                    if (NameTaken(video, name + suffix, null)) continue;
                    try
                    {
                        File.Move(stagedPath, destination);
                        imported = new Asset(folder, fileName);
                        break;
                    }
                    catch (IOException)
                    {
                        if (!File.Exists(destination) && !Directory.Exists(destination))
                            throw;
                    }
                }
            }
            finally
            {
                File.Delete(stagedPath);
            }

            // A new asset goes last, next to the import row, and the order is written down, so a
            // later rename does not move anything. The file is in by now: a locked settings.json
            // only costs the order, not the import.
            if (before != null)
            {
                try
                {
                    Preferences preferences = before;
                    List<string> order = preferences.OrderOf(video);
                    List<string> shown = Shown(video, preferences);
                    order.Clear();
                    order.AddRange(shown.Where(id => !string.Equals(id, imported.RelativePath, StringComparison.OrdinalIgnoreCase)));
                    order.Add(imported.RelativePath);
                    Save(preferences);
                    return imported;
                }
                catch (IOException error) { Log.Write("saving the order after an import failed: " + error.Message); unsaved = error; }
                catch (UnauthorizedAccessException error) { Log.Write("saving the order after an import failed: " + error.Message); unsaved = error; }
            }
            // Entries a failed delete left in settings.json now match the new file, and the next read
            // would hand it the deleted file's selection, strength or loop: then the import is undone,
            // and the menu says what stopped the save.
            string path = Path.Combine(Root, folder, Path.GetFileName(imported.RelativePath));
            if (!Inherits(path, video)) return imported;
            try { File.Delete(path); }
            catch (IOException error) { Log.Write("undoing the import of " + path + " failed: " + error.Message); }
            catch (UnauthorizedAccessException error) { Log.Write("undoing the import of " + path + " failed: " + error.Message); }
            throw unsaved;
        }

        // Whether settings.json, as written, holds entries that resolve to this file. One that cannot
        // be read may.
        private bool Inherits(string path, bool video)
        {
            Preferences written;
            try { written = Load(false); }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return true; }
            Func<string, bool> names = id => string.Equals(Resolve(id, video), path, StringComparison.OrdinalIgnoreCase);
            if (names(video ? written.Intro : written.Background)) return true;
            IEnumerable<string> keys = video ? (written.Loops ?? new Dictionary<string, int>()).Keys
                : (IEnumerable<string>)(written.Strengths ?? new Dictionary<string, double>()).Keys;
            return keys.Any(names) || (written.OrderOf(video) ?? new List<string>()).Any(names);
        }

        // The ids in the order the menu shows them. Without a saved order that is by name.
        private List<string> Shown(bool video, Preferences preferences)
        {
            return Ordered(video, preferences).Select(asset => asset.RelativePath).ToList();
        }

        // Renames an asset in place; an intro's loop config and any cached poster move with it, and a
        // selected asset stays selected under its new name.
        internal Asset Rename(string relative, string newName, bool video)
        {
            string path = Resolve(relative, video);
            if (path == null)
                throw new FileNotFoundException(video ? "找不到这个开场动画。" : "找不到这张背景图。");

            string name = (newName ?? "").Trim();
            if (name.Length == 0)
                throw new InvalidDataException("名字不能为空。");
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name == "." || name == "..")
                throw new InvalidDataException("名字不能包含 \\ / : * ? \" < > | 这些字符。");

            string folder = Folder(video);
            string fileName = name + Path.GetExtension(path);
            string destination = Path.Combine(Root, folder, fileName);
            if (string.Equals(destination, path, StringComparison.Ordinal))
                return new Asset(folder, fileName);
            // Names ignore case and extension: "B" collides with "b.png" unless it is the same file.
            if (NameTaken(video, name, path))
            {
                string existing = List(video).Select(asset => asset.DisplayName)
                    .FirstOrDefault(display => string.Equals(display, name, StringComparison.OrdinalIgnoreCase)) ?? name;
                throw new InvalidDataException("已经有一个叫「" + existing + "」的" + (video ? "开场动画" : "背景") + "了。");
            }

            // Read the selection before moving: afterwards the old name no longer resolves.
            Preferences preferences = Load();
            string selected = video ? preferences.Intro : preferences.Background;
            List<string> shown = Shown(video, preferences);
            File.Move(path, destination);
            string poster = PosterFor(path);
            if (File.Exists(poster))
            {
                string target = PosterFor(destination);
                // The poster is only a cache: if it is busy, it is made again later, and the
                // settings below still follow the new name.
                try
                {
                    // A rename that only changes case moves the poster onto itself; keep it.
                    if (!string.Equals(target, poster, StringComparison.OrdinalIgnoreCase) && File.Exists(target)) File.Delete(target);
                    File.Move(poster, target);
                }
                catch (IOException error) { Log.Write("moving the poster of " + fileName + " failed: " + error.Message); }
                catch (UnauthorizedAccessException error) { Log.Write("moving the poster of " + fileName + " failed: " + error.Message); }
            }

            var renamed = new Asset(folder, fileName);
            string old = folder + "/" + Path.GetFileName(path);
            bool changed = false;
            if (string.Equals(selected, old, StringComparison.OrdinalIgnoreCase))
            {
                if (video) preferences.Intro = renamed.RelativePath;
                else preferences.Background = renamed.RelativePath;
                changed = true;
            }
            int loop;
            if (video && preferences.Loops.TryGetValue(old, out loop))
            {
                preferences.Loops.Remove(old);
                preferences.Loops[renamed.RelativePath] = loop;
                changed = true;
            }
            // The list keeps its order: the new name takes the old one's place.
            List<string> order = preferences.OrderOf(video);
            order.Clear();
            order.AddRange(shown);
            int place = order.FindIndex(id => string.Equals(id, old, StringComparison.OrdinalIgnoreCase));
            if (place >= 0)
            {
                order[place] = renamed.RelativePath;
                changed = true;
            }
            double strength;
            if (!video && preferences.Strengths.TryGetValue(old, out strength))
            {
                preferences.Strengths.Remove(old);
                preferences.Strengths[renamed.RelativePath] = strength;
                changed = true;
            }
            if (changed)
            {
                try { Save(preferences); }
                catch (Exception)
                {
                    // The settings still name the old file: put it back, so nothing tied to it is
                    // lost and the user can simply try again.
                    try
                    {
                        File.Move(destination, path);
                        string movedPoster = PosterFor(destination);
                        if (File.Exists(movedPoster) && !File.Exists(poster)) File.Move(movedPoster, poster);
                    }
                    catch (IOException error) { Log.Write("putting " + fileName + " back failed: " + error.Message); }
                    catch (UnauthorizedAccessException error) { Log.Write("putting " + fileName + " back failed: " + error.Message); }
                    throw;
                }
            }
            return renamed;
        }

        // Deleting the selected asset falls back to 「无」.
        internal void Delete(string relative, bool video)
        {
            string path = Resolve(relative, video);
            if (path == null)
                throw new FileNotFoundException(video ? "找不到这个开场动画。" : "找不到这张背景图。");

            Preferences preferences = Load();
            string selected = video ? preferences.Intro : preferences.Background;
            File.Delete(path);
            string poster = PosterFor(path);
            // The first frame is only a cache, as in Rename: a busy one is pruned later instead of
            // turning a delete that worked into an error.
            try { if (File.Exists(poster)) File.Delete(poster); }
            catch (IOException error) { Log.Write("deleting the poster of " + path + " failed: " + error.Message); }
            catch (UnauthorizedAccessException error) { Log.Write("deleting the poster of " + path + " failed: " + error.Message); }
            // Saving drops the selection, loop, strength and order entries, since the file no longer resolves.
            string id = Folder(video) + "/" + Path.GetFileName(path);
            // The file is gone either way. An entry left in a settings file that cannot be written now
            // is dropped by Normalize on the next read, so this is not worth failing the delete for.
            if (string.Equals(selected, id, StringComparison.OrdinalIgnoreCase) || preferences.Loops.ContainsKey(id) ||
                preferences.Strengths.ContainsKey(id) || preferences.OrderOf(video).Contains(id, StringComparer.OrdinalIgnoreCase))
            {
                try { Save(preferences); }
                catch (IOException error) { Log.Write("saving settings after deleting " + id + " failed: " + error.Message); }
                catch (UnauthorizedAccessException error) { Log.Write("saving settings after deleting " + id + " failed: " + error.Message); }
            }
        }

        internal string Resolve(string relative, bool video)
        {
            if (string.IsNullOrEmpty(relative))
                return null;

            string folder = Folder(video);
            string[] parts = relative.Replace('\\', '/').Split('/');
            if (parts.Length != 2 || !parts[0].Equals(folder, StringComparison.OrdinalIgnoreCase))
                return null;

            string fileName = parts[1];
            if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !HasExtension(fileName, video))
                return null;

            string directory = Path.Combine(Root, folder);
            string path = Path.Combine(directory, fileName);
            if (!File.Exists(path) || IsLink(directory) || IsLink(path))
                return null;

            return path;
        }

        // The intro's loop start frame (1-based), or 0 when it does not loop.
        internal int LoopFrame(string relativeIntro)
        {
            int frame;
            return relativeIntro != null && Load().Loops.TryGetValue(relativeIntro, out frame) ? frame : 0;
        }

        // Saves the intro's loop start, kept within what the video allows; returns the value saved.
        internal int SetLoopFrame(string relativeIntro, int frame)
        {
            string path = Resolve(relativeIntro, true);
            if (path == null)
                throw new FileNotFoundException("找不到这个开场动画。");
            VideoFrames frames = Mp4Info.ReadFrames(path);
            if (frames == null)
                throw new InvalidDataException("无法读取这个视频的帧。");
            int value = Math.Max(0, Math.Min(frame, frames.Count));
            Preferences preferences = Load();
            string id = Folder(true) + "/" + Path.GetFileName(path);
            if (value == 0) preferences.Loops.Remove(id);
            else preferences.Loops[id] = value;
            Save(preferences);
            return value;
        }

        // Where the intro's loop begins, in seconds, or null when it does not loop. The segment
        // from there to the end of the video repeats until Codex is ready.
        internal TimeSpan? LoopStart(string introPath)
        {
            int frame = LoopFrame(Folder(true) + "/" + Path.GetFileName(introPath));
            if (frame <= 0) return null;
            VideoFrames frames = Mp4Info.ReadFrames(introPath);
            if (frames == null || frame > frames.Count) return null;
            // FromSeconds would round to whole milliseconds.
            return TimeSpan.FromTicks((long)Math.Round(frames.SeekTimeOf(frame) * TimeSpan.TicksPerSecond));
        }

        // Earlier versions kept "<name>.loop.json" (seconds) beside the intro; the value moves
        // into settings as a frame number and the file goes away. A file whose video is missing
        // or unreadable stays, so nothing is lost.
        private void MoveLoopFiles()
        {
            string intros = Path.Combine(Root, Folder(true));
            if (!Directory.Exists(intros)) return;
            foreach (string file in Directory.GetFiles(intros, "*" + LegacyLoopExtension))
            {
                string video = file.Substring(0, file.Length - LegacyLoopExtension.Length) + ".mp4";
                if (!File.Exists(video)) continue;
                VideoFrames frames = Mp4Info.ReadFrames(video);
                if (frames == null) continue;
                try
                {
                    Preferences preferences = Load();
                    string id = Folder(true) + "/" + Path.GetFileName(video);
                    double? seconds = ReadLoopFile(file);
                    if (!preferences.Loops.ContainsKey(id) && seconds.HasValue)
                    {
                        int frame = frames.FrameAt(seconds.Value);
                        if (frame > 0)
                        {
                            preferences.Loops[id] = frame;
                            Save(preferences);
                        }
                    }
                    File.Delete(file);
                }
                catch (IOException error) { Log.Write("moving " + file + " into settings failed: " + error.Message); }
                catch (UnauthorizedAccessException error) { Log.Write("moving " + file + " into settings failed: " + error.Message); }
            }
        }

        private static double? ReadLoopFile(string path)
        {
            try
            {
                if (!File.Exists(path) || IsLink(path))
                    return null;

                using (var stream = File.OpenRead(path))
                {
                    var loop = (IntroLoop)new DataContractJsonSerializer(typeof(IntroLoop)).ReadObject(stream);
                    if (loop == null || double.IsNaN(loop.LoopStart) || double.IsInfinity(loop.LoopStart) || loop.LoopStart <= 0)
                        return null;
                    return loop.LoopStart;
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (SerializationException) { return null; }
            catch (XmlException) { return null; }
            catch (OverflowException) { return null; }
        }

        // Nothing is bundled: a new user starts with Codex's own look and no intro.
        private static Preferences Defaults()
        {
            return new Preferences();
        }

        private Preferences Normalize(Preferences preferences)
        {
            string background = Resolve(preferences.Background, false);
            string intro = Resolve(preferences.Intro, true);
            var normalized = new Preferences
            {
                Background = background == null ? null : Folder(false) + "/" + Path.GetFileName(background),
                Intro = intro == null ? null : Folder(true) + "/" + Path.GetFileName(intro),
                SetupDone = preferences.SetupDone,
                Layout = preferences.Layout == Preferences.WindowLayout ? Preferences.WindowLayout : Preferences.CardLayout
            };
            foreach (bool video in new[] { false, true })
            {
                List<string> target = normalized.OrderOf(video);
                foreach (string id in preferences.OrderOf(video) ?? new List<string>())
                {
                    string path = Resolve(id, video);
                    if (path == null) continue;
                    string clean = Folder(video) + "/" + Path.GetFileName(path);
                    if (!target.Contains(clean, StringComparer.OrdinalIgnoreCase)) target.Add(clean);
                }
            }
            // Strengths for backgrounds that are gone are dropped. A shared strength from an
            // earlier version becomes every existing background's own.
            foreach (KeyValuePair<string, double> strength in preferences.Strengths ?? new Dictionary<string, double>())
            {
                string path = Resolve(strength.Key, false);
                if (path != null && !double.IsNaN(strength.Value))
                    normalized.Strengths[Folder(false) + "/" + Path.GetFileName(path)] = Math.Max(0, Math.Min(1, strength.Value));
            }
            if (preferences.SharedStrength.HasValue && !double.IsNaN(preferences.SharedStrength.Value))
            {
                double shared = Math.Max(0, Math.Min(1, preferences.SharedStrength.Value));
                foreach (Asset asset in List(false))
                    if (!normalized.Strengths.ContainsKey(asset.RelativePath)) normalized.Strengths[asset.RelativePath] = shared;
            }
            // Loop entries for intros that are gone, and zeros, are dropped.
            foreach (KeyValuePair<string, int> loop in preferences.Loops ?? new Dictionary<string, int>())
            {
                string path = Resolve(loop.Key, true);
                if (path != null && loop.Value > 0) normalized.Loops[Folder(true) + "/" + Path.GetFileName(path)] = loop.Value;
            }
            return normalized;
        }

        private bool NameTaken(bool video, string name, string except)
        {
            string directory = Path.Combine(Root, Folder(video));
            return List(video).Any(asset =>
                string.Equals(asset.DisplayName, name, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Path.Combine(directory, Path.GetFileName(asset.RelativePath)), except, StringComparison.OrdinalIgnoreCase));
        }

        // Encoders often run a few frames or audio samples past the nominal length, so a clip
        // cut at exactly 30 s may report 30.03 s; half a second of slack lets it through.
        private static void CheckDuration(string path, bool intro)
        {
            double? seconds;
            try { seconds = Mp4Info.ReadDurationSeconds(path); }
            catch (EndOfStreamException) { seconds = null; }
            if (seconds == null)
                throw new InvalidDataException("无法读取这个视频的时长。");
            if (seconds.Value > MaxVideoSeconds + 0.5)
                throw new InvalidDataException((intro ? "开场视频" : "背景视频") + "不能超过 " + MaxVideoSeconds + " 秒。");
        }

        private static void Validate(string path, string extension)
        {
            using (var stream = File.OpenRead(path))
            {
                if (extension == ".mp4")
                {
                    byte[] header = new byte[8];
                    if (stream.Read(header, 0, header.Length) == header.Length &&
                        header[4] == 'f' && header[5] == 't' && header[6] == 'y' && header[7] == 'p')
                    {
                        uint size = ((uint)header[0] << 24) | ((uint)header[1] << 16) | ((uint)header[2] << 8) | header[3];
                        if (size >= 16 && size <= stream.Length)
                            return;
                    }

                    throw new InvalidDataException("无法识别这个 MP4 文件。");
                }

                const string unreadable = "无法读取这张图片。";
                try
                {
                    BitmapDecoder decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count > 0 && decoder.Frames[0].PixelWidth > 0)
                        return;
                }
                catch (FileFormatException exception)
                {
                    throw new InvalidDataException(unreadable, exception);
                }
                catch (NotSupportedException exception)
                {
                    throw new InvalidDataException(unreadable, exception);
                }
                catch (ArgumentException exception)
                {
                    throw new InvalidDataException(unreadable, exception);
                }

                throw new InvalidDataException(unreadable);
            }
        }

        private static string Folder(bool video)
        {
            return video ? "intros" : "backgrounds";
        }

        private static bool HasExtension(string path, bool video)
        {
            string extension = Path.GetExtension(path);
            return (video ? IntroExtensions : BackgroundExtensions)
                .Any(allowed => string.Equals(extension, allowed, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsLink(string path)
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }

        private static string TemporaryPath(string directory)
        {
            return Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        }
    }
}
