using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace ZampGUI3
{
    public class ConfigManager
    {
        public string ConfigFilePath { get; private set; }

        // False when config.ini was missing at startup. LoadConfig() (which is the only
        // method that writes to the file) checks this so we never recreate config.ini out
        // from under a user who is just about to see the "file not found" shutdown happen -
        // Application.Current.Shutdown() only *requests* a shutdown, it doesn't stop the
        // rest of the constructor/caller from running first.
        private readonly bool isValid = true;

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern int GetPrivateProfileString(string section, string key, string defaultValue, StringBuilder retVal, int size, string filePath);

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern long WritePrivateProfileString(string section, string key, string value, string filePath);

        public ConfigManager()
        {
#if DEBUG
            // In Debug da Visual Studio l'eseguibile gira da bin\Debug\..., ma programmi esterni
            // lanciati dalla cartella di deploy reale (phpMyAdmin in Apps\web\pma\config.inc.php,
            // che legge le credenziali/porta MariaDB direttamente da li) si aspettano sempre il
            // config.ini della cartella di deploy. Usarne uno diverso da quello letto da questi
            // programmi disallineerebbe le porte appena salvate dalle Opzioni.
            string exePath = @"C:\Users\pablo\Desktop\varie\portable\rolling_zampv3\ZampGUI_3.0.7_mio\Apps\ZampGUI3";
#else
            string exePath = AppDomain.CurrentDomain.BaseDirectory;
#endif
            ConfigFilePath = Path.Combine(exePath, "config.ini");

            if (!File.Exists(ConfigFilePath))
            {
                isValid = false;
                MessageBox.Show("Configuration file 'config.ini' not found. The application will now exit.", "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
            }
        }

        public void LoadConfig()
        {
            if (!isValid) return;

            // Generate UUID if not present
            string uuid = GetValue("ImpostazioniGenerali", "uuid", "");
            if (string.IsNullOrEmpty(uuid))
            {
                uuid = Guid.NewGuid().ToString();
                SetValue("ImpostazioniGenerali", "uuid", uuid);
            }

            string pathBase = GetValue("ImpostazioniGenerali", "pathBase", "");
            string pathBase_debugvscode = GetValue("ImpostazioniGenerali", "pathBase_debugvscode", "");
            string zampgui_root_dir = GetGrandParentDirectory();

            if(Directory.Exists(pathBase_debugvscode))
            {
                SetValue("ImpostazioniGenerali", "pathBase", pathBase_debugvscode);
            }
            else if (!Directory.Exists(pathBase) || pathBase != zampgui_root_dir)
            {
                SetValue("ImpostazioniGenerali", "pathBase", zampgui_root_dir);
            }
        }

        public string GetValue(string section, string key, string defaultValue = "")
        {
            // Start generously (old code used a fixed 255-char buffer, which silently
            // truncated long paths/URLs). Grow and retry if the value doesn't fit.
            int bufferSize = 1024;
            while (true)
            {
                StringBuilder temp = new StringBuilder(bufferSize);
                int length = GetPrivateProfileString(section, key, defaultValue, temp, bufferSize, ConfigFilePath);

                if (length < bufferSize - 1 || bufferSize >= 65536)
                {
                    return temp.ToString();
                }

                bufferSize *= 4;
            }
        }

        public int GetInt(string section, string key, int defaultValue = 0)
        {
            string value = GetValue(section, key, defaultValue.ToString());
            return int.TryParse(value, out int result) ? result : defaultValue;
        }

        public void SetValue(string section, string key, string value)
        {
            WritePrivateProfileString(section, key, value, ConfigFilePath);
        }

        private string GetGrandParentDirectory()
        {
            string executableDir = Path.GetDirectoryName(Assembly.GetEntryAssembly().Location);
            return Directory.GetParent(Directory.GetParent(executableDir)?.FullName)?.FullName;
        }

    }
}