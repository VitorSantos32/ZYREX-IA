using Zyrex.Class;
using Zyrex.Theme;
using Class;
using Other;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Visuality
{

    public partial class LGDownloader : Window
    {
        private const string CorrectHash = "33-DF-A8-5A-63-22-40-F8-73-F9-B8-E5-D9-8A-0C-A6";
        private const long CorrectFileSize = 41131424;

        private string FilePath = Path.Combine(Path.GetTempPath(), "lghub.exe");

        public LGDownloader()
        {
            InitializeComponent();

            UpdateThemeColors();

            ThemeManager.RegisterElement(this);
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object sender, System.Windows.Media.Color newColor)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateThemeColors();
            });
        }

        private void UpdateThemeColors()
        {

            ThemeGradientStop.Color = ThemeManager.ThemeColorDark;
        }

        #region Window Controls

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private double currentGradientAngle = 0;

        private void Main_Background_Gradient(object sender, MouseEventArgs e)
        {
            if (Dictionary.toggleState["Mouse Background Effect"])
            {
                var CurrentMousePos = WinAPICaller.GetCursorPosition();
                var translatedMousePos = PointFromScreen(new Point(CurrentMousePos.X, CurrentMousePos.Y));
                double targetAngle = Math.Atan2(translatedMousePos.Y - (MainBorder.ActualHeight * 0.5), translatedMousePos.X - (MainBorder.ActualWidth * 0.5)) * (180 / Math.PI);

                double angleDifference = (targetAngle - currentGradientAngle + 360) % 360;
                if (angleDifference > 180)
                {
                    angleDifference -= 360;
                }

                angleDifference = Math.Max(Math.Min(angleDifference, 1), -1);
                currentGradientAngle = (currentGradientAngle + angleDifference + 360) % 360;
                RotaryGradient.Angle = currentGradientAngle;
            }
        }

        #endregion Window Controls

        private bool CheckFileValidity()
        {
            using var md5 = MD5.Create();
            using var stream = File.OpenRead(FilePath);
            var currentHash = BitConverter.ToString(md5.ComputeHash(stream));
            var currentFileSize = new FileInfo(FilePath).Length;

            return currentHash == CorrectHash && currentFileSize == CorrectFileSize;
        }

        private async void DownloadFile(object sender, RoutedEventArgs e)
        {
            if (sender is not Button clickedButton)
                return;

            var url = clickedButton.Tag?.ToString();
            if (string.IsNullOrEmpty(url))
            {
                LogManager.Log(LogManager.LogLevel.Error, "No download host was provided for this button.", true);
                return;
            }

            try
            {
                LogManager.Log(LogManager.LogLevel.Info, "Attempting to download LG Hub.", true);

                using HttpClient httpClient = new();

                var response = await httpClient.GetAsync(new Uri(url));
                if (!response.IsSuccessStatusCode)
                {
                    LogManager.Log(LogManager.LogLevel.Error, "Failed to download LG Hub, please try a different host.", true);
                    return;
                }

                var content = await response.Content.ReadAsByteArrayAsync();
                await File.WriteAllBytesAsync(FilePath, content);

                LogManager.Log(LogManager.LogLevel.Info, "LG Hub has downloaded, attempting to verify legitimacy of the file.", true);

                if (CheckFileValidity())
                {
                    LogManager.Log(LogManager.LogLevel.Info, "File is verified, attempting to launch LG Hub installer.", true);
                    LogManager.Log(LogManager.LogLevel.Warning, "When LG Hub is installed, please make sure \"Automatic Updates\" is disabled for long term usage.", true, 20000);
                    Process.Start(new ProcessStartInfo
                    {
                        WindowStyle = ProcessWindowStyle.Hidden,
                        FileName = "cmd.exe",
                        Arguments = "/C start lghub.exe",
                        WorkingDirectory = Path.GetTempPath()
                    });
                    Close();
                }
                else
                {
                    LogManager.Log(LogManager.LogLevel.Error, "File is improper, please try a different host.", true);
                }
            }
            catch (Exception ex)
            {
                LogManager.Log(LogManager.LogLevel.Error, $"Error while downloading LG Hub: {ex.Message}", true);
            }
        }

        protected override void OnClosed(EventArgs e)
        {

            ThemeManager.ThemeChanged -= OnThemeChanged;
            ThemeManager.UnregisterElement(this);
            base.OnClosed(e);
        }
    }
}