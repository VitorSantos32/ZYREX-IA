using Zyrex.Class;
using Zyrex.Theme;
using Class;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Color = System.Windows.Media.Color;

namespace Visuality
{
    public partial class FOV : Window
    {

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;

        private bool _isInitialized = false;

        public FOV()
        {
            InitializeComponent();

            DisplayManager.DisplayChanged += OnDisplayChanged;

            ThemeManager.ExcludeWindowFromBackground(this);

            PropertyChanger.ReceiveColor = UpdateFOVColor;
            PropertyChanger.ReceiveFOVSize = UpdateFOVSize;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            ClickThroughOverlay.MakeClickThrough(new WindowInteropHelper(this).Handle);

            if (!_isInitialized)
            {
                _isInitialized = true;
                ForceReposition();
            }
        }

        private void OnDisplayChanged(object? sender, DisplayChangedEventArgs e)
        {

            Application.Current.Dispatcher.Invoke(() =>
            {
                ForceReposition();
            });
        }

        public void ForceReposition()
        {
            try
            {

                var hwnd = _isInitialized ? new WindowInteropHelper(this).Handle : IntPtr.Zero;

                this.WindowState = WindowState.Normal;

                this.Left = DisplayManager.ScreenLeft / WinAPICaller.scalingFactorX;
                this.Top = DisplayManager.ScreenTop / WinAPICaller.scalingFactorY;
                this.Width = DisplayManager.ScreenWidth / WinAPICaller.scalingFactorX;
                this.Height = DisplayManager.ScreenHeight / WinAPICaller.scalingFactorY;

                if (hwnd != IntPtr.Zero)
                {
                    SetWindowPos(hwnd, IntPtr.Zero,
                        DisplayManager.ScreenLeft,
                        DisplayManager.ScreenTop,
                        DisplayManager.ScreenWidth,
                        DisplayManager.ScreenHeight,
                        SWP_NOZORDER | SWP_NOACTIVATE);
                }

                this.WindowState = WindowState.Maximized;

                var centerX = (DisplayManager.ScreenWidth / 2.0) / WinAPICaller.scalingFactorX;
                var centerY = (DisplayManager.ScreenHeight / 2.0) / WinAPICaller.scalingFactorY;

                FOVStrictEnclosure.Margin = new Thickness(
                    centerX - 320,
                    centerY - 320,
                    0, 0);

                this.UpdateLayout();

            }
            catch (Exception)
            {
            }
        }

        private void UpdateFOVColor(Color newColor)
        {
            var brush = new SolidColorBrush(newColor);
            Circle.Stroke = brush;
            RectangleShape.Stroke = brush;
        }

        public void UpdateFOVSize(double newdouble)
        {
            Circle.Width = Circle.Height = newdouble;
            RectangleShape.Width = RectangleShape.Height = newdouble;
        }

        protected override void OnClosed(EventArgs e)
        {
            DisplayManager.DisplayChanged -= OnDisplayChanged;
            base.OnClosed(e);
        }
    }
}