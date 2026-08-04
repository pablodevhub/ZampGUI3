using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZampGUI3_Run
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string dir = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            string realAppPath = System.IO.Path.Combine(dir, "Apps", "ZampGUI3", "ZampGUI3.exe");

            try
            {
                var p = new System.Diagnostics.Process();
                p.StartInfo.FileName = realAppPath;
                p.StartInfo.UseShellExecute = false;
                p.StartInfo.CreateNoWindow = false;
                p.Start();
            }
            catch (Exception ex)
            {
                try
                {
                    string logPath = System.IO.Path.Combine(dir, "ZampGUI3_Run_error.log");
                    System.IO.File.AppendAllText(logPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Failed to start '{realAppPath}': {ex}\n");
                }
                catch
                {
                    // Nothing more we can do if even logging fails.
                }
            }
        }
    }
}
