using System.IO;

namespace AFKTOOL.WPF.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly IntPtr _hwnd;
    private readonly int _callbackMessage;
    private NativeMethods.NOTIFYICONDATA _data;
    private IntPtr _icon;
    private bool _ownsIcon;
    private bool _visible;

    public TrayIconService(IntPtr hwnd, int callbackMessage, string tooltip)
    {
        _hwnd = hwnd;
        _callbackMessage = callbackMessage;
        _data = new NativeMethods.NOTIFYICONDATA
        {
            cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.NOTIFYICONDATA>(),
            hWnd = hwnd,
            uID = 1,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP,
            uCallbackMessage = callbackMessage,
            szTip = tooltip,
            szInfo = "",
            szInfoTitle = "",
        };
        _icon = LoadIcon();
        _data.hIcon = _icon;
    }

    public bool Show()
    {
        if (_visible)
        {
            return true;
        }
        _visible = NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_ADD, ref _data);
        return _visible;
    }

    public void Hide()
    {
        if (!_visible)
        {
            return;
        }
        NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_DELETE, ref _data);
        _visible = false;
    }

    public void UpdateTooltip(string tooltip)
    {
        _data.szTip = tooltip.Length > 120 ? tooltip[..120] : tooltip;
        _data.uFlags = NativeMethods.NIF_TIP;
        if (_visible)
        {
            NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_MODIFY, ref _data);
        }
        _data.uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP;
    }

    public void Dispose()
    {
        Hide();
        if (_ownsIcon && _icon != IntPtr.Zero)
        {
            NativeMethods.DestroyIcon(_icon);
        }
        _icon = IntPtr.Zero;
    }

    private IntPtr LoadIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                var result = NativeMethods.ExtractIconEx(path, 0, out var large, out var small, 1);
                if (result > 0)
                {
                    _ownsIcon = true;
                    if (small != IntPtr.Zero)
                    {
                        if (large != IntPtr.Zero)
                        {
                            NativeMethods.DestroyIcon(large);
                        }
                        return small;
                    }
                    return large;
                }
            }
        }
        catch
        {
            // fallback ниже
        }
        _ownsIcon = false;
        return NativeMethods.LoadIcon(IntPtr.Zero, (IntPtr)32512);
    }
}
