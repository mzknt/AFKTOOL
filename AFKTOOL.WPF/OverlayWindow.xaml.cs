using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using AFKTOOL.WPF.Services;

namespace AFKTOOL.WPF;

public partial class OverlayWindow : Window
{
    public OverlayWindow()
    {
        InitializeComponent();
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        style |= NativeMethods.WS_EX_TRANSPARENT |
                 NativeMethods.WS_EX_NOACTIVATE |
                 NativeMethods.WS_EX_TOOLWINDOW;
        NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(style));
    }

    public void PositionTopRight()
    {
        Left = SystemParameters.PrimaryScreenWidth - Width - 20;
        Top = 20;
    }

    public void SetStatus(string status, string big, string sub, Brush color)
    {
        StatusText.Text = status;
        StatusText.Foreground = color;
        StatusDot.Fill = color;
        BigTime.Text = big;
        SubText.Text = sub;
    }
}
