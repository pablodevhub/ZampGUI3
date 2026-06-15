using System.Diagnostics;
using System.Linq;

namespace ZampGUI3
{
    public static class ProcessHelper
    {
        public static bool IsProcessRunning(string processName)
        {
            return Process.GetProcessesByName(processName).Any();
        }
    }
}