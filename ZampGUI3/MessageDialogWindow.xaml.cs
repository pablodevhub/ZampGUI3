using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ZampGUI3
{
    public partial class MessageDialogWindow : Window
    {
        private string _linkUrl;

        public MessageDialogWindow(string[] arrmsg, double width, double height, string linkText = null, string linkUrl = null)
        {
            InitializeComponent();

            // Set window size
            this.Width = width;
            this.Height = height;

            // Set the message (preserve newlines)
            foreach (var line in arrmsg)
            {
                MessageTextBlock.Text += line + Environment.NewLine;
            }
            MessageTextBlock.Text = MessageTextBlock.Text.Trim();

            // Configure link if provided
            if (!string.IsNullOrEmpty(linkText) && !string.IsNullOrEmpty(linkUrl))
            {
                LinkButton.Content = linkText;
                LinkButton.Visibility = Visibility.Visible;
                _linkUrl = linkUrl;
            }
        }

        private void LinkButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(_linkUrl))
                {
                    // Open the URL in the default browser
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = _linkUrl,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to open link: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// Shows the message dialog as a modal window
        /// </summary>
        /// <param name="owner">The parent window</param>
        /// <param name="message">The message to display (supports \n for newlines)</param>
        /// <param name="width">Window width in pixels</param>
        /// <param name="height">Window height in pixels</param>
        /// <param name="linkText">Optional link text to display</param>
        /// <param name="linkUrl">Optional URL to open when link is clicked</param>
        public static void Show(Window owner, string[] arrmsg, double width, double height,
                                string linkText = null, string linkUrl = null)
        {
            var dialog = new MessageDialogWindow(arrmsg, width, height, linkText, linkUrl)
            {
                Owner = owner
            };
            dialog.ShowDialog();
        }
        public static void Show(Window owner, string msg, double width, double height,
                                string linkText = null, string linkUrl = null)
        {
            var dialog = new MessageDialogWindow([msg], width, height, linkText, linkUrl)
            {
                Owner = owner
            };
            dialog.ShowDialog();
        }
    }
}
