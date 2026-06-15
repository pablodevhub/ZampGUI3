using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;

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

        public static string ApacheExe
        {
            get
            {
                string pathBase = GetPathBase();
                string currentVers = GetCurrentVers();
                string apacheFolderName = _configManager?.GetValue("FolderName", "apacheFolderName", "Apache24") ?? "Apache24";

                return Path.Combine(pathBase, "Apps", currentVers, apacheFolderName, "bin", "httpd.exe");
            }
        }

        public static string ApacheFolder
        {
            get
            {
                string pathBase = GetPathBase();
                string currentVers = GetCurrentVers();
                string apacheFolderName = _configManager?.GetValue("FolderName", "apacheFolderName", "Apache24") ?? "Apache24";

                return Path.Combine(pathBase, "Apps", currentVers, apacheFolderName);
            }
        }

        public static string ApacheHtdocs
        {
            get
            {
                string pathBase = GetPathBase();
                string currentVers = GetCurrentVers();
                string apacheFolderName = _configManager?.GetValue("FolderName", "apacheFolderName", "Apache24") ?? "Apache24";

                return Path.Combine(pathBase, "Apps", currentVers, apacheFolderName, "htdocs");
            }
        }

        public static string MariaDbExe
        {
            get
            {
                string pathBase = GetPathBase();
                string mariadbFolderName = _configManager?.GetValue("FolderName", "mariadbFolderName", "mariadb") ?? "mariadb";

                return Path.Combine(pathBase, "Apps", mariadbFolderName, "bin", "mariadbd.exe");
            }
        }

        public static string MariaDbFolder
        {
            get
            {
                string pathBase = GetPathBase();
                string mariadbFolderName = _configManager?.GetValue("FolderName", "mariadbFolderName", "mariadb") ?? "mariadb";

                return Path.Combine(pathBase, "Apps", mariadbFolderName);
            }
        }

        public static string PhpFolder
        {
            get
            {
                string pathBase = GetPathBase();
                string currentVers = GetCurrentVers();
                string phpFolderName = _configManager?.GetValue("FolderName", "phpFolderName", "php") ?? "php";

                return Path.Combine(pathBase, "Apps", currentVers, phpFolderName);
            }
        }

        public static string ApacheHttpdConf
        {
            get
            {
                string pathBase = GetPathBase();
                string currentVers = GetCurrentVers();
                string apacheFolderName = _configManager?.GetValue("FolderName", "apacheFolderName", "Apache24") ?? "Apache24";

                return Path.Combine(pathBase, "Apps", currentVers, apacheFolderName, "conf", "httpd.conf");
            }
        }

        public static string ApacheHttpdVhost
        {
            get
            {
                string pathBase = GetPathBase();
                string currentVers = GetCurrentVers();
                string apacheFolderName = _configManager?.GetValue("FolderName", "apacheFolderName", "Apache24") ?? "Apache24";

                return Path.Combine(pathBase, "Apps", currentVers, apacheFolderName, "conf", "extra", "httpd-vhosts.conf");
            }
        }

        public static string PhpIni
        {
            get
            {
                string pathBase = GetPathBase();
                string currentVers = GetCurrentVers();
                string phpFolderName = _configManager?.GetValue("FolderName", "phpFolderName", "php") ?? "php";

                return Path.Combine(pathBase, "Apps", currentVers, phpFolderName, "php.ini");
            }
        }

        public static string MariaDbIni
        {
            get
            {
                string pathBase = GetPathBase();
                string mariadbFolderName = _configManager?.GetValue("FolderName", "mariadbFolderName", "mariadb") ?? "mariadb";

                return Path.Combine(pathBase, "Apps", mariadbFolderName, "data", "my.ini");
            }
        }

        public static string ComposerBat
        {
            get
            {
                string pathBase = GetPathBase();
                return Path.Combine(pathBase, "Apps", "composer", "composer.bat");
            }
        }

        public static string DartSASSBat
        {
            get
            {
                string pathBase = GetPathBase();
                return Path.Combine(pathBase, "Apps", "dart-sass", "sass.bat");
            }
        }

        public static string NodeExe
        {
            get
            {
                string pathBase = GetPathBase();
                return Path.Combine(pathBase, "Apps", "node", "node.exe");
            }
        }

        public static string GITExe
        {
            get
            {
                string pathBase = GetPathBase();
                return Path.Combine(pathBase, "Apps", "PortableGit", "bin", "git.exe");
            }
        }

        public static string WPCLIBat
        {
            get
            {
                string pathBase = GetPathBase();
                return Path.Combine(pathBase, "Apps", "wp-cli", "wp.bat");
            }
        }

        public static string WindowsHostsFile
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");
            }
        }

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
                //string dartsassBatDir = Path.GetDirectoryName(DartSASSBat);
                //string nodeBinDir = Path.GetDirectoryName(NodeExe);
                //string gitBinDir = Path.GetDirectoryName(GITExe);
                string wpcliBatDir = Path.GetDirectoryName(WPCLIBat);


                // Get current PATH environment variable
                //string currentPath = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Process);

                // Build new PATH with additional directories
                //string newPath = $"{apacheBinDir};{mariadbBinDir};{phpDir};{currentPath}";

                // Create a batch file to display the message and keep console open
                //string tempBatchFile = Path.Combine(Path.GetTempPath(), "zampgui_console.bat");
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
                //batchContent.AppendLine($"echo [DART-SASS Folder] {dartsassBatDir}");
                //batchContent.AppendLine($"echo [Node Folder] {nodeBinDir}");
                //batchContent.AppendLine($"echo [Git Folder] {gitBinDir}");
                batchContent.AppendLine($"echo [WP-CLI Folder] {wpcliBatDir}");
                batchContent.AppendLine("echo.");
                //batchContent.AppendLine("echo Environment Variables:");
                //batchContent.AppendLine($"echo ZAMPGUI_PATH = {GetPathBase()}");
                //batchContent.AppendLine($"echo PHPIniDir = {phpDir}");
                //batchContent.AppendLine($"echo CURRENT_VERS = {GetCurrentVers()}");
                //batchContent.AppendLine("echo.");
                batchContent.AppendLine("echo ========================================");
                batchContent.AppendLine("echo.");
                batchContent.AppendLine($"set \"PATH={wpcliBatDir};%PATH%\"");
                //batchContent.AppendLine($"set \"PATH={gitBinDir};%PATH%\"");
                //batchContent.AppendLine($"set \"PATH={nodeBinDir};%PATH%\"");
                //batchContent.AppendLine($"set \"PATH={dartsassBatDir};%PATH%\"");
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
            string currentPath = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Process);
            string newPath = $"{apacheBinDir};{mariadbBinDir};{currentPath}";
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

            string dataDir = Path.Combine(MariaDbFolder, "data");
            //ProcessStartInfo startInfo = CreateProcessStartInfo(MariaDbExe, $"--datadir=\"{dataDir}\"", MariaDbFolder);
            ProcessStartInfo startInfo = CreateProcessStartInfo(MariaDbExe, "", MariaDbFolder);
            Process process = Process.Start(startInfo);
            return process;
        }

        public static void StopApache()
        {
            // Find and kill all httpd processes
            Process[] processes = Process.GetProcessesByName("httpd");

            if (processes.Length == 0)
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
            }
        }

        public static void StopMariaDB()
        {
            // Find and kill all mariadbd processes
            Process[] processes = Process.GetProcessesByName("mariadbd");

            if (processes.Length == 0)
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
            }
        }

        public static class WordpressToolsConfig
        {
            // Configuration for Wordpress tools
            // Set UseExe to true for .exe files, false for .bat files

            public static readonly (string FileName, bool UseExe) NewWebsite = ("ZampGUI3_Console.exe", true);
            public static readonly (string FileName, bool UseExe) SaveWebsite = ("ZampGUI3_Console.exe", true);
            public static readonly (string FileName, bool UseExe) RestoreWebsite = ("ZampGUI3_Console.exe", true);
            public static readonly (string FileName, bool UseExe) DeleteWebsite = ("ZampGUI3_Console.exe", true);
        }

        public static void ExecuteWordpressTool(string fileName, bool isExe, string toolName)
        {
            try
            {
                // Build full path to the tool
                string toolsPath = Path.Combine(GetPathBase(), "Apps", "ZampGUI3_Console");
                string fullPath = Path.Combine(toolsPath, fileName);
                string percorsoFileZip = null;

                if (Debugger.IsAttached)
                {
                    fullPath = @"E:\SVL\NET\ZampGUI3\ZampGUI3_Console\bin\Debug\net10.0\ZampGUI3_Console.exe";
                    toolsPath = Path.GetDirectoryName(fullPath);
                }
                else
                {
                    if (!File.Exists(fullPath))
                    {
                        throw new FileNotFoundException($"ZampGUI3_Console tool not found: {fullPath}");
                    }
                }
                

                if(!ProcessHelper.IsProcessRunning("httpd"))
                {
                    throw new Exception("Apache server is not running. Please start Apache before using Wordpress tools.");
                }

                if (!ProcessHelper.IsProcessRunning("mariadbd"))
                {
                    throw new Exception("MariaDB server is not running. Please start MariaDB before using Wordpress tools.");
                }

                if(toolName == "wprestoreinstance")
                {
                    // Crea la finestra di selezione file
                    OpenFileDialog openFileDialog = new OpenFileDialog
                    {
                        Title = "Select file ZIP",
                        Filter = "File ZIP (*.zip)|*.zip",
                        Multiselect = false // Permette la selezione di un solo file
                    };

                    // Mostra la finestra modale
                    bool? result = openFileDialog.ShowDialog();

                    // Se l’utente ha confermato la scelta
                    if (result == true)
                    {
                        percorsoFileZip = openFileDialog.FileName;
                        
                    }
                    else
                    {
                        //MessageBox.Show($"Hai selezionato:\n{percorsoFile}", "File selezionato", MessageBoxButton.OK, MessageBoxImage.Information);
                        MessageBox.Show($"No file selected", "Select file ZIP", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                }


                ProcessStartInfo startInfo;

                if (isExe)
                {
                    // Execute .exe directly
                    startInfo = new ProcessStartInfo
                    {
                        FileName = fullPath,
                        Arguments = toolName + (toolName == "wprestoreinstance" ? " \"" + percorsoFileZip + "\"": ""),
                        UseShellExecute = false,
                        CreateNoWindow = false,
                        WorkingDirectory = toolsPath
                    };
                }
                else
                {
                    // Execute .bat file through cmd
                    startInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/k \"{fullPath}\"",
                        UseShellExecute = false,
                        CreateNoWindow = false,
                        WorkingDirectory = toolsPath
                    };
                }

                // Add environment variables
                //string apacheBinDir = Path.GetDirectoryName(ApacheExe);
                //string mariadbBinDir = Path.GetDirectoryName(MariaDbExe);
                //string phpDir = PhpFolder;

                // Get current PATH
                //string currentPath = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Process);
                //string newPath = $"{apacheBinDir};{mariadbBinDir};{phpDir};{currentPath}";

                // Set environment variables
                //startInfo.EnvironmentVariables["PATH"] = newPath;
                startInfo.EnvironmentVariables["ZAMPGUIPATH"] = GetPathBase();
                startInfo.EnvironmentVariables["ZAMPGUIFOLDERNAME"] = "ZampGUI3";
                //startInfo.EnvironmentVariables["PHPIniDir"] = phpDir;
                startInfo.EnvironmentVariables["CURRENT_VERS"] = GetCurrentVers();
                //startInfo.EnvironmentVariables["APACHE_PATH"] = ApacheFolder;
                //startInfo.EnvironmentVariables["MARIADB_PATH"] = MariaDbFolder;
                startInfo.EnvironmentVariables["MARIADBBIN"] = Path.GetDirectoryName(MariaDbExe);
                //startInfo.EnvironmentVariables["PHP_PATH"] = phpDir;
                //startInfo.EnvironmentVariables["HTDOCS_PATH"] = ApacheHtdocs;

                string httpPort = _configManager?.GetValue("Porte", "httpPort", "80") ?? "80";
                //string mariadbPort = _configManager?.GetValue("Porte", "mariadbPort", "3306") ?? "3306";
                //string mariadbUser = _configManager?.GetValue("MariaDB", "user", "root") ?? "root";
                //string mariadbPassword = _configManager?.GetValue("MariaDB", "password", "") ?? "";

                startInfo.EnvironmentVariables["HTTPPORT"] = httpPort;
                //startInfo.EnvironmentVariables["MARIADB_PORT"] = mariadbPort;
                //startInfo.EnvironmentVariables["MARIADB_USER"] = mariadbUser;
                //startInfo.EnvironmentVariables["MARIADB_PASSWORD"] = mariadbPassword;

                // Start the process
                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to execute Wordpress tool: {ex.Message}", ex);
            }
        }
    }
}