using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.ConstrainedExecution;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace ZampGUI3
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer processCheckTimer;
        private ConfigManager configManager;
        private bool isApacheRunning = false;
        private bool isMariaDBRunning = false;
        private static readonly HttpClient httpClient = new HttpClient();
        private bool isApacheOperationInProgress = false;
        private bool isMariaDBOperationInProgress = false;

        // Handles of the Apache/MariaDB processes WE started. When set, their Exited event
        // gives an instant status update instead of waiting for the next timer tick.
        // Processes started outside the GUI are still picked up by the timer fallback below.
        private Process apacheProcess;
        private Process mariaDBProcess;

        private DispatcherTimer apacheLogTailTimer;
        private long apacheLogLastLength = -1;

        public MainWindow()
        {
            InitializeComponent();

            // Apply dark title bar
            var helper = new WindowInteropHelper(this);
            App.UseImmersiveDarkMode(helper.Handle, true);

            InitializeApplication();
        }

        private void InitializeApplication()
        {
            // Initialize config manager
            configManager = new ConfigManager();
            configManager.LoadConfig();

#if DEBUG
            // In Debug da Visual Studio l'eseguibile gira da ZampGUI3\bin\Debug\..., una cartella
            // diversa da quella di deploy reale. Qui si finge che la cartella corrente del
            // programma sia quella di deploy, cosi PathManager/ConfigManager risolvono Apache,
            // PHP e MariaDB come se l'app girasse da li.
            string debugZampGuiFolder = @"C:\Users\pablo\Desktop\varie\portable\rolling_zampv3\ZampGUI_3.0.7_mio\Apps\ZampGUI3";
            string debugPathBase = Path.GetDirectoryName(Path.GetDirectoryName(debugZampGuiFolder));
            configManager.SetValue("ImpostazioniGenerali", "pathBase", debugPathBase);
#endif

            // Initialize PathManager
            PathManager.Initialize(configManager);

            // Set environment variables for processes
            try
            {
                PathManager.SetEnvironmentVariablesForProcesses();
                AddLog("Environment variables configured successfully");
            }
            catch (Exception ex)
            {
                AddLog($"Warning: Failed to set environment variables: {ex.Message}");
            }

            // Load and display configuration values
            LoadConfigurationValues();

            //load webite from virtualhost
            LoadVirtualHosts();


            // visibility menu item
            string ZAMPGUIPATH = PathManager.GetPathBase();
            string adminerPath = Path.Combine(ZAMPGUIPATH, "Apps", "web", "adminer");
            if (Directory.Exists(adminerPath))
            {
                MenuItemAdminer.Visibility = Visibility.Visible;
            }


            string checkUpdate = configManager.GetValue("ImpostazioniGenerali", "checkLastVersionApp", "true");
            if(checkUpdate.ToLower() == "true")
            {
                CheckForUpdates();
            }


            // Initialize process check timer
            int checkInterval = configManager.GetInt("ImpostazioniGenerali", "secCheckProcess", 10);
            processCheckTimer = new DispatcherTimer();
            processCheckTimer.Interval = TimeSpan.FromSeconds(checkInterval);
            processCheckTimer.Tick += ProcessCheckTimer_Tick;
            processCheckTimer.Start();

            // Live tail of Apache's error.log into the "Apache Error Log" tab
            apacheLogTailTimer = new DispatcherTimer();
            apacheLogTailTimer.Interval = TimeSpan.FromSeconds(2);
            apacheLogTailTimer.Tick += ApacheLogTailTimer_Tick;
            apacheLogTailTimer.Start();

            // Log application start
            AddLog("ZampGUI3 application started");
            AddLog($"Configuration loaded from: {configManager.ConfigFilePath}");

            // Initial process check
            CheckProcessStatus();
        }

        private void LoadConfigurationValues()
        {
            LabelPathBase.Content = configManager.GetValue("ImpostazioniGenerali", "pathBase", "Not configured");
            
            string currentvers = configManager.GetValue("FolderName", "currentvers", "N/A");
            LabelPhpVersion.Content = configManager.GetValue("SoftwareVersion", $"php{currentvers}", "N/A");
            
            LabelApacheVersion.Content = configManager.GetValue("SoftwareVersion", "apache_vers", "N/A");
            LabelMariaDBVersion.Content = configManager.GetValue("SoftwareVersion", "mariadb_vers", "N/A");
            LabelUUID.Content = configManager.GetValue("ImpostazioniGenerali", "uuid", "N/A");
            LabelVers.Content = configManager.GetValue("ImpostazioniGenerali", "currentVersion", "N/A");

            //LabelDartSass.Content = configManager.GetValue("SoftwareVersion", "sass_vers", "N/A");
            LabelWPCLI.Content = configManager.GetValue("SoftwareVersion", "wp_cli_vers", "N/A");
            //LabelGit.Content = configManager.GetValue("SoftwareVersion", "git_vers", "N/A");
            LabelComposer.Content = configManager.GetValue("SoftwareVersion", "composer_vers", "N/A");
            //LabelNode.Content = configManager.GetValue("SoftwareVersion", "node_vers", "N/A");

            StatusBarText.Text = $"ZampGUI3 v{configManager.GetValue("ImpostazioniGenerali", "currentVersion", "2.0.1")}";
        }

        // Menu Click Handler
        private async void MenuItemClick(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem)
            {
                string tag = menuItem.Tag?.ToString();
                AddLog($"Menu item clicked: {tag}");

                string porta = configManager.GetValue("Porte", "httpPort", "80");

                switch (tag)
                {
                    case "StartStopApache":
                        BtnToggleApache_Click(sender, e);
                        break;
                    case "StartStopMariaDB":
                        BtnToggleMariaDB_Click(sender, e);
                        break;
                    case "CheckUpdate":
                        CheckForUpdates();
                        break;
                    case "About":
                        OpenHomepage();
                        break;
                    case "Exit":
                        Application.Current.Shutdown();
                        break;
                    case "EditHttpdConf":
                        OpenFileInEditor(PathManager.ApacheHttpdConf, "httpd.conf");
                        break;
                    case "EditHttpdVhost":
                        OpenFileInEditor(PathManager.ApacheHttpdVhost, "httpd-vhosts.conf");
                        break;
                    case "EditPhpIni":
                        OpenFileInEditor(PathManager.PhpIni, "php.ini");
                        break;
                    case "EditMariadbIni":
                        OpenFileInEditor(PathManager.MariaDbIni, "my.ini");
                        break;
                    case "EditHostsWindows":
                        OpenWindowsHostsFile();
                        break;
                    case "LinkInfoPhp":
                        OpenUrlInBrowser("http://localhost" + (porta == "80" ? "": ":" + porta) + "/info.php", "info.php");
                        break;
                    case "LinkPhpMyAdmin":
                        OpenUrlInBrowser("http://localhost" + (porta == "80" ? "": ":" + porta) + "/pma/", "pma");
                        break;
                    case "LinkAdminer":
                        OpenUrlInBrowser("http://localhost" + (porta == "80" ? "" : ":" + porta) + "/adminer/", "adminer");
                        break;
                    case "ReloadWebSite":
                        LoadVirtualHosts();
                        AddLog("Virtual Hosts reloaded successfully!");
                        //MessageBox.Show("Virtual Hosts reloaded successfully!", "Reload",MessageBoxButton.OK, MessageBoxImage.Information);
                        break;
                    case "OpenConsole":
                        AddLog("Opening console...");
                        OpenConsole();
                        // TODO: Implement console opening
                        break;
                    case "FolderApacheRoot":
                        OpenFolder(PathManager.ApacheFolder, "Apache Root");
                        break;
                    case "FolderApacheHtdocs":
                        OpenFolder(PathManager.ApacheHtdocs, "Apache Htdocs");
                        break;
                    case "FolderPhpRoot":
                        OpenFolder(PathManager.PhpFolder, "PHP Root");
                        break;
                    case "FolderMariaDBRoot":
                        OpenFolder(PathManager.MariaDbFolder, "MariaDB Root");
                        break;
                    case "Options":
                        AddLog("Opening options window...");
                        OptionsWindow optionsWindow = new OptionsWindow(configManager, isApacheRunning, isMariaDBRunning);
                        optionsWindow.Owner = this;
                        if (optionsWindow.ShowDialog() == true)
                        {
                            LoadConfigurationValues();
                            AddLog("Settings saved successfully");
                            await ApplyOptionsChangesAsync(optionsWindow);
                        }
                        break;
                    case "WpManager":
                        OpenWordPressManager();
                        break;
                }
            }
        }

        private void OpenHomepage()
        {
            string homepage = configManager.GetValue("ImpostazioniGenerali", "urlHomepage", "");

            if (string.IsNullOrWhiteSpace(homepage))
            {
                AddLog("Error: Homepage URL not configured");
                MessageBox.Show("Homepage URL is not configured in the settings.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = homepage,
                    UseShellExecute = true
                });
                AddLog($"Opening homepage: {homepage}");
            }
            catch (Exception ex)
            {
                AddLog($"Error opening homepage: {ex.Message}");
                MessageBox.Show($"Failed to open homepage: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Opens the unified WordPress Manager window (create/save/restore/delete are all one screen there).</summary>
        private void OpenWordPressManager()
        {
            // Every action in the WordPress Manager needs a live web server and database
            // (installing downloads into htdocs and creates a database, backup/restore/delete
            // dump or drop that database, browse hits the site over HTTP) - opening it with
            // either stopped would just lead to confusing failures partway through.
            if (!isApacheRunning || !isMariaDBRunning)
            {
                MessageBox.Show(
                    "Apache and MariaDB must both be running to manage WordPress sites.\nStart them first, then try again.",
                    "Servers Not Running", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // PathManager.ApacheHtdocs is the static property that returns
            // the htdocs path of the currently active Apache instance.
            string htdocs = PathManager.ApacheHtdocs;

            var wpWindow = new WordPressManagerWindow(htdocs, this.configManager)
            {
                Owner = this
            };

            wpWindow.ShowDialog();
        }

        private async void CheckForUpdates_MetodoPOST()
        {
            string updateUrl = configManager.GetValue("ImpostazioniGenerali", "urlUpdate", "");
            string ver_web = null, url_latest_vers = null, reqinfo, ver;

            if (string.IsNullOrWhiteSpace(updateUrl))
            {
                AddLog("Error: Update URL not configured");
                MessageBox.Show("Update URL is not configured in the settings.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            AddLog("Checking for updates...");
            StatusBarText.Text = "Checking for updates...";

            try
            {
                reqinfo = configManager.GetValue("ImpostazioniGenerali", "uuid", "");
                ver = configManager.GetValue("ImpostazioniGenerali", "currentVersion", "");

                // Prepare POST data
                var values = new Dictionary<string, string>{["reqinfo"] = reqinfo,["ver"] = ver};
                using var content = new FormUrlEncodedContent(values);
                HttpResponseMessage response = await httpClient.PostAsync(updateUrl, content);
                response.EnsureSuccessStatusCode();
                string responseBody = await response.Content.ReadAsStringAsync();


                // Parse JSON response
                using (JsonDocument document = JsonDocument.Parse(responseBody))
                {
                    JsonElement root = document.RootElement;

                    // Example: Read properties from JSON
                    //if (root.TryGetProperty("success", out JsonElement successElement))
                    //{
                    //    bool success = successElement.GetBoolean();
                    //    AddLog($"Update check result: {(success ? "Success" : "Failed")}");
                    //}

                    //if (root.TryGetProperty("message", out JsonElement messageElement))
                    //{
                    //    string message = messageElement.GetString();
                    //    AddLog($"Server message: {message}");
                    //    MessageBox.Show(message, "Update Check", MessageBoxButton.OK, MessageBoxImage.Information);
                    //}

                    if (root.TryGetProperty("url_latest_vers", out JsonElement node1))
                    {
                        url_latest_vers = node1.GetString();    
                    }
                    if (root.TryGetProperty("ver", out JsonElement node2))
                    {
                        ver_web = node2.GetString();
                    }
                }

                string msg = (ver_web == ver && ver_web != null) ? "No update available" : $"New Version {ver_web}";
                AddLog(msg);
                StatusBarText.Text = msg;

                if (ver_web == ver && ver_web != null)
                {
                    MessageDialogWindow.Show(this,msg,400,200);
                }
                else
                {
                    MessageDialogWindow.Show(this, msg, 400, 200, "Click here to download", url_latest_vers);
                }
                    
            }
            catch (HttpRequestException ex)
            {
                AddLog($"Network error during update check: {ex.Message}");
                MessageBox.Show($"Failed to check for updates. Network error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusBarText.Text = "Update check failed";
            }
            catch (JsonException ex)
            {
                AddLog($"Error parsing update response: {ex.Message}");
                MessageBox.Show($"Failed to parse update response: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusBarText.Text = "Update check failed";
            }
            catch (Exception ex)
            {
                AddLog($"Unexpected error during update check: {ex.Message}");
                MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusBarText.Text = "Update check failed";
            }
        }

        private async void CheckForUpdates()
        {
            string updateUrl = configManager.GetValue("ImpostazioniGenerali", "urlUpdate", "");
            string ver_web = null, url_latest_vers = null;

            if (string.IsNullOrWhiteSpace(updateUrl))
            {
                AddLog("❌ Error: Update URL not configured");
                //MessageBox.Show("Update URL is not configured in the settings.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            AddLog("Checking for updates...");
            StatusBarText.Text = "Checking for updates...";

            try
            {
                string ver = configManager.GetValue("ImpostazioniGenerali", "currentVersion", "");

                // GET del file JSON
                HttpResponseMessage response = await httpClient.GetAsync(updateUrl);
                response.EnsureSuccessStatusCode();

                string responseBody = await response.Content.ReadAsStringAsync();

                // Parse JSON response
                using (JsonDocument document = JsonDocument.Parse(responseBody))
                {
                    JsonElement root = document.RootElement;

                    if (root.TryGetProperty("url_latest_vers", out JsonElement node1))
                        url_latest_vers = node1.GetString();

                    if (root.TryGetProperty("ver", out JsonElement node2))
                        ver_web = node2.GetString();
                }

                string msg = (ver_web != null && ver_web == ver)
                    ? "No update available"
                    : $"New Version {ver_web}";

                AddLog(msg);
                StatusBarText.Text = msg;

                if (ver_web != null && ver_web == ver)
                    MessageDialogWindow.Show(this, msg, 400, 200);
                else
                    MessageDialogWindow.Show(this, msg, 400, 200, "Click here to download", url_latest_vers);
            }
            catch (HttpRequestException ex)
            {
                AddLog($"❌ Network error during update check: {ex.Message}");
                //MessageBox.Show($"Failed to check for updates. Network error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusBarText.Text = "Update check failed";
            }
            catch (JsonException ex)
            {
                AddLog($"❌ Error parsing update response: {ex.Message}");
                //MessageBox.Show($"Failed to parse update response: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusBarText.Text = "Update check failed";
            }
            catch (Exception ex)
            {
                AddLog($"❌ Unexpected error during update check: {ex.Message}");
                //MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusBarText.Text = "Update check failed";
            }
        }

        private void OpenFolder(string folderPath, string folderName)
        {
            try
            {
                PathManager.OpenFolderInExplorer(folderPath);
                AddLog($"Opened folder: {folderName} ({folderPath})");
            }
            catch (ArgumentException ex)
            {
                AddLog($"Error: {ex.Message}");
                MessageBox.Show(ex.Message, "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (DirectoryNotFoundException ex)
            {
                AddLog($"Error: {ex.Message}");
                MessageBox.Show(ex.Message, "Folder Not Found", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                AddLog($"Error opening folder {folderName}: {ex.Message}");
                MessageBox.Show($"Failed to open folder: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenFileInEditor(string filePath, string fileName)
        {
            try
            {
                string editor = configManager.GetValue("ImpostazioniGenerali", "editor", "");
                PathManager.OpenFileWithEditor(filePath, editor);
                AddLog($"Opening file: {fileName} ({filePath})");
            }
            catch (ArgumentException ex)
            {
                AddLog($"Error: {ex.Message}");
                MessageBox.Show(ex.Message, "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (FileNotFoundException ex)
            {
                AddLog($"Error: {ex.Message}");
                MessageBox.Show(ex.Message, "File Not Found", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                AddLog($"Error opening file {fileName}: {ex.Message}");
                MessageBox.Show($"Failed to open file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenWindowsHostsFile()
        {
            try
            {
                string hostsFile = PathManager.WindowsHostsFile;
                PathManager.OpenFileAsAdmin(hostsFile, "notepad.exe");
                AddLog($"Opening Windows hosts file with administrator privileges: {hostsFile}");
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // User cancelled UAC prompt
                AddLog("Administrator privileges required - operation cancelled by user");
                MessageBox.Show("Administrator privileges are required to edit the hosts file.", "Permission Required", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (FileNotFoundException ex)
            {
                AddLog($"Error: {ex.Message}");
                MessageBox.Show(ex.Message, "File Not Found", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                AddLog($"Error opening hosts file: {ex.Message}");
                MessageBox.Show($"Failed to open hosts file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenConsole()
        {
            try
            {
                PathManager.OpenConsoleWithCustomPath();
                AddLog("Console opened with custom PATH environment");
                AddLog($"Added to PATH: Apache bin, MariaDB bin, PHP folder");
            }
            catch (Exception ex)
            {

                AddLog($"Error opening console: {ex.Message}");
                MessageBox.Show($"Failed to open console: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            processCheckTimer?.Stop();
            apacheLogTailTimer?.Stop();

            // Release our handles without touching the actual Apache/MariaDB processes -
            // they're meant to keep running after the GUI closes.
            apacheProcess?.Dispose();
            mariaDBProcess?.Dispose();

            AddLog("ZampGUI3 application closed");
            base.OnClosed(e);
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var helper = new WindowInteropHelper(this);
            App.UseImmersiveDarkMode(helper.Handle, true);
        }


        private void ProcessCheckTimer_Tick(object sender, EventArgs e)
        {
            CheckProcessStatus();
        }

        /// <summary>
        /// Reads whatever has been appended to Apache's error log since the last tick and
        /// shows it in the "Apache Error Log" tab. Uses FileShare.ReadWrite so it can read
        /// the file while Apache still has it open for writing.
        ///
        /// The file name comes from httpd.conf's `ErrorLog "logs/error_log"` - note the
        /// underscore, not "error.log".
        /// </summary>
        private void ApacheLogTailTimer_Tick(object sender, EventArgs e)
        {
            string logPath = Path.Combine(PathManager.ApacheFolder, "logs", "error_log");

            try
            {
                if (!File.Exists(logPath))
                {
                    return;
                }

                using var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

                if (apacheLogLastLength < 0)
                {
                    // First read after startup: just show the tail end, not the whole history.
                    apacheLogLastLength = Math.Max(0, stream.Length - 20000);
                }
                else if (stream.Length < apacheLogLastLength)
                {
                    // Log file was rotated/truncated since the last read.
                    apacheLogLastLength = 0;
                }

                stream.Seek(apacheLogLastLength, SeekOrigin.Begin);
                using var reader = new StreamReader(stream);
                string newText = reader.ReadToEnd();
                apacheLogLastLength = stream.Length;

                if (!string.IsNullOrEmpty(newText))
                {
                    ApacheLogTextBox.AppendText(newText);
                    ApacheLogTextBox.ScrollToEnd();
                }
            }
            catch (IOException)
            {
                // Apache may briefly lock the file while writing/rotating - just retry next tick.
            }
        }

        private void CheckProcessStatus()
        {
            // Check Apache status - only OUR httpd.exe counts, not some unrelated Apache
            // install running on the same machine.
            bool wasApacheRunning = isApacheRunning;
            isApacheRunning = ProcessHelper.IsOwnProcessRunning("httpd", PathManager.ApacheExe);
            UpdateStatusIndicator(ApacheStatusIndicator, isApacheRunning);
            UpdateButtonText(BtnToggleApache, isApacheRunning, "Apache");

            if (wasApacheRunning != isApacheRunning)
            {
                AddLog($"Apache status changed: {(isApacheRunning ? "Running" : "Stopped")}");
                if (!isApacheRunning)
                {
                    apacheProcess?.Dispose();
                    apacheProcess = null;
                }
            }

            // Check MariaDB status - only OUR mariadbd.exe counts.
            bool wasMariaDBRunning = isMariaDBRunning;
            isMariaDBRunning = ProcessHelper.IsOwnProcessRunning("mariadbd", PathManager.MariaDbExe);
            UpdateStatusIndicator(MariaDBStatusIndicator, isMariaDBRunning);
            UpdateButtonText(BtnToggleMariaDB, isMariaDBRunning, "MariaDB");

            if (wasMariaDBRunning != isMariaDBRunning)
            {
                AddLog($"MariaDB status changed: {(isMariaDBRunning ? "Running" : "Stopped")}");
                if (!isMariaDBRunning)
                {
                    mariaDBProcess?.Dispose();
                    mariaDBProcess = null;
                }
            }
        }

        /// <summary>
        /// Fired (on a background thread) the instant a process we started ourselves exits.
        /// Marshals back to the UI thread and re-checks status immediately instead of waiting
        /// for the next timer tick.
        ///
        /// Must use BeginInvoke (async), not Invoke: CheckProcessStatus() disposes the very
        /// Process object whose Exited event is calling us. Process.Dispose() waits for that
        /// Exited callback to finish running before it can clean up - if we blocked here with
        /// a synchronous Invoke until CheckProcessStatus() (and its Dispose call) returned,
        /// the callback thread and the UI thread would wait on each other forever.
        /// </summary>
        private void OnTrackedProcessExited(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke((Action)CheckProcessStatus);
        }

        private void UpdateStatusIndicator(System.Windows.Shapes.Ellipse indicator, bool isRunning)
        {
            indicator.Fill = new SolidColorBrush(isRunning ? Color.FromRgb(40, 167, 69) : Color.FromRgb(220, 53, 69));
        }

        private void UpdateButtonText(Button button, bool isRunning, string serviceName)
        {
            button.Content = isRunning ? $"Stop {serviceName}" : $"Start {serviceName}";
        }

        private void AddLog(string message)
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            LogTextBox.AppendText($"[{timestamp}] {message}\n");
            LogTextBox.ScrollToEnd();
        }
        private void AddLog(string[] arrmsg)
        {
            foreach (var line in arrmsg)
            {
                AddLog(line);
            }
        }


        /// <summary>
        /// Applies whatever was changed in the Options form immediately, without requiring the
        /// user to relaunch ZampGUI3 - it's a long-running portable app, so config.ini changes
        /// have to take effect as soon as the modal closes.
        /// </summary>
        private async Task ApplyOptionsChangesAsync(OptionsWindow optionsWindow)
        {
            // Ports, PHP/Apache version and PATH entries are cached as process environment
            // variables at startup - refresh them so the new values reach the next process
            // Apache/MariaDB/the console tool launch.
            try
            {
                PathManager.SetEnvironmentVariablesForProcesses();
            }
            catch (Exception ex)
            {
                AddLog($"Warning: Failed to refresh environment variables: {ex.Message}");
            }

            // A currently running Apache/MariaDB keeps listening on its old port until its
            // process is restarted - restart it here so the change is live right away.
            if (optionsWindow.ApacheSettingsChanged && isApacheRunning)
            {
                AddLog("Apache settings changed - restarting Apache to apply changes...");
                await RestartApacheAsync();
            }

            if (optionsWindow.MariaDbSettingsChanged && isMariaDBRunning)
            {
                AddLog("MariaDB settings changed - restarting MariaDB to apply changes...");
                await RestartMariaDBAsync();
            }
        }

        private async Task RestartApacheAsync()
        {
            if (isApacheOperationInProgress)
            {
                AddLog("Apache operation already in progress, cannot restart now");
                return;
            }

            isApacheOperationInProgress = true;
            BtnToggleApache.IsEnabled = false;

            try
            {
                await StopApacheAsync();

                int httpPort = GetConfiguredPort("httpPort", 80);
                if (!CheckPortAvailableOrWarn(httpPort, "Apache", "web server"))
                {
                    return;
                }

                await StartApacheAsync();
            }
            finally
            {
                isApacheOperationInProgress = false;
                BtnToggleApache.IsEnabled = true;
            }
        }

        private async Task RestartMariaDBAsync()
        {
            if (isMariaDBOperationInProgress)
            {
                AddLog("MariaDB operation already in progress, cannot restart now");
                return;
            }

            isMariaDBOperationInProgress = true;
            BtnToggleMariaDB.IsEnabled = false;

            try
            {
                await StopMariaDBAsync();

                int mariadbPort = GetConfiguredPort("mariadbPort", 3306);
                if (!CheckPortAvailableOrWarn(mariadbPort, "MariaDB", "database"))
                {
                    return;
                }

                await StartMariaDBAsync();
            }
            finally
            {
                isMariaDBOperationInProgress = false;
                BtnToggleMariaDB.IsEnabled = true;
            }
        }

        // Toggle Button Click Handlers
        private async void BtnToggleApache_Click(object sender, RoutedEventArgs e)
        {
            // Prevent multiple clicks
            if (isApacheOperationInProgress)
            {
                AddLog("Apache operation already in progress, ignoring click");
                return;
            }

            isApacheOperationInProgress = true;
            BtnToggleApache.IsEnabled = false;

            try
            {
                if (isApacheRunning)
                {
                    await StopApacheAsync();
                }
                else
                {
                    int httpPort = GetConfiguredPort("httpPort", 80);
                    if (!CheckPortAvailableOrWarn(httpPort, "Apache", "web server"))
                    {
                        return;
                    }

                    await StartApacheAsync();
                }
            }
            finally
            {
                isApacheOperationInProgress = false;
                BtnToggleApache.IsEnabled = true;
            }
        }

        private async void BtnToggleMariaDB_Click(object sender, RoutedEventArgs e)
        {
            // Prevent multiple clicks
            if (isMariaDBOperationInProgress)
            {
                AddLog("MariaDB operation already in progress, ignoring click");
                return;
            }

            isMariaDBOperationInProgress = true;
            BtnToggleMariaDB.IsEnabled = false;

            try
            {
                if (isMariaDBRunning)
                {
                    await StopMariaDBAsync();
                }
                else
                {
                    int mariadbPort = GetConfiguredPort("mariadbPort", 3306);
                    if (!CheckPortAvailableOrWarn(mariadbPort, "MariaDB", "database"))
                    {
                        return;
                    }

                    await StartMariaDBAsync();
                }
            }
            finally
            {
                isMariaDBOperationInProgress = false;
                BtnToggleMariaDB.IsEnabled = true;
            }
        }

        private async Task StartApacheAsync()
        {
            AddLog("Starting Apache server...");
            StatusBarText.Text = "Starting Apache...";

            try
            {
                AddLog("Validating Apache configuration (httpd -t)...");
                string configError = await PathManager.TestApacheConfigAsync();
                if (configError != null)
                {
                    AddLog($"❌ Apache configuration test failed: {configError}");
                    MessageDialogWindow.Show(this,
                        new[] { "Apache configuration test failed (httpd -t):", configError },
                        550, 300);
                    return;
                }
                AddLog("Apache configuration OK");

                await Task.Run(() =>
                {
                    Process process = PathManager.StartApache();
                    apacheProcess = process;
                    process.EnableRaisingEvents = true;
                    process.Exited += OnTrackedProcessExited;
                });

                // Wait a moment for the process to start
                await Task.Delay(3000);

                AddLog("Apache start command executed");
                CheckProcessStatus();

                if (isApacheRunning)
                {
                    AddLog("Apache started successfully");
                }
                else
                {
                    AddLog("Warning: Apache process not detected after start command. Check Apache error logs.");
                }
            }
            catch (FileNotFoundException ex)
            {
                AddLog($"Error: {ex.Message}");
                MessageBox.Show(ex.Message, "File Not Found", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                AddLog($"Error starting Apache: {ex.Message}");
                MessageBox.Show($"Failed to start Apache: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                StatusBarText.Text = "Ready";
            }
        }

        private async Task StopApacheAsync()
        {
            AddLog("Stopping Apache server...");
            StatusBarText.Text = "Stopping Apache...";

            try
            {
                await Task.Run(() =>
                {
                    PathManager.StopApache();
                });

                // Wait a moment for the process to stop
                await Task.Delay(2000);

                AddLog("Apache stop command executed");
                CheckProcessStatus();

                if (!isApacheRunning)
                {
                    AddLog("Apache stopped successfully");
                }
                else
                {
                    AddLog("Warning: Apache process still detected after stop command");
                }
            }
            catch (Exception ex)
            {
                AddLog($"Error stopping Apache: {ex.Message}");
                MessageBox.Show($"Failed to stop Apache: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                StatusBarText.Text = "Ready";
            }
        }

        private async Task StartMariaDBAsync()
        {
            AddLog("Starting MariaDB server...");
            StatusBarText.Text = "Starting MariaDB...";

            try
            {
                AddLog("Validating MariaDB configuration...");
                string configError = PathManager.ValidateMariaDbConfig();
                if (configError != null)
                {
                    AddLog($"❌ MariaDB configuration check failed: {configError}");
                    MessageDialogWindow.Show(this,
                        new[] { "MariaDB configuration check failed:", configError },
                        550, 300);
                    return;
                }
                AddLog("MariaDB configuration OK");

                // mariadbd takes no arguments, so the configured port has to be written into
                // my.ini before starting, otherwise Options' "MariaDB Port" would do nothing.
                string portChange = PathManager.SyncMariaDbPort();
                if (portChange != null)
                {
                    AddLog(portChange);
                }

                await Task.Run(() =>
                {
                    Process process = PathManager.StartMariaDB();
                    mariaDBProcess = process;
                    process.EnableRaisingEvents = true;
                    process.Exited += OnTrackedProcessExited;
                });

                // Wait a moment for the process to start
                await Task.Delay(3000);

                AddLog("MariaDB start command executed");
                CheckProcessStatus();

                if (isMariaDBRunning)
                {
                    AddLog("MariaDB started successfully");
                }
                else
                {
                    AddLog("Warning: MariaDB process not detected after start command. Check MariaDB error logs.");
                }
            }
            catch (FileNotFoundException ex)
            {
                AddLog($"Error: {ex.Message}");
                MessageBox.Show(ex.Message, "File Not Found", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                AddLog($"Error starting MariaDB: {ex.Message}");
                MessageBox.Show($"Failed to start MariaDB: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                StatusBarText.Text = "Ready";
            }
        }

        private async Task StopMariaDBAsync()
        {
            AddLog("Stopping MariaDB server...");
            StatusBarText.Text = "Stopping MariaDB...";

            try
            {
                await Task.Run(() =>
                {
                    PathManager.StopMariaDB();
                });

                // Wait a moment for the process to stop
                await Task.Delay(2000);

                AddLog("MariaDB stop command executed");
                CheckProcessStatus();

                if (!isMariaDBRunning)
                {
                    AddLog("MariaDB stopped successfully");
                }
                else
                {
                    AddLog("Warning: MariaDB process still detected after stop command");
                }
            }
            catch (Exception ex)
            {
                AddLog($"Error stopping MariaDB: {ex.Message}");
                MessageBox.Show($"Failed to stop MariaDB: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                StatusBarText.Text = "Ready";
            }
        }

        /// <summary>
        /// Reads a port from the [Porte] section, falling back to <paramref name="fallback"/>
        /// when the stored value isn't a usable port number. config.ini can be edited by hand,
        /// so parsing it outright would throw before the user ever gets a chance to fix it
        /// in Options.
        /// </summary>
        private int GetConfiguredPort(string key, int fallback)
        {
            string raw = configManager.GetValue("Porte", key, fallback.ToString());

            if (int.TryParse(raw?.Trim(), out int port) && port >= 1 && port <= 65535)
            {
                return port;
            }

            AddLog($"Warning: invalid value '{raw}' for [Porte] {key} in config.ini - using {fallback}");
            return fallback;
        }

        /// <summary>
        /// Logs the check, and if the port is taken shows a warning dialog explaining that
        /// <paramref name="serviceName"/> can't start. Returns false when the port is busy.
        /// </summary>
        private bool CheckPortAvailableOrWarn(int port, string serviceName, string conflictingKind)
        {
            AddLog($"Checking if port {port} is available...");

            if (IsPortAvailable(port))
            {
                return true;
            }

            string[] arrmsg = {
                $"❌ Port {port} is already in use! Cannot start {serviceName}",
                $"Please check if another {conflictingKind} is running on port {port}."
            };
            MessageDialogWindow.Show(this, arrmsg, 500, 300);
            AddLog(arrmsg);
            return false;
        }

        private bool IsPortAvailable(int port)
        {
            try
            {
                // Prova ad aprire un listener sulla porta
                using (var listener = new TcpListener(IPAddress.Loopback, port))
                {
                    listener.Start();
                    listener.Stop();
                    return true; // Porta disponibile
                }
            }
            catch (SocketException)
            {
                // Porta già in uso
                return false;
            }
            catch (Exception ex)
            {
                AddLog($"Errore nel controllo porta: {ex.Message}");
                return false;
            }
        }

        private void OpenUrlInBrowser(string url, string linkName)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
                AddLog($"Opening {linkName}: {url}");
            }
            catch (Exception ex)
            {
                AddLog($"Error opening {linkName}: {ex.Message}");
                MessageBox.Show($"Failed to open {linkName}: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadVirtualHosts()
        {
            try
            {
                string HTTPD_VHOST_PATH = PathManager.ApacheHttpdVhost;

                if (!File.Exists(HTTPD_VHOST_PATH))
                {
                    MessageBox.Show($"File not found: {HTTPD_VHOST_PATH}", "Error",MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Estrai i ServerName dal file
                var virtualHosts = ParseVirtualHosts(HTTPD_VHOST_PATH);

                // Pulisci i menu items esistenti (mantieni solo l'icona se presente)
                VHostMenuItem.Items.Clear();

                // Aggiungi i nuovi menu items
                foreach (var vhost in virtualHosts)
                {
                    var menuItem = new MenuItem
                    {
                        Header = vhost.NameMenuItem,
                        Tag = vhost, // Salva l'intero oggetto VirtualHostInfo
                        Foreground = new SolidColorBrush(Color.FromRgb(224, 224, 224))
                    };
                    menuItem.Click += VHostWebSiteClick;
                    VHostMenuItem.Items.Add(menuItem);
                }                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during loading: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void VHostWebSiteClick(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem)
            {
                VirtualHostInfo obj = menuItem.Tag as VirtualHostInfo;

                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = obj.FullUrl,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error opening website: {ex.Message}", "Error",MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private List<VirtualHostInfo> ParseVirtualHosts(string filePath)
        {
            var virtualHosts = new List<VirtualHostInfo>();
            var content = File.ReadAllText(filePath);

            // The vhosts listen on ${HTTP_PORT}, so the links we build must carry the same
            // port the rest of the app uses (see the localhost links in MenuItemClick).
            string httpPort = configManager.GetValue("Porte", "httpPort", "80");

            // Pattern per trovare ServerName dentro blocchi VirtualHost
            // Cerca anche eventuali commenti dopo ServerName con
            // #NAME: mia voce | QUERY: 
            // posso avere anche più query string con #NAME: ... | QUERY: ....
            var pattern = @"<VirtualHost[^>]*>(.*?)</VirtualHost>";
            var matches = Regex.Matches(content, pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

            foreach (Match match in matches)
            {
                var vhostBlock = match.Groups[1].Value;
                var lines = vhostBlock.Split('\n');

                string serverName = null;
                Dictionary<string, string> queryString = new Dictionary<string, string>();

                foreach (var line in lines)
                {
                    var trimmedLine = line.Trim();

                    // Cerca ServerName (ignora se commentato)
                    if (trimmedLine.StartsWith("ServerName ", StringComparison.OrdinalIgnoreCase) && !trimmedLine.StartsWith("#"))
                    {
                        var parts = trimmedLine.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length > 1)
                        {
                            serverName = parts[1].Trim();
                        }
                    }

                    // Cerca un commento speciale per la query string
                    if (trimmedLine.StartsWith("#NAME:", StringComparison.OrdinalIgnoreCase))
                    {
                        string[] argstemp = trimmedLine.Split(new[] { '|' });
                        if(argstemp.Length == 2)
                        {
                            queryString.Add(argstemp[0].Substring(6).Trim(), argstemp[1].Substring(7).Trim());
                        }
                    }


                    // Cerca un commento speciale per la query string
                    // Formato: #QUERY: /path?param=value
                    //if (trimmedLine.StartsWith("#QUERY:", StringComparison.OrdinalIgnoreCase))
                    //{
                    //    queryString.Add(trimmedLine.Substring(7).Trim());
                    //}
                }

                // Aggiungi solo se ServerName è stato trovato
                if (!string.IsNullOrEmpty(serverName))
                {
                    // Verifica se esiste già
                    if (!virtualHosts.Any(v => v.ServerName == serverName))
                    {
                        if(queryString.Count > 0)
                        {
                            foreach(var coppia in queryString)
                            {
                                virtualHosts.Add(new VirtualHostInfo{ ServerName = serverName, QueryString = coppia.Value, NameMenuItem = coppia.Key, HttpPort = httpPort});
                            }
                        }
                        else
                        {
                            // Without a "#NAME: ... | QUERY: ..." comment there is no label to
                            // show, so fall back to the ServerName - otherwise the menu item
                            // would render as an empty (but clickable) row.
                            virtualHosts.Add(new VirtualHostInfo{ ServerName = serverName, QueryString = null, NameMenuItem = serverName, HttpPort = httpPort});
                        }
                    }
                }
            }

            return virtualHosts.OrderBy(v => v.ServerName).ToList();
        }

        //private List<string> ParseVirtualHosts(string filePath)
        //{
        //    var serverNames = new List<string>();
        //    var content = File.ReadAllText(filePath);

        //    // Pattern per trovare ServerName dentro blocchi VirtualHost
        //    // Ignora le righe commentate con #
        //    var pattern = @"<VirtualHost[^>]*>.*?ServerName\s+(\S+).*?</VirtualHost>";
        //    var matches = Regex.Matches(content, pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

        //    foreach (Match match in matches)
        //    {
        //        if (match.Groups.Count > 1)
        //        {
        //            var serverName = match.Groups[1].Value.Trim();

        //            // Verifica che la riga ServerName non sia commentata
        //            var vhostBlock = match.Value;
        //            var serverNameLine = vhostBlock.Split('\n')
        //                .FirstOrDefault(line => line.Contains("ServerName") && line.Contains(serverName));

        //            if (serverNameLine != null && !serverNameLine.TrimStart().StartsWith("#"))
        //            {
        //                if (!serverNames.Contains(serverName))
        //                {
        //                    serverNames.Add(serverName);
        //                }
        //            }
        //        }
        //    }

        //    return serverNames.OrderBy(s => s).ToList();
        //}
    }


    public class VirtualHostInfo
    {
        public string NameMenuItem { get; set; }
        public string ServerName { get; set; }
        public string QueryString { get; set; }

        /// <summary>Configured HTTP port ([Porte] httpPort). "80" is left out of the URL.</summary>
        public string HttpPort { get; set; } = "80";

        private string PortSuffix =>
            string.IsNullOrWhiteSpace(HttpPort) || HttpPort == "80" ? "" : $":{HttpPort}";

        public string FullUrl => string.IsNullOrEmpty(QueryString)
            ? $"http://{ServerName}{PortSuffix}"
            : $"http://{ServerName}{PortSuffix}{QueryString}";
    }
}