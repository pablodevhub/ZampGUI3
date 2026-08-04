using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace ZampGUI3
{
    public static class ProcessHelper
    {
        /// <summary>
        /// True if any process with this name is running, regardless of which executable
        /// it was started from. Use only for lightweight preconditions where it doesn't
        /// matter whose instance it is (e.g. "is some Apache up?" before running a WP tool).
        /// For anything that stops/kills a process, use GetOwnProcesses instead.
        /// </summary>
        public static bool IsProcessRunning(string processName)
        {
            Process[] processes = Process.GetProcessesByName(processName);
            try
            {
                return processes.Length > 0;
            }
            finally
            {
                foreach (Process p in processes) p.Dispose();
            }
        }

        /// <summary>
        /// True if a process named <paramref name="processName"/> is running from exactly
        /// <paramref name="expectedExePath"/>. Used to tell "our" Apache/MariaDB apart from
        /// an unrelated process that happens to have the same name elsewhere on the system.
        /// </summary>
        public static bool IsOwnProcessRunning(string processName, string expectedExePath)
        {
            Process[] processes = Process.GetProcessesByName(processName);
            try
            {
                foreach (Process p in processes)
                {
                    if (MatchesPath(p, expectedExePath)) return true;
                }
                return false;
            }
            finally
            {
                foreach (Process p in processes) p.Dispose();
            }
        }

        /// <summary>
        /// Returns every running process named <paramref name="processName"/> whose executable
        /// path matches <paramref name="expectedExePath"/>. Non-matching processes are disposed
        /// immediately; the caller owns (and must dispose) whatever is returned.
        /// Apache runs as a master process plus worker processes from the same exe, so this can
        /// legitimately return more than one.
        /// </summary>
        public static List<Process> GetOwnProcesses(string processName, string expectedExePath)
        {
            var matches = new List<Process>();

            foreach (Process candidate in Process.GetProcessesByName(processName))
            {
                if (MatchesPath(candidate, expectedExePath))
                {
                    matches.Add(candidate);
                }
                else
                {
                    candidate.Dispose();
                }
            }

            return matches;
        }

        private static bool MatchesPath(Process process, string expectedExePath)
        {
            if (string.IsNullOrEmpty(expectedExePath)) return false;

            try
            {
                return string.Equals(process.MainModule?.FileName, expectedExePath, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                // Access denied reading MainModule (different user/elevation) - can't confirm identity.
                return false;
            }
        }
    }
}
