using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace CodexOverture
{
    internal enum CodexState
    {
        NotRunning,
        RunningWithCdp,
        RunningWithoutCdp
    }

    // The Microsoft Store build of Codex. Launching through the activation manager with
    // debugging arguments follows Terra Skin Studio's verified path (MIT).
    internal static class CodexApp
    {
        internal const string PackageFamily = "OpenAI.Codex_2p2nqsd0c76g0";
        internal const int CdpPort = 9347;
        internal static readonly string CdpArguments =
            "--remote-debugging-address=127.0.0.1 --remote-debugging-port=" + CdpPort;

        internal static string PackageFullName()
        {
            const uint headOnly = 0x10;
            uint count = 0, length = 0;
            NativeMethods.FindPackagesByPackageFamily(PackageFamily, headOnly, ref count, null, ref length, null, null);
            if (count == 0 || length == 0) return null;
            var names = new IntPtr[count];
            var buffer = new char[length];
            var properties = new uint[count];
            if (NativeMethods.FindPackagesByPackageFamily(PackageFamily, headOnly, ref count, names, ref length, buffer, properties) != 0)
                return null;
            int end = Array.IndexOf(buffer, '\0');
            return new string(buffer, 0, end < 0 ? buffer.Length : end);
        }

        // Without CDP this only hands the activation to a running Codex, which shows its window.
        internal static uint Activate(bool withCdp)
        {
            var manager = (IApplicationActivationManager)new ApplicationActivationManager();
            uint processId;
            int result = manager.ActivateApplication(PackageFamily + "!App", withCdp ? CdpArguments : null, 0x2, out processId);
            Marshal.ThrowExceptionForHR(result);
            return processId;
        }

        internal static bool IsCdpPortOpen(int timeoutMs)
        {
            using (var client = new TcpClient())
            {
                try
                {
                    IAsyncResult attempt = client.BeginConnect(IPAddress.Loopback, CdpPort, null, null);
                    if (!attempt.AsyncWaitHandle.WaitOne(timeoutMs)) return false;
                    client.EndConnect(attempt);
                    return true;
                }
                catch (SocketException)
                {
                    return false;
                }
            }
        }

        internal static PageTarget FindAppPage(int timeoutMs, string preferredId, bool mainOnly = false)
        {
            try { return CdpTargets.SelectAppPage(CdpTargets.FetchList(CdpPort, timeoutMs), CdpPort, preferredId, mainOnly); }
            catch (WebException) { return null; }
            catch (IOException) { return null; }
        }

        internal static CodexState GetState()
        {
            if (MainProcessIds().Count == 0) return CodexState.NotRunning;
            return FindAppPage(1000, null) != null ? CodexState.RunningWithCdp : CodexState.RunningWithoutCdp;
        }

        // Codex main processes: packaged ChatGPT.exe whose parent is not another Codex process.
        internal static List<int> MainProcessIds()
        {
            var parents = new Dictionary<int, int>();
            foreach (Process process in Process.GetProcessesByName("ChatGPT"))
            {
                using (process)
                {
                    IntPtr handle = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, process.Id);
                    if (handle == IntPtr.Zero) continue;
                    try
                    {
                        if (IsCodex(handle)) parents[process.Id] = ParentOf(handle);
                    }
                    finally
                    {
                        NativeMethods.CloseHandle(handle);
                    }
                }
            }
            return parents.Where(entry => !parents.ContainsKey(entry.Value)).Select(entry => entry.Key).ToList();
        }

        internal static IntPtr FindMainWindow(int processId)
        {
            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumWindows((window, parameter) =>
            {
                uint owner;
                NativeMethods.GetWindowThreadProcessId(window, out owner);
                if (owner != (uint)processId || !IsMainWindow(window)) return true;
                found = window;
                return false;
            }, IntPtr.Zero);
            return found;
        }

        internal static bool IsForeground(int processId)
        {
            IntPtr window = NativeMethods.GetForegroundWindow();
            uint owner;
            NativeMethods.GetWindowThreadProcessId(window, out owner);
            return window != IntPtr.Zero && owner == (uint)processId && IsMainWindow(window);
        }

        // Codex can be on top, in plain view, without having the keyboard focus (Windows may refuse
        // to hand it over). Sample a few points of its window: if any shows Codex, it is seen.
        // Click-through windows, like our cover, are skipped by WindowFromPoint.
        internal static bool IsInFront(int processId)
        {
            IntPtr main = FindMainWindow(processId);
            NativeMethods.Rect area;
            if (main == IntPtr.Zero || NativeMethods.IsIconic(main)
                || NativeMethods.DwmGetWindowAttribute(main, NativeMethods.DwmaExtendedFrameBounds, out area,
                    Marshal.SizeOf(typeof(NativeMethods.Rect))) != 0)
                return false;
            int width = area.Right - area.Left, height = area.Bottom - area.Top;
            foreach (double[] at in new[] { new[] { .5, .5 }, new[] { .25, .25 }, new[] { .75, .25 }, new[] { .25, .75 }, new[] { .75, .75 } })
            {
                var point = new NativeMethods.Point { X = area.Left + (int)(width * at[0]), Y = area.Top + (int)(height * at[1]) };
                if (NativeMethods.GetAncestor(NativeMethods.WindowFromPoint(point), NativeMethods.GaRoot) == main) return true;
            }
            return false;
        }

        private static bool IsMainWindow(IntPtr window)
        {
            if (!NativeMethods.IsWindowVisible(window) || NativeMethods.GetWindow(window, NativeMethods.GwOwner) != IntPtr.Zero)
                return false;
            int extended = NativeMethods.GetWindowLong(window, NativeMethods.GwlExStyle);
            if ((extended & (NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate)) != 0
                || (NativeMethods.GetWindowLong(window, NativeMethods.GwlStyle) & NativeMethods.WsThickFrame) == 0)
                return false;
            var name = new StringBuilder(64);
            if (NativeMethods.GetClassName(window, name, name.Capacity) == 0 || name.ToString() != "Chrome_WidgetWin_1")
                return false;
            int cloaked;
            return NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DwmaCloaked, out cloaked, sizeof(int)) == 0 && cloaked == 0;
        }

        private static bool IsCodex(IntPtr process)
        {
            int length = 128;
            var family = new StringBuilder(length);
            return NativeMethods.GetPackageFamilyName(process, ref length, family) == 0
                && string.Equals(family.ToString(), PackageFamily, StringComparison.OrdinalIgnoreCase);
        }

        private static int ParentOf(IntPtr process)
        {
            var information = new NativeMethods.ProcessBasicInformation();
            int returned;
            return NativeMethods.NtQueryInformationProcess(process, 0, ref information, Marshal.SizeOf(information), out returned) == 0
                ? information.InheritedFromUniqueProcessId.ToInt32()
                : 0;
        }

        [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IApplicationActivationManager
        {
            [PreserveSig]
            int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appUserModelId,
                [MarshalAs(UnmanagedType.LPWStr)] string arguments, int options, out uint processId);
        }

        [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
        private class ApplicationActivationManager
        {
        }
    }
}
