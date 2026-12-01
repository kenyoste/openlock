using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace OpenLock
{
    internal static class ProcessGuard
    {
        private static Process child;
        private static string FlagPath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "lock.active"); } }

        internal static bool Arm()
        {
            Disarm();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FlagPath));
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                int pid = Process.GetCurrentProcess().Id;
                child = Process.Start(new ProcessStartInfo(exe, "--guard " + pid) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden });
                if (child == null || child.HasExited)
                {
                    Disarm();
                    return false;
                }
                File.WriteAllText(FlagPath, DateTime.UtcNow.Ticks.ToString());
                return true;
            }
            catch
            {
                Disarm();
                return false;
            }
        }

        internal static void Disarm()
        {
            try { if (File.Exists(FlagPath)) File.Delete(FlagPath); } catch { }
            try
            {
                if (child != null && !child.HasExited) { child.Kill(); child.WaitForExit(500); }
            }
            catch { }
            child = null;
        }

        internal static void RunGuard(string[] args)
        {
            if (args.Length < 2) return;
            int pid;
            if (!int.TryParse(args[1], out pid)) return;
            Process parent = null;
            try { parent = Process.GetProcessById(pid); } catch { return; }
            while (true)
            {
                if (parent.HasExited)
                {
                    if (File.Exists(FlagPath)) Native.LockWorkStation();
                    return;
                }
                try { parent.Refresh(); }
                catch { if (File.Exists(FlagPath)) Native.LockWorkStation(); return; }
                Thread.Sleep(400);
            }
        }
    }
}