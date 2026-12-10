using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AFKTOOL.WPF.Models;
using AFKTOOL.WPF.Services;

namespace AFKTOOL.WPF.Controls;

public partial class KeyCaptureBox : UserControl
{
    public static readonly DependencyProperty KeysProperty = DependencyProperty.Register(
        nameof(Keys), typeof(string), typeof(KeyCaptureBox),
        new FrameworkPropertyMetadata("w", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnKeysChanged));

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly List<Key> _pressed = new();
    private bool _capturing;
    private string _error = "";

    public event EventHandler? KeysChanged;
    public event EventHandler? CaptureStarted;
    public event EventHandler? CaptureEnded;

    public KeyCaptureBox()
    {
        InitializeComponent();
        ThemeService.Changed += (_, _) => UpdateVisual();
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            FinishCapture();
        };
        UpdateVisual();
    }

    public string Keys
    {
        get => (string)GetValue(KeysProperty);
        set => SetValue(KeysProperty, value);
    }

    public void SetKeys(string keys) => Keys = keys;

    private static void OnKeysChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is KeyCaptureBox box)
        {
            box.UpdateVisual();
        }
    }

    private void Box_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        Box.Focus();
        StartCapture();
    }

    private void Box_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_capturing)
        {
            StartCapture();
        }
        e.Handled = true;

        if (e.Key == Key.Escape)
        {
            CancelCapture();
            return;
        }

        var name = KeyToName(e.Key);
        if (name is null)
        {
            _error = LocalizationService.Tr("Эта клавиша не поддерживается");
            UpdateVisual();
            return;
        }
        if (!_pressed.Contains(e.Key))
        {
            _pressed.Add(e.Key);
        }
        _error = "";
        _timer.Stop();
        UpdateVisual();
    }

    private void Box_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (!_capturing)
        {
            return;
        }
        e.Handled = true;
        _timer.Stop();
        _timer.Start();
    }

    private void Box_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!_capturing)
        {
            return;
        }
        if (_pressed.Count > 0)
        {
            FinishCapture();
        }
        else
        {
            CancelCapture();
        }
    }

    private void StartCapture()
    {
        _capturing = true;
        _pressed.Clear();
        _error = "";
        _timer.Stop();
        UpdateVisual();
        CaptureStarted?.Invoke(this, EventArgs.Empty);
    }

    private void FinishCapture()
    {
        if (!_capturing)
        {
            return;
        }
        if (_pressed.Count > 0)
        {
            var names = _pressed.Select(KeyToName).Where(n => n is not null)
                .Select(n => n!).Distinct().ToList();
            Keys = string.Join(",", names);
            KeysChanged?.Invoke(this, EventArgs.Empty);
        }
        _capturing = false;
        _pressed.Clear();
        _error = "";
        UpdateVisual();
        CaptureEnded?.Invoke(this, EventArgs.Empty);
    }

    private void CancelCapture()
    {
        _capturing = false;
        _pressed.Clear();
        _error = "";
        _timer.Stop();
        UpdateVisual();
        CaptureEnded?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateVisual()
    {
        if (DisplayText is null)
        {
            return;
        }

        var accent = (Brush)FindResource("AccentBrush");
        var border = (Brush)FindResource("BorderBrush");
        var err = (Brush)FindResource("ErrBrush");
        var text = (Brush)FindResource("TextBrush");
        var muted = (Brush)FindResource("MutedBrush");

        Box.BorderBrush = _error.Length > 0 ? err : _capturing ? accent : border;
        Box.BorderThickness = new Thickness(_capturing || _error.Length > 0 ? 1.5 : 1);

        if (_error.Length > 0)
        {
            DisplayText.Text = _error;
            DisplayText.Foreground = err;
            HintText.Text = LocalizationService.Tr("Esc — отмена");
        }
        else if (_capturing)
        {
            DisplayText.Text = _pressed.Count > 0
                ? string.Join(" + ", _pressed.Select(KeyToName).Where(n => n is not null)
                    .Select(n => ScanCodes.Label(n!)))
                : LocalizationService.Tr("Нажми клавиши…");
            DisplayText.Foreground = _pressed.Count > 0 ? text : muted;
            HintText.Text = LocalizationService.Tr("Esc — отмена");
        }
        else
        {
            var keys = PresetCatalog.ParseKeys(Keys);
            DisplayText.Text = keys.Count > 0
                ? string.Join(" + ", keys.Select(ScanCodes.Label))
                : LocalizationService.Tr("Нажми, чтобы задать клавиши");
            DisplayText.Foreground = keys.Count > 0 ? text : muted;
            HintText.Text = LocalizationService.Tr("изменить");
        }
    }

    private static string? KeyToName(Key key)
    {
        if (key is >= Key.A and <= Key.Z)
        {
            return key.ToString().ToLowerInvariant();
        }
        if (key is >= Key.D0 and <= Key.D9)
        {
            return ((int)key - (int)Key.D0).ToString();
        }
        if (key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return ((int)key - (int)Key.NumPad0).ToString();
        }
        return key switch
        {
            Key.Space => "space",
            Key.LeftShift or Key.RightShift => "shift",
            Key.LeftCtrl or Key.RightCtrl => "ctrl",
            Key.LeftAlt or Key.RightAlt => "alt",
            Key.Tab => "tab",
            Key.Enter => "enter",
            _ => null,
        };
    }
}
