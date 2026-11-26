using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace CodexOverture
{
    internal static class Shortcut
    {
        internal static void Create(string path, string target, string description)
        {
            var link = (IShellLinkW)new ShellLink();
            link.SetPath(target);
            link.SetWorkingDirectory(Path.GetDirectoryName(target));
            link.SetDescription(description);
            link.SetIconLocation(target, 0);
            ((IPersistFile)link).Save(path, true);
        }

        internal static string ReadTarget(string path)
        {
            if (!File.Exists(path)) return null;
            var link = (IShellLinkW)new ShellLink();
            ((IPersistFile)link).Load(path, 0);
            var target = new StringBuilder(1024);
            link.GetPath(target, target.Capacity, IntPtr.Zero, 0x4);
            return target.ToString();
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink
        {
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int capacity, IntPtr findData, uint flags);
            void GetIDList(out IntPtr list);
            void SetIDList(IntPtr list);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int capacity);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder directory, int capacity);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string directory);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arguments, int capacity);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
            void GetHotkey(out short hotkey);
            void SetHotkey(short hotkey);
            void GetShowCmd(out int show);
            void SetShowCmd(int show);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
            void Resolve(IntPtr window, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
        }
    }

    // First run creates the 「Codex Overture」 shortcuts. Later runs only repair shortcuts that
    // still point to an old copy of the folder, so a shortcut the user deleted stays deleted.
    internal static class Setup
    {
        internal const string ShortcutFile = "Codex Overture.lnk";

        internal static string ExePath
        {
            get { return Path.GetFullPath(Assembly.GetExecutingAssembly().Location); }
        }

        internal static string[] ShortcutPaths()
        {
            return new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ShortcutFile),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), ShortcutFile)
            };
        }

        internal static void EnsureShortcuts(AssetLibrary library, string[] paths, string exe)
        {
            Preferences preferences = library.Load();
            foreach (string path in paths)
            {
                string target = Shortcut.ReadTarget(path);
                bool create = target == null
                    ? !preferences.SetupDone
                    : string.IsNullOrEmpty(target) || !string.Equals(Path.GetFullPath(target), exe, StringComparison.OrdinalIgnoreCase);
                if (create) Shortcut.Create(path, exe, "带开场动画和皮肤打开 Codex");
            }
            if (preferences.SetupDone) return;
            preferences.SetupDone = true;
            library.Save(preferences);
        }

        internal static int Uninstall(string[] paths)
        {
            int removed = 0;
            foreach (string path in paths)
            {
                string target = Shortcut.ReadTarget(path);
                if (target == null || !string.Equals(Path.GetFileName(target), "Codex Overture.exe", StringComparison.OrdinalIgnoreCase))
                    continue;
                File.Delete(path);
                removed++;
            }
            return removed;
        }
    }
}
