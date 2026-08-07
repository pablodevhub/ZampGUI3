using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ZampGUI3
{
    /// <summary>
    /// Unified WordPress manager window.
    /// Handles: New Site | Save/Backup | Restore | Delete
    /// Opened from MainWindow.MenuItemClick() for all four WP menu items.
    /// </summary>
    public partial class WordPressManagerWindow : Window
    {
        // ──────────────────────────────────────────────────────────────
        // Fields injected from MainWindow
        // ──────────────────────────────────────────────────────────────

        /// <summary>The active htdocs folder (from PathManager.ApacheHtdocs).</summary>
        private readonly string _htdocsPath;

        /// <summary>Config manager used to read config.ini values.</summary>
        private readonly ConfigManager? _configManager;

        /// <summary>HTTP port read from config.ini [Porte] httpPort.</summary>
        private readonly string _httpPort;

        // Constant: backup file prefix (used to identify managed backups)
        private const string BackupPrefix = "bckwp-";

        /// <summary>
        /// MariaDB host from config.ini [MariaDB] host, defaulting to 127.0.0.1.
        /// Read from config rather than hard-coded so that config.ini stays the single
        /// source of truth shared with phpMyAdmin - see config.inc.php.
        /// </summary>
        private readonly string _dbHost;

        // ──────────────────────────────────────────────────────────────
        // Constructor
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Creates the WordPress manager window.
        /// </summary>
        /// <param name="htdocsPath">Full path to the active Apache htdocs folder.</param>
        /// <param name="configManager">Reference to the application config manager.</param>
        public WordPressManagerWindow(string htdocsPath, ConfigManager? configManager)
        {
            InitializeComponent();

            _htdocsPath = htdocsPath;
            _configManager = configManager;

            // Read HTTP port from config (default 80)
            _httpPort = _configManager?.GetValue("Porte", "httpPort", "80") ?? "80";

            // Read MariaDB host from config (default 127.0.0.1). GetValue only returns the
            // default when the key is missing entirely, so an empty value needs its own guard.
            string host = _configManager?.GetValue("MariaDB", "host", "127.0.0.1") ?? "127.0.0.1";
            _dbHost = string.IsNullOrWhiteSpace(host) ? "127.0.0.1" : host.Trim();

            // Populate the WP version combo from config [Wordpress] wpvers
            LoadWpVersionsCombo();
        }

        // ──────────────────────────────────────────────────────────────
        // Public entry point: open directly on a specific tab
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Call this after creating the window to jump to a specific tab.
        /// Valid values: "new" | "save" | "restore" | "delete"
        /// </summary>
        public void OpenOnTab(string tab)
        {
            switch (tab.ToLower())
            {
                case "save": ShowTab("save"); break;
                case "restore": ShowTab("restore"); break;
                case "delete": ShowTab("delete"); break;
                default: ShowTab("new"); break;
            }
        }

        // ──────────────────────────────────────────────────────────────
        // TAB switching
        // ──────────────────────────────────────────────────────────────

        private void BtnTabNew_Click(object sender, RoutedEventArgs e) => ShowTab("new");
        private void BtnTabSave_Click(object sender, RoutedEventArgs e) => ShowTab("save");
        private void BtnTabRestore_Click(object sender, RoutedEventArgs e) => ShowTab("restore");
        private void BtnTabDelete_Click(object sender, RoutedEventArgs e) => ShowTab("delete");

        /// <summary>
        /// Shows the requested panel and updates tab button styles.
        /// Also refreshes list data whenever a list-based tab is selected.
        /// </summary>
        private void ShowTab(string tab)
        {
            // Hide all panels
            PanelNew.Visibility = Visibility.Collapsed;
            PanelSave.Visibility = Visibility.Collapsed;
            PanelRestore.Visibility = Visibility.Collapsed;
            PanelDelete.Visibility = Visibility.Collapsed;

            // Reset all tab buttons to inactive style
            var inactive = (Style)FindResource("TabButtonStyle");
            var active = (Style)FindResource("TabButtonActiveStyle");
            BtnTabNew.Style = inactive;
            BtnTabSave.Style = inactive;
            BtnTabRestore.Style = inactive;
            BtnTabDelete.Style = inactive;

            // Activate the selected panel & button
            switch (tab)
            {
                case "save":
                    PanelSave.Visibility = Visibility.Visible;
                    BtnTabSave.Style = active;
                    LoadInstalledSites(LstSitesToSave);
                    break;

                case "restore":
                    PanelRestore.Visibility = Visibility.Visible;
                    BtnTabRestore.Style = active;
                    LoadBackupZips(LstBackupsToRestore);
                    break;

                case "delete":
                    PanelDelete.Visibility = Visibility.Visible;
                    BtnTabDelete.Style = active;
                    LoadInstalledSites(LstSitesToDelete);
                    break;

                default: // "new"
                    PanelNew.Visibility = Visibility.Visible;
                    BtnTabNew.Style = active;
                    break;
            }

            SetStatus("Ready.");
        }

        // ──────────────────────────────────────────────────────────────
        // Helpers: discover installed sites / backup zips
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns every sub-folder inside htdocs that contains a wp-config.php file.
        /// These are the WordPress sites managed by ZampGUI.
        /// </summary>
        private IEnumerable<string> GetInstalledWpSites()
        {
            if (!Directory.Exists(_htdocsPath))
                return Enumerable.Empty<string>();

            return Directory
                .GetDirectories(_htdocsPath)
                .Where(dir => File.Exists(Path.Combine(dir, "wp-config.php")))
                .Select(dir => Path.GetFileName(dir)!);
        }

        /// <summary>
        /// Returns every ZIP file in htdocs whose name starts with the backup prefix.
        /// Format: bckwp-{sitename}-{timestamp}.zip
        /// </summary>
        private IEnumerable<string> GetBackupZips()
        {
            if (!Directory.Exists(_htdocsPath))
                return Enumerable.Empty<string>();

            return Directory
                .GetFiles(_htdocsPath, $"{BackupPrefix}*.zip")
                .Select(f => Path.GetFileName(f)!);
        }

        private void LoadInstalledSites(ListBox listBox)
        {
            listBox.Items.Clear();
            foreach (var site in GetInstalledWpSites())
                listBox.Items.Add(site);

            if (listBox.Items.Count == 0)
                listBox.Items.Add("(no WordPress sites found)");
        }

        private void LoadBackupZips(ListBox listBox)
        {
            listBox.Items.Clear();
            foreach (var zip in GetBackupZips())
                listBox.Items.Add(zip);

            if (listBox.Items.Count == 0)
                listBox.Items.Add("(no backups found)");
        }

        // ──────────────────────────────────────────────────────────────
        // Helpers: combo and UI state
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Populates the version combo with values from config [Wordpress] wpvers.
        /// Falls back to a sensible default if config is unavailable.
        /// </summary>
        private void LoadWpVersionsCombo()
        {
            // Read comma-separated version list from config
            string rawVersions = _configManager?.GetValue("Wordpress", "wpvers", "latest") ?? "latest";
            string[] versions = rawVersions.Split(',', StringSplitOptions.RemoveEmptyEntries);

            CmbWpVersion.Items.Clear();
            foreach (var v in versions)
                CmbWpVersion.Items.Add(v.Trim());

            // Add a "custom" entry so users can type a specific version
            CmbWpVersion.Items.Add("custom…");

            CmbWpVersion.SelectedIndex = 0;
        }

        /// <summary>Shows/hides the custom-version text box based on combo selection.</summary>
        private void CmbWpVersion_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool isCustom = CmbWpVersion.SelectedItem?.ToString() == "custom…";
            LblCustomVersion.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
            TxtCustomVersion.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
        }

        // ──────────────────────────────────────────────────────────────
        // Status bar helpers
        // ──────────────────────────────────────────────────────────────

        private void SetStatus(string message, bool busy = false)
        {
            TxtStatus.Text = message;
            ProgressBar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SetBusy(string message) => SetStatus(message, busy: true);
        private void SetReady(string message) => SetStatus(message, busy: false);

        // ──────────────────────────────────────────────────────────────
        // VALIDATION helpers
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Site name must be alphanumeric, start with a letter, and contain no spaces.
        /// </summary>
        private static bool IsValidSiteName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            return Regex.IsMatch(name, @"^[a-zA-Z][a-zA-Z0-9]*$");
        }

        /// <summary>Returns the download URL for the requested WP version.</summary>
        private static string GetWordPressDownloadUrl(string version)
        {
            return version.Equals("latest", StringComparison.OrdinalIgnoreCase)
                ? "https://wordpress.org/latest.zip"
                : $"https://wordpress.org/wordpress-{version}.zip";
        }

        /// <summary>
        /// MariaDB user/password/port from config.ini [MariaDB]/[Porte]. These are read-only
        /// here (root/root by default) - the app has no UI to change them.
        /// </summary>
        private (string User, string Password, string Port) GetDbCredentials()
        {
            string user = _configManager?.GetValue("MariaDB", "username", "root") ?? "root";
            string pass = _configManager?.GetValue("MariaDB", "password", "root") ?? "root";
            string port = _configManager?.GetValue("Porte", "mariadbPort", "3306") ?? "3306";
            return (user, pass, port);
        }

        // ──────────────────────────────────────────────────────────────
        // ACTION: INSTALL NEW SITE
        // ──────────────────────────────────────────────────────────────

        private async void BtnInstall_Click(object sender, RoutedEventArgs e)
        {
            // ── Collect and validate form values ───────────────────────
            string siteName = TxtSiteName.Text.Trim();
            string tablePrefix = TxtTablePrefix.Text.Trim();

            // Extra wp-config.php constants are data, not code: they come from
            // config.ini [Wordpress] extraConstants. A missing or empty key injects
            // nothing, so a config.ini that doesn't carry the setting is safe as-is.
            List<string> extraConstants = ParseExtraConstants(
                _configManager?.GetValue("Wordpress", "extraConstants", "") ?? "");

            // Determine version
            string selectedVersion = CmbWpVersion.SelectedItem?.ToString() ?? "latest";
            if (selectedVersion == "custom…")
                selectedVersion = TxtCustomVersion.Text.Trim();

            // Validate site name
            if (!IsValidSiteName(siteName))
            {
                MessageBox.Show(
                    "Site Name must start with a letter and contain only alphanumeric characters (no spaces or special characters).",
                    "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Validate version format (if not "latest")
            if (!selectedVersion.Equals("latest", StringComparison.OrdinalIgnoreCase) &&
                !Regex.IsMatch(selectedVersion, @"^\d+\.\d+\.\d+$"))
            {
                MessageBox.Show(
                    "Version must be 'latest' or in the format major.minor.patch (e.g. 6.7.5).",
                    "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Check that the site folder does not already exist
            string siteFolder = Path.Combine(_htdocsPath, siteName);
            if (Directory.Exists(siteFolder))
            {
                MessageBox.Show(
                    $"A folder named '{siteName}' already exists in htdocs.\nChoose a different site name.",
                    "Site Already Exists", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ── Start installation ─────────────────────────────────────
            BtnInstall.IsEnabled = false;
            try
            {
                string downloadUrl = GetWordPressDownloadUrl(selectedVersion);
                string zipPath = Path.Combine(_htdocsPath, $"wordpress-{selectedVersion}.zip");

                // Step 1 — Download WordPress ZIP
                SetBusy($"Downloading WordPress {selectedVersion}…");
                await DownloadFileAsync(downloadUrl, zipPath);

                // Step 2 — Extract to a temporary folder, then rename to site name
                SetBusy("Extracting…");
                await Task.Run(() =>
                {
                    string tempExtract = Path.Combine(_htdocsPath, "_wp_extract_temp");
                    if (Directory.Exists(tempExtract))
                        Directory.Delete(tempExtract, recursive: true);

                    ZipFile.ExtractToDirectory(zipPath, tempExtract);

                    // WordPress always extracts into a sub-folder called "wordpress"
                    string extractedWp = Path.Combine(tempExtract, "wordpress");
                    Directory.Move(extractedWp, siteFolder);
                    Directory.Delete(tempExtract, recursive: true);
                });

                // Step 3 — Rename wp-config-sample.php → wp-config.php
                SetBusy("Configuring wp-config.php…");
                string configSample = Path.Combine(siteFolder, "wp-config-sample.php");
                string configFile = Path.Combine(siteFolder, "wp-config.php");
                if (File.Exists(configSample))
                    File.Move(configSample, configFile);
                else
                    throw new FileNotFoundException("wp-config-sample.php not found in the extracted archive.");

                // Step 4 — Generate auth keys and salts locally
                string salts = await FetchWordPressSaltsAsync();

                var (dbUser, dbPass, dbPort) = GetDbCredentials();

                // WordPress reads the port out of DB_HOST ("host:port"); there is no separate
                // constant for it. Written unconditionally so the value stays correct no
                // matter which port MariaDB was configured with.
                string dbHostForWp = $"{_dbHost}:{dbPort}";

                // Step 5 — Patch wp-config.php
                SetBusy("Patching wp-config.php…");
                await Task.Run(() => PatchWpConfig(
                    configFile, siteName, tablePrefix, salts, extraConstants, dbHostForWp, dbUser, dbPass));

                // Step 6 — Create the database in MariaDB
                SetBusy($"Creating database 'wp_{siteName}'…");
                string dbName = $"wp_{siteName}";

                string createDbArgs =
                    $"-h {_dbHost} --port={dbPort} --protocol=TCP " +
                    $"-u {dbUser} -p{dbPass} " +
                    $"-e \"CREATE DATABASE IF NOT EXISTS `{dbName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;\"";
                await RunProcessAsync(PathManager.MariaDbClientExe, createDbArgs);


                // Step 7 — Open the browser on the WP installation page
                string port = _httpPort == "80" ? string.Empty : $":{_httpPort}";
                string url = $"http://localhost{port}/{siteName}";
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

                // Spell out what went into wp-config.php rather than leaving it to be
                // inferred - these constants change how the site behaves.
                string extrasNote = extraConstants.Count > 0
                    ? $"\n\nExtra constants written to wp-config.php:\n{string.Join("\n", extraConstants)}"
                    : "";

                SetReady($"✔ WordPress '{siteName}' installed. Browser opened at {url}");
                MessageBox.Show(
                    $"WordPress installed successfully!\n\nURL: {url}\n\nComplete the installation in your browser.{extrasNote}",
                    "Installation Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                string? cleanupWarning = CleanUpFailedInstall(siteFolder);

                SetReady("Error during installation.");

                string message = $"Installation failed:\n\n{ex.Message}";
                if (cleanupWarning != null)
                    message += $"\n\n{cleanupWarning}";

                MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnInstall.IsEnabled = true;
            }
        }

        /// <summary>
        /// Removes the half-built site folder (and the extraction scratch folder) left behind
        /// when an install fails part-way through - for instance when MariaDB is down and the
        /// CREATE DATABASE step fails after the files have already been extracted.
        ///
        /// This is safe because BtnInstall_Click refuses to start at all when the folder
        /// already exists, so anything sitting there was created by this run. Without the
        /// cleanup that same pre-flight check would block the user from retrying with the
        /// same site name until they deleted the folder by hand.
        ///
        /// Returns a warning to append to the error dialog if something could not be removed,
        /// otherwise null.
        /// </summary>
        private string? CleanUpFailedInstall(string siteFolder)
        {
            string[] leftovers = { siteFolder, Path.Combine(_htdocsPath, "_wp_extract_temp") };
            List<string> failed = new List<string>();

            foreach (string folder in leftovers)
            {
                try
                {
                    if (Directory.Exists(folder))
                        Directory.Delete(folder, recursive: true);
                }
                catch
                {
                    // Never let a cleanup problem hide the error that actually caused the
                    // failure - just report which folders are still there.
                    failed.Add(folder);
                }
            }

            if (failed.Count == 0) return null;

            return "These folders could not be removed and must be deleted manually before "
                 + "retrying with the same site name:\n" + string.Join("\n", failed);
        }

        // ──────────────────────────────────────────────────────────────
        // ACTION: SAVE / BACKUP
        // ──────────────────────────────────────────────────────────────

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string? siteName = LstSitesToSave.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(siteName) || siteName.StartsWith("("))
            {
                MessageBox.Show("Please select a site to back up.", "No Selection",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string siteFolder = Path.Combine(_htdocsPath, siteName);

            // Read DB name from wp-config.php  (DB_NAME constant)
            string configPath = Path.Combine(siteFolder, "wp-config.php");
            string dbName = ReadDbNameFromWpConfig(configPath);
            if (string.IsNullOrEmpty(dbName))
            {
                MessageBox.Show("Could not determine the database name from wp-config.php.",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Build backup file name: bckwp-{sitename}-{yyyyMMdd_HHmmss}.zip
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string backupName = $"{BackupPrefix}{siteName}-{timestamp}.zip";
            string backupPath = Path.Combine(_htdocsPath, backupName);

            // Read MariaDB credentials from config
            var (dbUser, dbPass, dbPort) = GetDbCredentials();
            string mysqldumpPath = PathManager.MariaDbDumpExe;

            BtnSave.IsEnabled = false;

            // Lives in the system temp folder, so it must be cleaned up on every path out
            // of this method - see the finally block below.
            string sqlDumpPath = Path.Combine(Path.GetTempPath(), $"{dbName}_{timestamp}.sql");

            try
            {
                SetBusy($"Dumping database '{dbName}'…");

                // Dump the database to a temporary SQL file
                await RunMysqldumpAsync(mysqldumpPath, _dbHost, dbPort, dbUser, dbPass, dbName, sqlDumpPath);

                SetBusy("Creating ZIP archive…");
                await Task.Run(() =>
                {
                    using var archive = ZipFile.Open(backupPath, ZipArchiveMode.Create);

                    // Add all site files
                    AddDirectoryToZip(archive, siteFolder, siteName);

                    // Add the SQL dump at the root of the archive
                    archive.CreateEntryFromFile(sqlDumpPath, Path.GetFileName(sqlDumpPath));
                });

                SetReady($"✔ Backup saved: {backupName}");
                MessageBox.Show($"Backup created successfully:\n{backupName}", "Backup Complete",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                // Refresh the list
                LoadInstalledSites(LstSitesToSave);
            }
            catch (Exception ex)
            {
                SetReady("Error during backup.");
                MessageBox.Show($"Backup failed:\n\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                DeleteTempFile(sqlDumpPath);
                BtnSave.IsEnabled = true;
            }
        }

        /// <summary>
        /// Removes a scratch file from the system temp folder. ZampGUI is meant to be fully
        /// portable, so the SQL dumps it parks outside the installation folder must never
        /// outlive the operation that created them - not even when that operation failed.
        /// </summary>
        private static void DeleteTempFile(string? path)
        {
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
                // A leftover temp file is not worth masking the real error with.
            }
        }

        // ──────────────────────────────────────────────────────────────
        // ACTION: RESTORE
        // ──────────────────────────────────────────────────────────────

        private async void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            string? backupFileName = LstBackupsToRestore.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(backupFileName) || backupFileName.StartsWith("("))
            {
                MessageBox.Show("Please select a backup ZIP to restore.", "No Selection",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Parse site name from backup file name: bckwp-{sitename}-{timestamp}.zip
            string siteName = ParseSiteNameFromBackup(backupFileName);
            if (string.IsNullOrEmpty(siteName))
            {
                MessageBox.Show("Cannot determine site name from backup file name.",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string siteFolder = Path.Combine(_htdocsPath, siteName);
            bool siteExists = Directory.Exists(siteFolder);

            // Confirm overwrite
            if (siteExists)
            {
                var result = MessageBox.Show(
                    $"Site '{siteName}' already exists and will be OVERWRITTEN.\nContinue?",
                    "Confirm Restore", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result != MessageBoxResult.Yes) return;
            }

            string backupPath = Path.Combine(_htdocsPath, backupFileName);
            var (dbUser, dbPass, dbPort) = GetDbCredentials();
            string mysqlPath = PathManager.MariaDbClientExe;


            BtnRestore.IsEnabled = false;

            // Lives in the system temp folder, so it must be cleaned up on every path out
            // of this method - see the finally block below.
            string? sqlFilePath = null;

            try
            {
                SetBusy("Extracting backup ZIP…");

                await Task.Run(() =>
                {
                    string tempExtract = Path.Combine(_htdocsPath, "_restore_temp");
                    if (Directory.Exists(tempExtract))
                        Directory.Delete(tempExtract, recursive: true);

                    // Extract and validate BEFORE touching the installed site. Deleting it
                    // first would mean a corrupt or unexpected archive destroys a working
                    // installation with nothing left to restore from.
                    ZipFile.ExtractToDirectory(backupPath, tempExtract);

                    try
                    {
                        string extractedSite = Path.Combine(tempExtract, siteName);
                        if (!Directory.Exists(extractedSite))
                        {
                            throw new Exception(
                                $"The backup does not contain a '{siteName}' folder. Nothing was changed.");
                        }

                        // Take the SQL dump out of the extract folder before the swap.
                        string? extractedSql = Directory.GetFiles(tempExtract, "*.sql").FirstOrDefault();
                        if (extractedSql != null)
                        {
                            sqlFilePath = Path.Combine(Path.GetTempPath(), Path.GetFileName(extractedSql));
                            File.Move(extractedSql, sqlFilePath, overwrite: true);
                        }

                        // Swap: park the current site aside, move the restored one in, and
                        // only then throw the old copy away. If the move fails, put the
                        // original back rather than leaving the user with no site at all.
                        string parkedOld = Path.Combine(
                            _htdocsPath, $"_restore_old_{siteName}_{DateTime.Now:yyyyMMdd_HHmmss}");

                        bool parked = false;
                        if (Directory.Exists(siteFolder))
                        {
                            Directory.Move(siteFolder, parkedOld);
                            parked = true;
                        }

                        try
                        {
                            Directory.Move(extractedSite, siteFolder);
                        }
                        catch
                        {
                            if (parked) Directory.Move(parkedOld, siteFolder);
                            throw;
                        }

                        if (parked) Directory.Delete(parkedOld, recursive: true);
                    }
                    finally
                    {
                        if (Directory.Exists(tempExtract))
                            Directory.Delete(tempExtract, recursive: true);
                    }
                });

                // Restore the database
                if (sqlFilePath != null && File.Exists(sqlFilePath))
                {
                    // Read DB name from the restored wp-config.php
                    string configPath = Path.Combine(siteFolder, "wp-config.php");
                    string dbName = ReadDbNameFromWpConfig(configPath);

                    if (!string.IsNullOrEmpty(dbName))
                    {
                        SetBusy($"Restoring database '{dbName}'…");
                        await RunMysqlRestoreAsync(mysqlPath, _dbHost, dbPort, dbUser, dbPass, dbName, sqlFilePath);
                    }
                }

                SetReady($"✔ Site '{siteName}' restored successfully.");
                MessageBox.Show($"Restore completed for site '{siteName}'.", "Restore Complete",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                LoadBackupZips(LstBackupsToRestore);
            }
            catch (Exception ex)
            {
                SetReady("Error during restore.");
                MessageBox.Show($"Restore failed:\n\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                DeleteTempFile(sqlFilePath);
                BtnRestore.IsEnabled = true;
            }
        }

        // ──────────────────────────────────────────────────────────────
        // ACTION: DELETE SITE
        // ──────────────────────────────────────────────────────────────

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            string? siteName = LstSitesToDelete.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(siteName) || siteName.StartsWith("("))
            {
                MessageBox.Show("Please select a site to delete.", "No Selection",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Double-confirm: destructive action
            var confirm = MessageBox.Show(
                $"Are you sure you want to permanently delete:\n\n" +
                $"  • Folder:   htdocs/{siteName}\n" +
                $"  • Database: wp_{siteName}\n\n" +
                "This action cannot be undone.",
                "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            string siteFolder = Path.Combine(_htdocsPath, siteName);
            string configPath = Path.Combine(siteFolder, "wp-config.php");
            string dbName = ReadDbNameFromWpConfig(configPath);
            var (dbUser, dbPass, dbPort) = GetDbCredentials();
            string mysqlPath = PathManager.MariaDbClientExe;

            BtnDelete.IsEnabled = false;
            try
            {
                // Drop the database
                if (!string.IsNullOrEmpty(dbName))
                {
                    SetBusy($"Dropping database '{dbName}'…");
                    await DropDatabaseAsync(mysqlPath, _dbHost, dbPort, dbUser, dbPass, dbName);
                }

                // Remove the site folder
                SetBusy($"Deleting folder '{siteName}'…");
                await Task.Run(() =>
                {
                    if (Directory.Exists(siteFolder))
                        Directory.Delete(siteFolder, recursive: true);
                });

                SetReady($"✔ Site '{siteName}' deleted.");
                MessageBox.Show($"Site '{siteName}' has been deleted.", "Delete Complete",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                LoadInstalledSites(LstSitesToDelete);
            }
            catch (Exception ex)
            {
                SetReady("Error during deletion.");
                MessageBox.Show($"Delete failed:\n\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnDelete.IsEnabled = true;
            }
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: Patch wp-config.php
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Applies all required substitutions to the wp-config.php file:
        ///  - DB_NAME   → wp_{siteName}
        ///  - DB_HOST   → host:port from config.ini
        ///  - DB_USER / DB_PASSWORD → credentials from config.ini
        ///  - Auth keys/salts block → freshly downloaded salts
        ///  - $table_prefix → value from the form
        ///  - Optional extra constants after WP_DEBUG
        /// </summary>
        private static void PatchWpConfig(
            string configPath,
            string siteName,
            string tablePrefix,
            string salts,
            IReadOnlyList<string> extraConstants,
            string dbHost,
            string dbUser,
            string dbPassword)
        {
            string content = File.ReadAllText(configPath, Encoding.UTF8);

            // 1. DB_NAME
            content = Regex.Replace(
                content,
                @"define\(\s*'DB_NAME',\s*'[^']*'\s*\);",
                $"define( 'DB_NAME', 'wp_{siteName}' );");

            // 2. DB_USER - from config.ini, not hard-coded, so it can't drift away from the
            // credentials actually used to create the database.
            content = Regex.Replace(
                content,
                @"define\(\s*'DB_USER',\s*'[^']*'\s*\);",
                PhpDefine("DB_USER", dbUser));

            // 3. DB_PASSWORD
            content = Regex.Replace(
                content,
                @"define\(\s*'DB_PASSWORD',\s*'[^']*'\s*\);",
                PhpDefine("DB_PASSWORD", dbPassword));

            // 3b. DB_HOST - the sample ships "localhost", which pins WordPress to the default
            // 3306 and breaks the site whenever MariaDB runs on another port.
            content = Regex.Replace(
                content,
                @"define\(\s*'DB_HOST',\s*'[^']*'\s*\);",
                PhpDefine("DB_HOST", dbHost));

            // 4. Replace the entire salts block with freshly fetched salts
            content = Regex.Replace(
                content,
                @"define\(\s*'AUTH_KEY'.*?define\(\s*'NONCE_SALT'.*?\);\s*",
                salts.Trim() + "\r\n",
                RegexOptions.Singleline);

            // 5. $table_prefix
            content = Regex.Replace(
                content,
                @"\$table_prefix\s*=\s*'[^']*';",
                $"$table_prefix = '{tablePrefix}';");

            // 6. Optional extra constants after WP_DEBUG
            if (extraConstants.Count > 0)
            {
                // These lines carry values that came from config.ini, so any "$" in them
                // has to be escaped - in a replacement string "$1" and friends would
                // otherwise be expanded as capture group references.
                string block = ("\r\n" + string.Join("\r\n", extraConstants)).Replace("$", "$$");

                content = Regex.Replace(
                    content,
                    @"(define\(\s*'WP_DEBUG',\s*false\s*\);)",
                    "$1" + block);
            }

            File.WriteAllText(configPath, content, Encoding.UTF8);
        }

        /// <summary>
        /// Turns the [Wordpress] extraConstants setting into wp-config.php define() lines.
        ///
        /// Format: NAME=value pairs separated by "|", for example
        ///   extraConstants=WP_POST_REVISIONS=5|WP_AUTO_UPDATE_CORE=false
        ///
        /// A missing or empty key yields an empty list and nothing gets injected. That is
        /// the point: a package ships safe by construction instead of relying on someone
        /// remembering to change a value before zipping it.
        ///
        /// Entries without a "=", or whose name isn't a valid PHP constant identifier,
        /// are skipped rather than written out as broken PHP.
        /// </summary>
        private static List<string> ParseExtraConstants(string raw)
        {
            var defines = new List<string>();

            if (string.IsNullOrWhiteSpace(raw)) return defines;

            Regex validName = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*$");

            foreach (string entry in raw.Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                int separator = entry.IndexOf('=');
                if (separator <= 0) continue;

                string name = entry.Substring(0, separator).Trim();
                string value = entry.Substring(separator + 1).Trim();

                if (!validName.IsMatch(name)) continue;

                defines.Add($"define( '{name}', {ToPhpLiteral(value)} );");
            }

            return defines;
        }

        /// <summary>
        /// Builds a define() line meant to be used as a Regex.Replace replacement string.
        /// The value comes from config.ini, so quotes and backslashes are escaped for PHP,
        /// and "$" is doubled - in a replacement string "$1" would otherwise be expanded as
        /// a capture group reference.
        /// </summary>
        private static string PhpDefine(string name, string value)
        {
            string escaped = value.Replace("\\", "\\\\").Replace("'", "\\'");
            return $"define( '{name}', '{escaped}' );".Replace("$", "$$");
        }

        /// <summary>
        /// Renders an ini value as a PHP literal: true/false/null and plain integers go in
        /// bare, everything else becomes a single-quoted string.
        /// </summary>
        private static string ToPhpLiteral(string value)
        {
            if (value.Equals("true", StringComparison.OrdinalIgnoreCase)
                || value.Equals("false", StringComparison.OrdinalIgnoreCase)
                || value.Equals("null", StringComparison.OrdinalIgnoreCase))
            {
                return value.ToLowerInvariant();
            }

            if (long.TryParse(value, out _)) return value;

            return "'" + value.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: Read DB_NAME from wp-config.php
        // ──────────────────────────────────────────────────────────────

        /// <summary>Extracts the DB_NAME value from an existing wp-config.php.</summary>
        private static string ReadDbNameFromWpConfig(string configPath)
        {
            if (!File.Exists(configPath)) return string.Empty;

            string content = File.ReadAllText(configPath, Encoding.UTF8);
            var match = Regex.Match(content, @"define\(\s*'DB_NAME',\s*'([^']*)'\s*\);");
            return match.Success ? match.Groups[1].Value : string.Empty;
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: Parse site name from backup file name
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Extracts site name from backup file name format:
        /// bckwp-{sitename}-{yyyyMMdd_HHmmss}.zip
        /// </summary>
        private static string ParseSiteNameFromBackup(string fileName)
        {
            // Remove prefix and .zip extension
            if (!fileName.StartsWith(BackupPrefix)) return string.Empty;

            string withoutPrefix = fileName.Substring(BackupPrefix.Length);
            // Remove trailing .zip
            if (withoutPrefix.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                withoutPrefix = withoutPrefix[..^4];

            // The timestamp is the last segment after the last '-' that matches yyyyMMdd_HHmmss (15 chars)
            // Format: {sitename}-{timestamp}  where timestamp = "20240115_153045"
            int lastDash = withoutPrefix.LastIndexOf('-');
            if (lastDash <= 0) return string.Empty;

            return withoutPrefix[..lastDash];
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: File download
        // ──────────────────────────────────────────────────────────────

        private static async Task DownloadFileAsync(string url, string destinationPath)
        {
            // Skip download if file already exists (cached WP zip)
            if (File.Exists(destinationPath)) return;

            using var client = new HttpClient();
            client.Timeout = TimeSpan.FromMinutes(5);
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync();
            await using var file = File.Create(destinationPath);
            await stream.CopyToAsync(file);
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: Fetch WordPress salts
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Generates the 8 WordPress auth keys and salts locally using
        /// random alphanumeric strings, avoiding special-character issues
        /// that can occur when fetching from the WP API.
        /// </summary>
        private static Task<string> FetchWordPressSaltsAsync()
        {
            var salts = new StringBuilder();
            salts.AppendLine($"define('AUTH_KEY',         '{GenerateRandomKey()}');");
            salts.AppendLine($"define('SECURE_AUTH_KEY',  '{GenerateRandomKey()}');");
            salts.AppendLine($"define('LOGGED_IN_KEY',    '{GenerateRandomKey()}');");
            salts.AppendLine($"define('NONCE_KEY',        '{GenerateRandomKey()}');");
            salts.AppendLine($"define('AUTH_SALT',        '{GenerateRandomKey()}');");
            salts.AppendLine($"define('SECURE_AUTH_SALT', '{GenerateRandomKey()}');");
            salts.AppendLine($"define('LOGGED_IN_SALT',   '{GenerateRandomKey()}');");
            salts.AppendLine($"define('NONCE_SALT',       '{GenerateRandomKey()}');");
            return Task.FromResult(salts.ToString());
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: Add directory contents to ZIP archive
        // ──────────────────────────────────────────────────────────────

        private static void AddDirectoryToZip(ZipArchive archive, string sourceDir, string entryPrefix)
        {
            foreach (string file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            {
                string relativePath = Path.GetRelativePath(sourceDir, file);
                string entryName = Path.Combine(entryPrefix, relativePath).Replace('\\', '/');
                archive.CreateEntryFromFile(file, entryName);
            }
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: mysqldump (backup DB to SQL file)
        // ──────────────────────────────────────────────────────────────

        private static async Task RunMysqldumpAsync(
            string mysqldumpPath,
            string host, string port, string user, string pass,
            string dbName, string outputSqlPath)
        {
            string args =
                $"--host={host} --port={port} --user={user} --password={pass} " +
                $"--single-transaction --routines --triggers \"{dbName}\" " +
                $"--result-file=\"{outputSqlPath}\"";

            await RunProcessAsync(mysqldumpPath, args);
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: mysql restore (pipe SQL file into mysql)
        // ──────────────────────────────────────────────────────────────

        private static async Task RunMysqlRestoreAsync(
            string mysqlPath,
            string host, string port, string user, string pass,
            string dbName, string sqlFilePath)
        {
            // Create database if it does not exist
            string createDbArgs =
                $"--host={host} --port={port} --user={user} --password={pass} " +
                $"-e \"CREATE DATABASE IF NOT EXISTS {dbName} CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;\"";
            await RunProcessAsync(mysqlPath, createDbArgs);

            // Import the SQL dump
            string importArgs =
                $"--host={host} --port={port} --user={user} --password={pass} " +
                $"\"{dbName}\" < \"{sqlFilePath}\"";

            // Use cmd /c for the pipe redirect
            await RunProcessAsync("cmd.exe", $"/c \"\"{mysqlPath}\" {importArgs}\"");
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: Drop database
        // ──────────────────────────────────────────────────────────────

        private static async Task DropDatabaseAsync(
            string mysqlPath,
            string host, string port, string user, string pass,
            string dbName)
        {
            string args =
                $"--host={host} --port={port} --user={user} --password={pass} " +
                $"-e \"DROP DATABASE IF EXISTS {dbName};\"";

            await RunProcessAsync(mysqlPath, args);
        }

        // ──────────────────────────────────────────────────────────────
        // HELPER: Generic process runner
        // ──────────────────────────────────────────────────────────────

        private static async Task RunProcessAsync(string fileName, string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            using var process = new Process { StartInfo = psi };
            process.Start();

            string stderr = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
                throw new Exception($"Process '{Path.GetFileName(fileName)}' exited with code {process.ExitCode}.\n{stderr}");
        }

        /// <summary>
        /// Generates a random alphanumeric string of the specified length.
        /// Used to replace WordPress auth keys and salts locally,
        /// avoiding issues with special characters returned by the WP API.
        /// </summary>
        private static string GenerateRandomKey(int length = 64)
        {
            const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
            var bytes = new byte[length];
            rng.GetBytes(bytes);
            return new string(bytes.Select(b => chars[b % chars.Length]).ToArray());
        }
    }
}
