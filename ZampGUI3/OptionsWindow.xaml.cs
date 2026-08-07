using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32;

namespace ZampGUI3
{
    public partial class OptionsWindow : Window
    {
        private ConfigManager configManager;

        public OptionsWindow(ConfigManager config)
        {
            InitializeComponent();

            // Apply dark title bar
            this.SourceInitialized += (s, e) =>
            {
                var helper = new WindowInteropHelper(this);
                App.UseImmersiveDarkMode(helper.Handle, true);
            };

            configManager = config;
            LoadSettings();
        }

        private void LoadSettings()
        {
            // Load HTTP Port
            TxtHttpPort.Text = configManager.GetValue("Porte", "httpPort", "80");

            // Load MariaDB Port
            TxtMariadbPort.Text = configManager.GetValue("Porte", "mariadbPort", "3306");

            // Load Editor Path
            TxtEditorPath.Text = configManager.GetValue("ImpostazioniGenerali", "editor", "");

            // Load Apache PHP Versions
            string apachePhpVers = configManager.GetValue("FolderName", "apachephpvers", "");
            string[] versions = apachePhpVers.Split(',');
            foreach (string version in versions)
            {
                CmbApachePhpVersion.Items.Add(version.Trim());
            }

            // Set current version
            string currentVers = configManager.GetValue("FolderName", "currentvers", "");
            CmbApachePhpVersion.SelectedItem = currentVers;

            // Load Check Update
            string checkUpdate = configManager.GetValue("ImpostazioniGenerali", "checkLastVersionApp", "true");
            ChkCheckUpdate.IsChecked = checkUpdate.ToLower() == "true";

            // Load MariaDB credentials
            TxtMariaDBUser.Text = configManager.GetValue("MariaDB", "username", "root");
            TxtMariaDBPassword.Text = configManager.GetValue("MariaDB", "password", "root");
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }

        /// <summary>
        /// PreviewTextInput only filters typed characters - pasted text and out-of-range
        /// numbers still get through - so the ports are validated properly here on save.
        /// Without this an invalid value reaches config.ini and blows up later, when
        /// MainWindow parses it to start Apache/MariaDB.
        /// </summary>
        private static bool IsValidPort(string text)
        {
            return int.TryParse(text?.Trim(), out int port) && port >= 1 && port <= 65535;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Validate ports
            if (string.IsNullOrWhiteSpace(TxtHttpPort.Text) || string.IsNullOrWhiteSpace(TxtMariadbPort.Text))
            {
                MessageBox.Show("Ports cannot be empty.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsValidPort(TxtHttpPort.Text))
            {
                MessageBox.Show("HTTP Port must be a number between 1 and 65535.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtHttpPort.Focus();
                return;
            }

            if (!IsValidPort(TxtMariadbPort.Text))
            {
                MessageBox.Show("MariaDB Port must be a number between 1 and 65535.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtMariadbPort.Focus();
                return;
            }

            if (TxtHttpPort.Text.Trim() == TxtMariadbPort.Text.Trim())
            {
                MessageBox.Show("HTTP and MariaDB cannot share the same port.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (CmbApachePhpVersion.SelectedItem == null)
            {
                MessageBox.Show("Please select an Apache PHP version.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Save settings
            configManager.SetValue("Porte", "httpPort", TxtHttpPort.Text.Trim());
            configManager.SetValue("Porte", "mariadbPort", TxtMariadbPort.Text.Trim());
            configManager.SetValue("ImpostazioniGenerali", "editor", TxtEditorPath.Text);
            configManager.SetValue("FolderName", "currentvers", CmbApachePhpVersion.SelectedItem.ToString());
            configManager.SetValue("ImpostazioniGenerali", "checkLastVersionApp", ChkCheckUpdate.IsChecked == true ? "true" : "false");
            //configManager.SetValue("MariaDB", "username", TxtMariadbUser.Text);
            //configManager.SetValue("MariaDB", "password", TxtMariadbPassword.Text);

            MessageBox.Show("Some settings will be available at the next application startup.", "Settings Saved", MessageBoxButton.OK, MessageBoxImage.Information);

            DialogResult = true;
            Close();
        }
        private void BtnBrowseEditor_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Title = "Select Editor Executable",
                Filter = "Executable Files (*.exe)|*.exe|All Files (*.*)|*.*",
                FilterIndex = 1,
                CheckFileExists = true,
                CheckPathExists = true
            };

            // Set initial directory to current editor path if it exists
            string currentEditorPath = TxtEditorPath.Text;
            if (!string.IsNullOrWhiteSpace(currentEditorPath) && System.IO.File.Exists(currentEditorPath))
            {
                openFileDialog.InitialDirectory = System.IO.Path.GetDirectoryName(currentEditorPath);
                openFileDialog.FileName = System.IO.Path.GetFileName(currentEditorPath);
            }

            if (openFileDialog.ShowDialog() == true)
            {
                TxtEditorPath.Text = openFileDialog.FileName;
            }
        }
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}