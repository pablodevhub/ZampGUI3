using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ZampGUI3
{
    public partial class App : Application
    {
        private const string ErrorLogFileName = "ZampGUI3_error.log";
        private const string SingleInstanceMutexName = "ZampGUI3_SingleInstance_Mutex";

        private Mutex singleInstanceMutex;

        public App()
        {
            // Without this, an unhandled exception in any async void handler (button clicks,
            // update check, WordPress install/backup/restore...) crashes the whole app with
            // no trace of what happened.
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            // Two copies of ZampGUI3 fighting over the same Apache/MariaDB start/stop and
            // ports would just cause confusing errors - only let one instance run.
            singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out bool isNewInstance);

            if (!isNewInstance)
            {
                MessageBox.Show("ZampGUI3 is already running.", "ZampGUI3", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (singleInstanceMutex != null)
            {
                // ReleaseMutex throws if this instance never actually acquired ownership
                // (the "already running" case above shuts down before owning it).
                try { singleInstanceMutex.ReleaseMutex(); } catch (ApplicationException) { }
                singleInstanceMutex.Dispose();
            }

            base.OnExit(e);
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LogUnhandledException(e.Exception);

            MessageBox.Show(
                $"An unexpected error occurred:\n\n{e.Exception.Message}\n\nDetails were saved to {ErrorLogFileName}.",
                "Unexpected Error", MessageBoxButton.OK, MessageBoxImage.Error);

            // Keep the app running instead of letting it crash outright.
            e.Handled = true;
        }

        private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            // Exceptions on non-UI threads land here and can't be recovered from (the process
            // is going down regardless) - the best we can do is make sure they're logged.
            if (e.ExceptionObject is Exception ex)
            {
                LogUnhandledException(ex);
            }
        }

        private static void LogUnhandledException(Exception ex)
        {
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ErrorLogFileName);
                File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\n\n");
            }
            catch
            {
                // Nothing more we can do if even logging fails.
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        public static void UseImmersiveDarkMode(IntPtr handle, bool enabled)
        {
            if (IsWindows10OrGreater(17763))
            {
                var attribute = DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1;
                if (IsWindows10OrGreater(18985))
                {
                    attribute = DWMWA_USE_IMMERSIVE_DARK_MODE;
                }

                int useImmersiveDarkMode = enabled ? 1 : 0;
                DwmSetWindowAttribute(handle, attribute, ref useImmersiveDarkMode, sizeof(int));
            }
        }

        private static bool IsWindows10OrGreater(int build = -1)
        {
            return Environment.OSVersion.Version.Major >= 10 && Environment.OSVersion.Version.Build >= build;
        }
    }
}