using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ZampGUI3
{
    public static class PathManager
    {
        private static ConfigManager _configManager;

        public static void Initialize(ConfigManager configManager)
        {
            _configManager = configManager;
        }

        public static string GetPathBase()
        {
            return _configManager?.GetValue("ImpostazioniGenerali", "pathBase", "") ?? "";
        }

        private static string GetCurrentVers()
        {
            return _configManager?.GetValue("FolderName", "currentvers", "") ?? "";
        }

        private static string GetApacheFolderName()
        {
            return _configManager?.GetValue("FolderName", "apacheFolderName", "Apache24") ?? "Apache24";
        }

        private static string GetMariaDbFolderName()
        {
            return _configManager?.GetValue("FolderName", "mariadbFolderName", "mariadb") ?? "mariadb";
        }

        private static string GetPhpFolderName()
        {
            return _configManager?.GetValue("FolderName", "phpFolderName", "php") ?? "php";
        }

        // "<pathBase>/Apps" - everything else hangs off this.
        private static string AppsFolder => Path.Combine(GetPathBase(), "Apps");

        // "<pathBase>/Apps/<currentVers>" - root of the currently selected Apache+PHP version.
        private static string CurrentVersFolder => Path.Combine(AppsFolder, GetCurrentVers());

        public static string ApacheFolder => Path.Combine(CurrentVersFolder, GetApacheFolderName());
        public static string ApacheExe => Path.Combine(ApacheFolder, "bin", "httpd.exe");
        public static string ApacheHtdocs => Path.Combine(ApacheFolder, "htdocs");
        public static string ApacheHttpdConf => Path.Combine(ApacheFolder, "conf", "httpd.conf");
        public static string ApacheHttpdVhost => Path.Combine(ApacheFolder, "conf", "extra", "httpd-vhosts.conf");

        public static string MariaDbFolder => Path.Combine(AppsFolder, GetMariaDbFolderName());
        public static string MariaDbExe => Path.Combine(MariaDbFolder, "bin", "mariadbd.exe");
        public static string MariaDbClientExe => Path.Combine(MariaDbFolder, "bin", "mariadb.exe");
        public static string MariaDbDumpExe => Path.Combine(MariaDbFolder, "bin", "mariadb-dump.exe");
        public static string MariaDbIni => Path.Combine(MariaDbFolder, "data", "my.ini");

        public static string PhpFolder => Path.Combine(CurrentVersFolder, GetPhpFolderName());
        public static string PhpIni => Path.Combine(PhpFolder, "php.ini");

        public static string ComposerBat => Path.Combine(AppsFolder, "composer", "composer.bat");
        public static string DartSASSBat => Path.Combine(AppsFolder, "dart-sass", "sass.bat");
        public static string NodeExe => Path.Combine(AppsFolder, "node", "node.exe");
        public static string GITExe => Path.Combine(AppsFolder, "PortableGit", "bin", "git.exe");
        public static string WPCLIBat => Path.Combine(AppsFolder, "wp-cli", "wp.bat");

        public static string WindowsHostsFile =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");

        public static void OpenFileWithEditor(string filePath, string editorPath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path is empty or not configured.");
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"File does not exist: {filePath}");
            }

            if (string.IsNullOrWhiteSpace(editorPath))
            {
                throw new ArgumentException("Editor is not configured. Please set the editor path in Options.");
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = editorPath,
                Arguments = $"\"{filePath}\"",
                UseShellExecute = true
            });
        }

        public static void OpenFileAsAdmin(string filePath, string editorPath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path is empty.");
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"File does not exist: {filePath}");
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = editorPath,
                Arguments = $"\"{filePath}\"",
                UseShellExecute = true,
                Verb = "runas" // Run as administrator
            });
        }

        public static void OpenFolderInExplorer(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                throw new ArgumentException("Folder path is empty or not configured.");
            }

            if (!Directory.Exists(folderPath))
            {
                throw new DirectoryNotFoundException($"Folder does not exist: {folderPath}");
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = folderPath,
                UseShellExecute = true
            });
        }

        public static void OpenConsoleWithCustomPath()
        {
            try
            {
                // Get the directories to add to PATH
                string apacheBinDir = Path.GetDirectoryName(ApacheExe);
                string mariadbBinDir = Path.GetDirectoryName(MariaDbExe);
                string phpDir = PhpFolder;
                string composerBatDir = Path.GetDirectoryName(ComposerBat);
                string wpcliBatDir = Path.GetDirectoryName(WPCLIBat);

                // Create a batch file to display the message and keep console open
                string tempBatchFile = Path.Combine(AppContext.BaseDirectory, "zampgui_console.bat");

                StringBuilder batchContent = new StringBuilder();
                batchContent.AppendLine("@echo off");
                batchContent.AppendLine("echo ========================================");
                batchContent.AppendLine("echo ZampGUI3 Console");
                batchContent.AppendLine("echo ========================================");
                batchContent.AppendLine("echo.");
                batchContent.AppendLine($"echo executing {tempBatchFile}");
                batchContent.AppendLine("echo.");
                batchContent.AppendLine("echo The following paths have been added to PATH:");
                batchContent.AppendLine("echo.");
                batchContent.AppendLine($"echo [Apache Bin] {apacheBinDir}");
                batchContent.AppendLine($"echo [MariaDB Bin] {mariadbBinDir}");
                batchContent.AppendLine($"echo [PHP Folder] {phpDir}");
                batchContent.AppendLine($"echo [Composer Folder] {composerBatDir}");
                batchContent.AppendLine($"echo [WP-CLI Folder] {wpcliBatDir}");
                batchContent.AppendLine("echo.");
                batchContent.AppendLine("echo ========================================");
                batchContent.AppendLine("echo.");
                batchContent.AppendLine($"set \"PATH={wpcliBatDir};%PATH%\"");
                batchContent.AppendLine($"set \"PATH={composerBatDir};%PATH%\"");
                batchContent.AppendLine($"set \"PATH={phpDir};%PATH%\"");
                batchContent.AppendLine($"set \"PATH={mariadbBinDir};%PATH%\"");
                batchContent.AppendLine($"set \"PATH={apacheBinDir};%PATH%\"");
                batchContent.AppendLine($"set \"ZAMPGUI_PATH={GetPathBase()}\"");
                batchContent.AppendLine($"set \"PHPIniDir={phpDir}\"");
                batchContent.AppendLine($"set \"CURRENT_VERS={GetCurrentVers()}\"");

                string httpPort = _configManager?.GetValue("Porte", "httpPort", "80") ?? "80";
                batchContent.AppendLine($"set \"HTTP_PORT={httpPort}\"");

                batchContent.AppendLine("cmd /k");

                if(File.Exists(tempBatchFile))
                {
                    File.Delete(tempBatchFile);
                }
                File.WriteAllText(tempBatchFile, batchContent.ToString());

                // Create process start info for cmd.exe
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{tempBatchFile}\"",
                    UseShellExecute = true,
                    CreateNoWindow = false
                };

                // Start the console
                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to open console: {ex.Message}", ex);
            }
        }

        // The PATH inherited from the OS, captured once. SetEnvironmentVariablesForProcesses()
        // is called again whenever Options changes the Apache/PHP version or a port, so it must
        // rebuild PATH from this pristine value each time instead of prepending onto its own
        // previous result - otherwise the bin directories would pile up on every save.
        private static string _basePath;

        public static void SetEnvironmentVariablesForProcesses()
        {
            // Set custom environment variables
            Environment.SetEnvironmentVariable("ZAMPGUI_PATH", GetPathBase(), EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("PHPIniDir", PhpFolder, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("CURRENT_VERS", GetCurrentVers(), EnvironmentVariableTarget.Process);

            string httpPort = _configManager?.GetValue("Porte", "httpPort", "80") ?? "80";
            Environment.SetEnvironmentVariable("HTTP_PORT", httpPort, EnvironmentVariableTarget.Process);

            // Add Apache bin directory to the beginning of PATH
            string apacheBinDir = Path.GetDirectoryName(ApacheExe);
            string mariadbBinDir = Path.GetDirectoryName(MariaDbExe);
            _basePath ??= Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Process);
            string newPath = $"{apacheBinDir};{mariadbBinDir};{_basePath}";
            Environment.SetEnvironmentVariable("PATH", newPath, EnvironmentVariableTarget.Process);
        }

        public static ProcessStartInfo CreateProcessStartInfo(string fileName, string arguments, string workingDirectory)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = workingDirectory
            };

            // Copy all current environment variables including our custom ones
            foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables(EnvironmentVariableTarget.Process))
            {
                string key = entry.Key.ToString();
                string value = entry.Value.ToString();

                if (startInfo.EnvironmentVariables.ContainsKey(key))
                {
                    startInfo.EnvironmentVariables[key] = value;
                }
                else
                {
                    startInfo.EnvironmentVariables.Add(key, value);
                }
            }

            return startInfo;
        }

        /// <summary>
        /// Runs "httpd -t" to validate httpd.conf/vhosts before actually starting Apache.
        /// Returns null if the config is valid, otherwise the error output from httpd.
        /// </summary>
        public static async Task<string> TestApacheConfigAsync()
        {
            if (!File.Exists(ApacheExe))
            {
                return $"Apache executable not found: {ApacheExe}";
            }

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = ApacheExe,
                Arguments = "-t",
                WorkingDirectory = ApacheFolder,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using Process process = new Process { StartInfo = startInfo };
            process.Start();

            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode == 0)
            {
                return null;
            }

            string details = string.IsNullOrWhiteSpace(error) ? output : error;
            return string.IsNullOrWhiteSpace(details) ? $"httpd -t exited with code {process.ExitCode}" : details.Trim();
        }

        /// <summary>
        /// MariaDB has no equivalent to "httpd -t", so we just make sure the executable,
        /// config file and data directory it needs are actually there before starting it.
        /// Returns null if everything looks fine, otherwise a description of what's missing.
        /// </summary>
        public static string ValidateMariaDbConfig()
        {
            if (!File.Exists(MariaDbExe))
            {
                return $"MariaDB executable not found: {MariaDbExe}";
            }

            if (!File.Exists(MariaDbIni))
            {
                return $"MariaDB config file not found: {MariaDbIni}";
            }

            string dataDir = Path.Combine(MariaDbFolder, "data");
            if (!Directory.Exists(dataDir))
            {
                return $"MariaDB data directory not found: {dataDir}";
            }

            return null;
        }

        /// <summary>
        /// mariadbd is started without any command line arguments, so my.ini is the only
        /// place the configured port ([Porte] mariadbPort) can come from. Without this the
        /// port in Options would be ignored and MariaDB would always listen on 3306 while
        /// the WordPress tools tried to connect somewhere else.
        ///
        /// Returns a description of what was changed, or null if my.ini was already correct.
        /// </summary>
        public static string SyncMariaDbPort()
        {
            string configuredPort = _configManager?.GetValue("Porte", "mariadbPort", "3306") ?? "3306";

            if (!int.TryParse(configuredPort, out int port) || port < 1 || port > 65535)
            {
                throw new Exception($"Invalid MariaDB port in config.ini: '{configuredPort}'");
            }

            if (!File.Exists(MariaDbIni))
            {
                throw new FileNotFoundException($"MariaDB config file not found: {MariaDbIni}");
            }

            List<string> lines = new List<string>(File.ReadAllLines(MariaDbIni));
            string desired = $"port={port}";

            int mysqldIndex = lines.FindIndex(
                line => line.Trim().Equals("[mysqld]", StringComparison.OrdinalIgnoreCase));

            if (mysqldIndex < 0)
            {
                // No [mysqld] section at all - create one at the top of the file.
                lines.Insert(0, "[mysqld]");
                lines.Insert(1, desired);
                File.WriteAllLines(MariaDbIni, lines);
                return $"my.ini: added a [mysqld] section with '{desired}'";
            }

            // Only look inside [mysqld]; stop as soon as the next section header shows up.
            // "port\s*=" rather than StartsWith("port") so keys like "port_open_timeout"
            // aren't mistaken for the port setting.
            Regex portSetting = new Regex(@"^\s*port\s*=", RegexOptions.IgnoreCase);

            for (int i = mysqldIndex + 1; i < lines.Count; i++)
            {
                string trimmed = lines[i].TrimStart();

                if (trimmed.StartsWith("[")) break;
                if (trimmed.StartsWith("#") || trimmed.StartsWith(";")) continue;

                if (portSetting.IsMatch(lines[i]))
                {
                    if (lines[i].Trim() == desired) return null;

                    string previous = lines[i].Trim();
                    lines[i] = desired;
                    File.WriteAllLines(MariaDbIni, lines);
                    return $"my.ini: '{previous}' -> '{desired}'";
                }
            }

            lines.Insert(mysqldIndex + 1, desired);
            File.WriteAllLines(MariaDbIni, lines);
            return $"my.ini: added '{desired}' to the [mysqld] section";
        }

        public static Process StartApache()
        {
            if (!File.Exists(ApacheExe))
            {
                throw new FileNotFoundException($"Apache executable not found: {ApacheExe}");
            }

            ProcessStartInfo startInfo = CreateProcessStartInfo(ApacheExe, "", ApacheFolder);
            Process process = Process.Start(startInfo);
            return process;
        }

        public static Process StartMariaDB()
        {
            if (!File.Exists(MariaDbExe))
            {
                throw new FileNotFoundException($"MariaDB executable not found: {MariaDbExe}");
            }

            ProcessStartInfo startInfo = CreateProcessStartInfo(MariaDbExe, "", MariaDbFolder);
            Process process = Process.Start(startInfo);
            return process;
        }

        public static void StopApache()
        {
            // Only touch httpd processes running from our own Apache exe, never someone
            // else's Apache installation that happens to share the process name.
            List<Process> processes = ProcessHelper.GetOwnProcesses("httpd", ApacheExe);

            if (processes.Count == 0)
            {
                throw new Exception("No Apache process found to stop");
            }

            foreach (Process process in processes)
            {
                try
                {
                    process.Kill();
                    process.WaitForExit(5000); // Wait up to 5 seconds
                }
                catch (Exception)
                {
                    // Process might have already exited
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        public static void StopMariaDB()
        {
            // Only touch mariadbd processes running from our own MariaDB exe.
            List<Process> processes = ProcessHelper.GetOwnProcesses("mariadbd", MariaDbExe);

            if (processes.Count == 0)
            {
                throw new Exception("No MariaDB process found to stop");
            }

            foreach (Process process in processes)
            {
                try
                {
                    process.Kill();
                    process.WaitForExit(5000); // Wait up to 5 seconds
                }
                catch (Exception)
                {
                    // Process might have already exited
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

    }
}