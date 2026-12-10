using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Shapes;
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

    public void SetStatus(string status, string big, string sub, string brushKey)
    {
        StatusText.Text = status;
        StatusText.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        StatusDot.SetResourceReference(Shape.FillProperty, brushKey);
        BigTime.Text = big;
        SubText.Text = sub;
    }
}
