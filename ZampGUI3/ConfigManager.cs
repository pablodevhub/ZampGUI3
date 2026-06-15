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

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern int GetPrivateProfileString(string section, string key, string defaultValue, StringBuilder retVal, int size, string filePath);

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern long WritePrivateProfileString(string section, string key, string value, string filePath);

        public ConfigManager()
        {
            string exePath = AppDomain.CurrentDomain.BaseDirectory;
            ConfigFilePath = Path.Combine(exePath, "config.ini");

            if (!File.Exists(ConfigFilePath))
            {
                MessageBox.Show("Configuration file 'config.ini' not found. The application will now exit.", "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
            }
        }

        public void LoadConfig()
        {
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
            StringBuilder temp = new StringBuilder(255);
            GetPrivateProfileString(section, key, defaultValue, temp, 255, ConfigFilePath);
            return temp.ToString();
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