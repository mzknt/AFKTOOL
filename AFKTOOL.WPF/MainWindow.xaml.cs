using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using AFKTOOL.WPF.Controls;
using AFKTOOL.WPF.Dialogs;
using AFKTOOL.WPF.Models;
using AFKTOOL.WPF.Services;

namespace AFKTOOL.WPF;

public partial class MainWindow : Window
{
    private const int HotkeyToggleId = 0xAF01;
    private const int HotkeyPauseId = 0xAF02;
    private const int HotkeyPanicId = 0xAF03;
    private const int HotkeyOverlayId = 0xAF04;
    private const double Inf = double.PositiveInfinity;

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly DispatcherTimer _autosaveTimer = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private readonly DispatcherTimer _toastTimer = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private Settings _settings = new();
    private List<PresetItem> _presets = new();
    private HwndSource? _source;
    private IntPtr _hwnd;
    private readonly Dictionary<int, HotkeySpec> _registeredHotkeys = new();
    private TrayIconService? _trayIcon;
    private OverlayWindow? _overlay;
    private bool _exiting;
    private bool _trayMenuOpen;
    private double _lastOverlayToggle;
    private string _statusBrushKey = "MutedBrush";

    private bool _running;
    private bool _paused;
    private bool _oneshot;
    private bool _compact;
    private bool _loading;
    private bool _dirty;
    private double _oneshotStarted;

    private readonly TaskState _kb = new("Клавиатура");
    private readonly TaskState _mouse = new("Мышь");
    private List<string>[] _phases = { new() };
    private List<string> _curKeys = new();
    private MouseConfig _mouseCfg = new();
    private bool _together;
    private double _mouseDelay;
    private double _mouseT0;
    private int _mx;
    private int _my;
    private string? _btnDown;

    private string _session = "off";
    private double _focusAt;
    private int _focusTries;
    private IntPtr _targetHwnd;
    private IntPtr _prevFg;
    private bool _wasMin;

    private double _normalWidth = 860;
    private double _normalHeight = 720;
    private bool _startMinimized;

    private double Now => _clock.Elapsed.TotalSeconds;

    public MainWindow()
    {
        InitializeComponent();

        _settings = SettingsStore.Load();
        _startMinimized = _settings.StartMinimized &&
            Environment.GetCommandLineArgs().Any(a =>
                a.Equals(AutostartService.AutostartArgument, StringComparison.OrdinalIgnoreCase));
        if (AutostartService.IsEnabled())
        {
            AutostartService.SetEnabled(true);
        }
        LocalizationService.SetLanguage(_settings.Language);
        ApplySettingsToUi();
        AttachEvents();
        RefreshWindows();
        UpdatePresets();
        UpdateAdminBar();
        LocalizationService.Apply(this);
        ThemeService.Changed += Theme_Changed;

        _timer.Tick += Timer_Tick;
        _autosaveTimer.Tick += (_, _) =>
        {
            if (_dirty && !_loading)
            {
                SaveSettings();
            }
        };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            InfoText.Text = "";
        };
        _timer.Start();
        _autosaveTimer.Start();
    }

    // ---------------- Загрузка и сохранение ----------------

    private void ApplySettingsToUi()
    {
        _loading = true;
        try
        {
            UseKeysSwitch.IsChecked = _settings.UseKeys;
            UseMouseSwitch.IsChecked = _settings.UseMouse;
            BackSwitch.IsChecked = _settings.Back;
            TargetSwitch.IsChecked = _settings.Target;
            ReturnSwitch.IsChecked = _settings.Return;
            KeepAwakeSwitch.IsChecked = _settings.KeepAwake;
            AlwaysOnTopSwitch.IsChecked = _settings.AlwaysOnTop;
            ImmediateSwitch.IsChecked = _settings.Immediate;
            AutoStopSwitch.IsChecked = _settings.AutoStop;

            KeyCapture.Keys = _settings.Keys;
            IntervalBox.Value = _settings.Interval;
            HoldBox.Value = _settings.Hold;
            AmplitudeBox.Value = _settings.MouseAmp;
            MouseIntervalBox.Value = _settings.MouseInterval;
            MouseHoldBox.Value = _settings.MouseHold;
            DelayBox.Value = _settings.MouseDelay;

            MoveSegment.SetOptions(new[]
            {
                new SegmentOption("none", LocalizationService.Tr("Нет")),
                new SegmentOption("horizontal", LocalizationService.Tr("Влево-вправо")),
                new SegmentOption("vertical", LocalizationService.Tr("Вверх-вниз")),
                new SegmentOption("circle", LocalizationService.Tr("Круг")),
            }, _settings.MouseMove);

            ButtonSegment.SetOptions(new[]
            {
                new SegmentOption("none", LocalizationService.Tr("Нет")),
                new SegmentOption("left", LocalizationService.Tr("Левая")),
                new SegmentOption("right", LocalizationService.Tr("Правая")),
                new SegmentOption("middle", LocalizationService.Tr("Средняя")),
            }, _settings.MouseButton);

            ButtonModeSegment.SetOptions(new[]
            {
                new SegmentOption("hold", LocalizationService.Tr("Зажать")),
                new SegmentOption("click", LocalizationService.Tr("Клик")),
            }, _settings.MouseBtnMode);

            CoordSegment.SetOptions(new[]
            {
                new SegmentOption("independent", LocalizationService.Tr("Независимо")),
                new SegmentOption("together", LocalizationService.Tr("Вместе")),
            }, _settings.Coord);

            var spec = HotkeySpec.Parse(_settings.Hotkey);
            HotkeyValueText.Text = spec?.Pretty() ?? LocalizationService.Tr("не задана");
            InfoText.Text = "";
        }
        finally
        {
            _loading = false;
        }
        ApplyTopmost();
    }

    private void AttachEvents()
    {
        UseKeysSwitch.CheckedChanged += MarkDirty;
        UseMouseSwitch.CheckedChanged += MarkDirty;
        BackSwitch.CheckedChanged += MarkDirty;
        TargetSwitch.CheckedChanged += MarkDirty;
        ReturnSwitch.CheckedChanged += MarkDirty;
        KeepAwakeSwitch.CheckedChanged += MarkDirty;
        ImmediateSwitch.CheckedChanged += MarkDirty;
        AutoStopSwitch.CheckedChanged += MarkDirty;
        AlwaysOnTopSwitch.CheckedChanged += (_, _) =>
        {
            ApplyTopmost();
            MarkDirty(this, EventArgs.Empty);
        };

        KeyCapture.KeysChanged += MarkDirty;
        KeyCapture.CaptureStarted += (_, _) => UnregisterHotkeys();
        KeyCapture.CaptureEnded += (_, _) => RegisterHotkeys();
        IntervalBox.ValueChanged += MarkDirty;
        HoldBox.ValueChanged += MarkDirty;
        AmplitudeBox.ValueChanged += MarkDirty;
        MouseIntervalBox.ValueChanged += MarkDirty;
        MouseHoldBox.ValueChanged += MarkDirty;
        DelayBox.ValueChanged += MarkDirty;

        MoveSegment.SelectionChanged += MarkDirty;
        ButtonSegment.SelectionChanged += MarkDirty;
        ButtonModeSegment.SelectionChanged += MarkDirty;
        CoordSegment.SelectionChanged += MarkDirty;
        WindowCombo.SelectionChanged += (_, _) => MarkDirty(this, EventArgs.Empty);
    }

    private void MarkDirty(object? sender, EventArgs e)
    {
        if (!_loading)
        {
            _dirty = true;
        }
    }

    private void SaveSettings()
    {
        if (_loading)
        {
            return;
        }
        _settings.Keys = KeyCapture.Keys;
        _settings.Interval = IntervalBox.Value;
        _settings.Hold = HoldBox.Value;
        _settings.Back = BackSwitch.IsChecked == true;
        _settings.UseKeys = UseKeysSwitch.IsChecked == true;
        _settings.UseMouse = UseMouseSwitch.IsChecked == true;
        _settings.MouseMove = MoveSegment.SelectedValue;
        _settings.MouseAmp = AmplitudeBox.Value;
        _settings.MouseButton = ButtonSegment.SelectedValue;
        _settings.MouseBtnMode = ButtonModeSegment.SelectedValue;
        _settings.MouseInterval = MouseIntervalBox.Value;
        _settings.MouseHold = MouseHoldBox.Value;
        _settings.Coord = CoordSegment.SelectedValue;
        _settings.MouseDelay = DelayBox.Value;
        _settings.Target = TargetSwitch.IsChecked == true;
        _settings.Title = CurrentTitle;
        _settings.Return = ReturnSwitch.IsChecked == true;
        _settings.KeepAwake = KeepAwakeSwitch.IsChecked == true;
        _settings.AlwaysOnTop = AlwaysOnTopSwitch.IsChecked == true;
        _settings.Immediate = ImmediateSwitch.IsChecked == true;
        _settings.AutoStop = AutoStopSwitch.IsChecked == true;
        _settings.Mini = _compact;
        _settings.Language = LocalizationService.CurrentLanguage;
        _settings.Autostart = AutostartService.IsEnabled();
        SettingsStore.Save(_settings);
        _dirty = false;
    }

    // ---------------- Окно ----------------

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(WndProc);
        _trayIcon = new TrayIconService(_hwnd, NativeMethods.WM_TRAYICON, "AFKTOOL");
        _trayIcon.Show();
        RegisterHotkeys();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_settings.Mini)
        {
            SetCompact(true);
        }
        ApplyOverlayVisibility();
        if (_startMinimized)
        {
            HideToTray();
        }
        else
        {
            Activate();
        }
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_exiting)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }
        SaveSettings();
        if (_running)
        {
            Stop(true);
        }
        else
        {
            ReleaseAll();
        }
        UnregisterHotkeys();
        _trayIcon?.Dispose();
        _trayIcon = null;
        _overlay?.Close();
        _overlay = null;
        NativeMethods.KeepAwake(false);
        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        // окно не перехватывает клавиши — они нужны игре
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            switch (wParam.ToInt32())
            {
                case HotkeyToggleId:
                    Toggle();
                    break;
                case HotkeyPauseId:
                    if (_running)
                    {
                        if (_paused) Resume();
                        else Pause();
                    }
                    break;
                case HotkeyPanicId:
                    PanicStop();
                    break;
                case HotkeyOverlayId:
                    ToggleOverlay();
                    break;
            }
            handled = true;
        }
        else if (msg == NativeMethods.WM_TRAYICON)
        {
            var mouseMessage = lParam.ToInt32() & 0xFFFF;
            if (mouseMessage == NativeMethods.WM_LBUTTONDBLCLK)
            {
                ShowFromTray();
                handled = true;
            }
            else if (mouseMessage == NativeMethods.WM_RBUTTONUP ||
                     mouseMessage == NativeMethods.WM_CONTEXTMENU)
            {
                ShowTrayMenu();
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void PanicStop()
    {
        if (_running)
        {
            Stop();
        }
        else
        {
            ReleaseAll();
        }
        ShowInfo("Паник-стоп: все клавиши отпущены", "WarnBrush", 4);
    }

    private void CompactButton_Click(object sender, RoutedEventArgs e)
    {
        SetCompact(!_compact);
        SaveSettings();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e) => ShowSettings();

    private void ShowSettings()
    {
        ShowFromTray();
        var dialog = new SettingsDialog(_settings, OnSettingsChanged, OnSettingsImported) { Owner = this };
        UnregisterHotkeys();
        try
        {
            dialog.ShowDialog();
        }
        finally
        {
            RegisterHotkeys();
        }
    }

    private void OnSettingsChanged()
    {
        ThemeService.Apply(_settings.Theme);
        SaveSettings();
        LocalizationService.Apply(this);
        UpdatePresets();
        ApplyOverlayVisibility();
        UpdateOverlayFromUi();
    }

    private void OnSettingsImported(Settings imported)
    {
        _settings = imported;
        ThemeService.Apply(_settings.Theme);
        LocalizationService.SetLanguage(_settings.Language);
        ApplySettingsToUi();
        if (_settings.Mini != _compact)
        {
            SetCompact(_settings.Mini);
        }
        RefreshWindows();
        UpdatePresets();
        ApplyTopmost();
        ApplyOverlayVisibility();
        UpdateOverlayFromUi();
        if (_settings.Autostart != AutostartService.IsEnabled())
        {
            AutostartService.SetEnabled(_settings.Autostart);
        }
        SaveSettings();
        LocalizationService.Apply(this);
        ShowInfo("Настройки импортированы", "RunBrush", 4);
    }

    private void SetCompact(bool compact)
    {
        if (compact && !_compact)
        {
            _normalWidth = Width;
            _normalHeight = Height;
        }
        _compact = compact;
        RightPanel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        PresetsPanel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        Width = compact ? 380 : _normalWidth;
        Height = compact ? 390 : _normalHeight;
        Topmost = compact || AlwaysOnTopSwitch.IsChecked == true;
        CompactButton.Content = LocalizationService.Tr(compact ? "Развернуть" : "Компактно");
        TaglineText.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        _settings.Mini = compact;
        UpdateAdminBar();
    }

    private void ApplyTopmost()
    {
        Topmost = _compact || AlwaysOnTopSwitch.IsChecked == true;
    }

    private void Theme_Changed(object? sender, EventArgs e)
    {
        StartButton.Style = (Style)FindResource(_running ? "StopButton" : "AccentButton");
    }

    private void UpdateAdminBar()
    {
        AdminBar.Visibility = !_compact && !AdminService.IsAdmin()
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void HideToTray()
    {
        SaveSettings();
        Hide();
        ShowInTaskbar = false;
    }

    private void ShowFromTray()
    {
        if (!IsVisible)
        {
            Show();
        }
        ShowInTaskbar = true;
        WindowState = WindowState.Normal;
        ApplyTopmost();
        Activate();
    }

    private void ExitApplication()
    {
        _exiting = true;
        Application.Current.Shutdown();
    }

    private void ShowTrayMenu()
    {
        var menu = new ContextMenu
        {
            Style = (Style)FindResource("DarkContextMenu"),
            Placement = PlacementMode.MousePoint,
            StaysOpen = false,
        };

        MenuItem Item(string header, Action action, bool enabled = true)
        {
            var item = new MenuItem
            {
                Header = header,
                Style = (Style)FindResource("DarkMenuItem"),
                IsEnabled = enabled,
            };
            item.Click += (_, _) => action();
            return item;
        }

        menu.Items.Add(Item(LocalizationService.Tr("Показать"), ShowFromTray));
        menu.Items.Add(Item(LocalizationService.Tr(_running ? "Стоп" : "Старт"), Toggle));
        menu.Items.Add(Item(LocalizationService.Tr(_paused ? "Продолжить" : "Пауза"), () =>
        {
            if (!_running)
            {
                return;
            }
            if (_paused) Resume();
            else Pause();
        }, _running));
        menu.Items.Add(Item(LocalizationService.Tr("Настройки"), ShowSettings));
        menu.Items.Add(Item(LocalizationService.Tr("Выход"), ExitApplication));
        _trayMenuOpen = true;
        menu.Closed += (_, _) => _trayMenuOpen = false;
        menu.IsOpen = true;
    }

    private void ApplyOverlayVisibility()
    {
        if (_settings.OverlayEnabled)
        {
            if (_overlay is null)
            {
                _overlay = new OverlayWindow();
                _overlay.PositionTopRight();
            }
            if (!_overlay.IsVisible)
            {
                _overlay.Show();
            }
            UpdateOverlayFromUi();
        }
        else
        {
            _overlay?.Hide();
        }
    }

    private void ToggleOverlay()
    {
        var now = Now;
        if (now - _lastOverlayToggle < 0.45)
        {
            return;
        }
        _lastOverlayToggle = now;
        _settings.OverlayEnabled = !_settings.OverlayEnabled;
        ApplyOverlayVisibility();
        SaveSettings();
        ShowInfo(_settings.OverlayEnabled ? "Оверлей включён" : "Оверлей выключен", "MutedBrush", 3);
    }

    private void UpdateOverlayFromUi()
    {
        _overlay?.SetStatus(StatusText.Text, BigTime.Text, SubTime.Text, _statusBrushKey);
    }

    private void RestartAsAdmin_Click(object sender, RoutedEventArgs e)
    {
        SaveSettings();
        UnregisterHotkeys();
        if (AdminService.RelaunchAsAdmin())
        {
            ExitApplication();
        }
        else
        {
            RegisterHotkeys();
            ShowInfo("Не удалось перезапустить от администратора", "ErrBrush", 5);
        }
    }

    // ---------------- Горячая клавиша ----------------

    private void HotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        UnregisterHotkeys();
        var dialog = new HotkeyDialog { Owner = this };
        var ok = dialog.ShowDialog() == true;
        if (ok && dialog.Result is not null)
        {
            _settings.Hotkey = dialog.Result.ToStorage();
            HotkeyValueText.Text = dialog.Result.Pretty();
            RegisterHotkeys();
            SaveSettings();
            ShowInfo(LocalizationService.TrFormat("Горячая клавиша: {0}", dialog.Result.Pretty()), "MutedBrush", 3);
        }
        else
        {
            RegisterHotkeys();
        }
    }

    private void RegisterHotkeys()
    {
        UnregisterHotkeys();
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        var failures = new List<string>();

        void Register(int id, string text, string label)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }
            var spec = HotkeySpec.Parse(text);
            if (spec is null)
            {
                failures.Add(label);
                return;
            }
            if (!NativeMethods.RegisterHotKey(_hwnd, id,
                    spec.Modifiers | NativeMethods.MOD_NOREPEAT, spec.VirtualKey))
            {
                failures.Add(label);
                return;
            }
            _registeredHotkeys[id] = spec;
        }

        Register(HotkeyToggleId, _settings.Hotkey, LocalizationService.Tr("Старт / стоп"));
        Register(HotkeyPauseId, _settings.PauseHotkey, LocalizationService.Tr("Пауза"));
        Register(HotkeyPanicId, _settings.PanicHotkey, LocalizationService.Tr("Паник-стоп"));
        Register(HotkeyOverlayId, _settings.OverlayHotkey, LocalizationService.Tr("Оверлей"));

        if (_registeredHotkeys.TryGetValue(HotkeyToggleId, out var toggle))
        {
            HotkeyValueText.Text = toggle.Pretty();
        }

        if (failures.Count > 0)
        {
            ShowInfo(LocalizationService.TrFormat("Не удалось зарегистрировать: {0}",
                string.Join(", ", failures)), "ErrBrush", 6);
        }
    }

    private void UnregisterHotkeys()
    {
        if (_hwnd != IntPtr.Zero)
        {
            foreach (var id in _registeredHotkeys.Keys)
            {
                NativeMethods.UnregisterHotKey(_hwnd, id);
            }
        }
        _registeredHotkeys.Clear();
    }

    // ---------------- Пресеты ----------------

    private void UpdatePresets()
    {
        _presets = PresetCatalog.CreateItems(_settings);
        PresetsItems.ItemsSource = null;
        PresetsItems.ItemsSource = _presets;
    }

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PresetItem preset })
        {
            ApplyPreset(preset);
        }
    }

    private void PresetDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_running || sender is not Button { Tag: PresetItem preset })
        {
            return;
        }
        var message = preset.IsBuiltin
            ? LocalizationService.TrFormat("Удалить встроенный пресет «{0}»?\nЕго можно вернуть кнопкой ↺.", preset.Name)
            : LocalizationService.TrFormat("Удалить пресет «{0}»?", preset.Name);
        if (!AskModal("Удалить пресет", message))
        {
            return;
        }
        if (preset.IsBuiltin)
        {
            if (!_settings.DeletedPresets.Contains(preset.Name, StringComparer.OrdinalIgnoreCase))
            {
                _settings.DeletedPresets.Add(preset.Name);
            }
        }
        else
        {
            _settings.CustomPresets.RemoveAll(p =>
                p.Name.Equals(preset.Name, StringComparison.OrdinalIgnoreCase));
        }
        SaveSettings();
        UpdatePresets();
        ShowInfo(LocalizationService.TrFormat("Пресет «{0}» удалён", preset.Name), "MutedBrush", 3);
    }

    private void RestorePresets_Click(object sender, RoutedEventArgs e)
    {
        if (_running)
        {
            return;
        }
        if (_settings.DeletedPresets.Count == 0)
        {
            ShowInfo("Все встроенные пресеты на месте", "MutedBrush", 3);
            return;
        }
        if (!AskModal("Вернуть пресеты", "Вернуть все удалённые встроенные пресеты?"))
        {
            return;
        }
        _settings.DeletedPresets.Clear();
        SaveSettings();
        UpdatePresets();
        ShowInfo("Встроенные пресеты возвращены", "RunBrush", 3);
    }

    private void AddPreset_Click(object sender, RoutedEventArgs e)
    {
        if (_running)
        {
            return;
        }
        var dialog = new PresetDialog { Owner = this };
        UnregisterHotkeys();
        bool? result;
        try
        {
            result = dialog.ShowDialog();
        }
        finally
        {
            RegisterHotkeys();
        }
        if (result != true)
        {
            return;
        }
        var name = dialog.PresetName;
        if (PresetCatalog.Builtins.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            InfoModal("Пресет", "Это имя зарезервировано встроенным пресетом.");
            return;
        }
        var values = GetCurrentPresetValues();
        var existing = _settings.CustomPresets.FirstOrDefault(p =>
            p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            if (!AskModal("Пресет", LocalizationService.TrFormat("Пресет «{0}» уже есть. Заменить?", name)))
            {
                return;
            }
            existing.Values = values;
        }
        else
        {
            _settings.CustomPresets.Add(new CustomPresetData { Name = name, Values = values });
        }
        SaveSettings();
        UpdatePresets();
        Dispatcher.BeginInvoke(new Action(() => PresetsScroll.ScrollToEnd()));
        ShowInfo(LocalizationService.TrFormat("Пресет «{0}» сохранён", name), "RunBrush", 3);
    }

    private Dictionary<string, JsonElement> GetCurrentPresetValues()
    {
        return new Dictionary<string, JsonElement>
        {
            ["use_keys"] = PresetCatalog.ToJson(UseKeysSwitch.IsChecked == true),
            ["keys"] = PresetCatalog.ToJson(KeyCapture.Keys),
            ["interval"] = PresetCatalog.ToJson(IntervalBox.Value),
            ["hold"] = PresetCatalog.ToJson(HoldBox.Value),
            ["back"] = PresetCatalog.ToJson(BackSwitch.IsChecked == true),
            ["use_mouse"] = PresetCatalog.ToJson(UseMouseSwitch.IsChecked == true),
            ["mouse_move"] = PresetCatalog.ToJson(MoveSegment.SelectedValue),
            ["mouse_amp"] = PresetCatalog.ToJson(AmplitudeBox.Value),
            ["mouse_button"] = PresetCatalog.ToJson(ButtonSegment.SelectedValue),
            ["mouse_btn_mode"] = PresetCatalog.ToJson(ButtonModeSegment.SelectedValue),
            ["mouse_interval"] = PresetCatalog.ToJson(MouseIntervalBox.Value),
            ["mouse_hold"] = PresetCatalog.ToJson(MouseHoldBox.Value),
            ["coord"] = PresetCatalog.ToJson(CoordSegment.SelectedValue),
            ["mouse_delay"] = PresetCatalog.ToJson(DelayBox.Value),
            ["target"] = PresetCatalog.ToJson(TargetSwitch.IsChecked == true),
            ["title"] = PresetCatalog.ToJson(CurrentTitle),
            ["return"] = PresetCatalog.ToJson(ReturnSwitch.IsChecked == true),
        };
    }

    private void ApplyPreset(PresetItem preset)
    {
        if (_running)
        {
            ShowInfo("Сначала останови программу", "WarnBrush", 3);
            return;
        }
        _loading = true;
        try
        {
            foreach (var (key, value) in preset.Values)
            {
                switch (key)
                {
                    case "use_keys":
                        UseKeysSwitch.IsChecked = PresetCatalog.AsBool(value, true);
                        break;
                    case "use_mouse":
                        UseMouseSwitch.IsChecked = PresetCatalog.AsBool(value, false);
                        break;
                    case "back":
                        BackSwitch.IsChecked = PresetCatalog.AsBool(value, true);
                        break;
                    case "target":
                        TargetSwitch.IsChecked = PresetCatalog.AsBool(value, false);
                        break;
                    case "return":
                        ReturnSwitch.IsChecked = PresetCatalog.AsBool(value, true);
                        break;
                    case "keys":
                        KeyCapture.Keys = PresetCatalog.AsString(value, "w");
                        break;
                    case "interval":
                        IntervalBox.Value = PresetCatalog.AsString(value, "5");
                        break;
                    case "hold":
                        HoldBox.Value = PresetCatalog.AsString(value, "3");
                        break;
                    case "mouse_amp":
                        AmplitudeBox.Value = PresetCatalog.AsString(value, "120");
                        break;
                    case "mouse_interval":
                        MouseIntervalBox.Value = PresetCatalog.AsString(value, "5");
                        break;
                    case "mouse_hold":
                        MouseHoldBox.Value = PresetCatalog.AsString(value, "3");
                        break;
                    case "mouse_delay":
                        DelayBox.Value = PresetCatalog.AsString(value, "0");
                        break;
                    case "mouse_move":
                        MoveSegment.SetSelected(PresetCatalog.AsString(value, "horizontal"), false);
                        break;
                    case "mouse_button":
                        ButtonSegment.SetSelected(PresetCatalog.AsString(value, "none"), false);
                        break;
                    case "mouse_btn_mode":
                        ButtonModeSegment.SetSelected(PresetCatalog.AsString(value, "hold"), false);
                        break;
                    case "coord":
                        CoordSegment.SetSelected(PresetCatalog.AsString(value, "independent"), false);
                        break;
                    case "title":
                        SetComboTitle(PresetCatalog.AsString(value, ""));
                        break;
                }
            }
        }
        finally
        {
            _loading = false;
        }
        SaveSettings();
        ShowInfo(LocalizationService.TrFormat("Пресет «{0}» применён", preset.Name), "RunBrush", 3);
    }

    // ---------------- Окна Windows ----------------

    private string CurrentTitle => WindowCombo.SelectedItem as string ?? WindowCombo.Text ?? "";

    private void RefreshWindows_Click(object sender, RoutedEventArgs e) => RefreshWindows();

    private void RefreshWindows()
    {
        var current = CurrentTitle;
        if (string.IsNullOrWhiteSpace(current))
        {
            current = _settings.Title;
        }
        var titles = NativeMethods.ListWindows()
            .Select(w => w.Title)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(t => t, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        if (!string.IsNullOrWhiteSpace(current) &&
            !titles.Contains(current, StringComparer.OrdinalIgnoreCase))
        {
            titles.Insert(0, current);
        }

        _loading = true;
        try
        {
            WindowCombo.ItemsSource = titles;
            WindowCombo.SelectedItem = string.IsNullOrWhiteSpace(current) ? null : current;
        }
        finally
        {
            _loading = false;
        }
    }

    private void SetComboTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            WindowCombo.SelectedIndex = -1;
            return;
        }
        var items = (WindowCombo.ItemsSource as IEnumerable<string>)?.ToList() ?? new List<string>();
        if (!items.Contains(title, StringComparer.OrdinalIgnoreCase))
        {
            items.Insert(0, title);
            WindowCombo.ItemsSource = items;
        }
        WindowCombo.SelectedItem = title;
    }

    private async void GrabActiveWindow_Click(object sender, RoutedEventArgs e)
    {
        ShowInfo("Переключись на игру — запомню окно через 3 секунды", "FocusBrush", 4);
        await Task.Delay(3000);
        var title = NativeMethods.ForegroundTitle();
        if (string.IsNullOrWhiteSpace(title) || title == NativeMethods.AppTitle)
        {
            ShowInfo("Не удалось определить окно. Попробуй ещё раз.", "WarnBrush", 5);
            return;
        }
        SetComboTitle(title);
        TargetSwitch.IsChecked = true;
        SaveSettings();
        ShowInfo(LocalizationService.TrFormat("Окно: {0}", title), "RunBrush", 4);
    }

    // ---------------- Настройки и запуск ----------------

    private double Number(NumberBox box, string name, bool allowZero = false)
    {
        if (!double.TryParse(box.Value.Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"{name}: нужно число");
        }
        if (value < 0 || (value == 0 && !allowZero))
        {
            throw new FormatException($"{name}: значение должно быть больше 0");
        }
        return value;
    }

    private bool ReadSettings()
    {
        try
        {
            var useKeys = UseKeysSwitch.IsChecked == true;
            var useMouse = UseMouseSwitch.IsChecked == true;
            if (!useKeys && !useMouse)
            {
                throw new FormatException("включи клавиатуру и/или мышь");
            }

            var together = CoordSegment.SelectedValue == "together" && useKeys && useMouse;

            var keys = new List<string>();
            var kbInterval = 300.0;
            var kbHold = 3.0;
            if (useKeys)
            {
                keys = PresetCatalog.ParseKeys(KeyCapture.Keys);
                if (keys.Count == 0)
                {
                    throw new FormatException("не указаны клавиши");
                }
                var unknown = keys.FirstOrDefault(k => !ScanCodes.Map.ContainsKey(k));
                if (unknown is not null)
                {
                    throw new FormatException($"неизвестная клавиша «{unknown}»");
                }
                kbInterval = Number(IntervalBox, "клавиатура: интервал") * 60;
                kbHold = Number(HoldBox, "клавиатура: удержание");
            }

            var move = MoveSegment.SelectedValue;
            var button = ButtonSegment.SelectedValue;
            var cfg = new MouseConfig
            {
                Move = move == "none" ? null : move,
                Amp = 0,
                Button = button == "none" ? null : button,
                Mode = ButtonModeSegment.SelectedValue,
            };
            var mouseInterval = 300.0;
            var mouseHold = 3.0;
            var delay = 0.0;
            if (useMouse)
            {
                if (cfg.Move is null && cfg.Button is null)
                {
                    throw new FormatException("на вкладке «Мышь» выбери движение или кнопку");
                }
                if (cfg.Move is not null)
                {
                    cfg.Amp = Number(AmplitudeBox, "мышь: размах");
                }
                mouseHold = Number(MouseHoldBox, "мышь: удержание");
                if (together)
                {
                    delay = Number(DelayBox, "задержка мыши", true);
                }
                else
                {
                    mouseInterval = Number(MouseIntervalBox, "мышь: интервал") * 60;
                }
            }

            if (TargetSwitch.IsChecked == true && string.IsNullOrWhiteSpace(CurrentTitle))
            {
                throw new FormatException("укажи окно игры или выключи привязку");
            }

            _kb.Enabled = useKeys;
            _kb.Interval = kbInterval;
            _kb.Hold = kbHold;
            _mouse.Enabled = useMouse;
            _mouse.Interval = mouseInterval;
            _mouse.Hold = mouseHold;
            _mouseCfg = cfg;
            _together = together;
            _mouseDelay = delay;

            var phases = new List<List<string>> { keys };
            if (useKeys && BackSwitch.IsChecked == true)
            {
                var back = keys.Select(k => ScanCodes.Opposite.TryGetValue(k, out var opposite) ? opposite : k).ToList();
                if (!back.SequenceEqual(keys))
                {
                    phases.Add(back);
                }
            }
            _phases = phases.ToArray();
            return true;
        }
        catch (FormatException ex)
        {
            var message = ex.Message;
            ShowInfo($"{LocalizationService.Tr("Ошибка")}: {LocalizationService.Tr(message)}", "ErrBrush", 7);
            if (message.Contains("клавиат", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("клавиш", StringComparison.OrdinalIgnoreCase))
            {
                MainTabs.SelectedIndex = 0;
            }
            else if (message.Contains("мышь", StringComparison.OrdinalIgnoreCase))
            {
                MainTabs.SelectedIndex = 1;
            }
            else if (message.Contains("окно", StringComparison.OrdinalIgnoreCase))
            {
                MainTabs.SelectedIndex = 2;
            }
            return false;
        }
    }

    private bool TargetEnabled => TargetSwitch.IsChecked == true && !string.IsNullOrWhiteSpace(CurrentTitle);

    private void StartButton_Click(object sender, RoutedEventArgs e) => Toggle();

    private void TestButton_Click(object sender, RoutedEventArgs e)
    {
        if (_running)
        {
            ShowInfo("Сначала останови текущий запуск", "WarnBrush", 3);
            return;
        }
        Start(3, true);
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_running)
        {
            return;
        }
        if (!_paused)
        {
            Pause();
        }
        else
        {
            Resume();
        }
    }

    private void Toggle()
    {
        if (_running)
        {
            Stop();
        }
        else
        {
            Start();
        }
    }

    private bool Start(double? delay = null, bool oneshot = false)
    {
        if (!ReadSettings())
        {
            return false;
        }
        SaveSettings();
        var now = Now;

        var firstDelay = 0.0;
        var perInterval = false;
        if (delay is not null)
        {
            firstDelay = delay.Value;
        }
        else if (ImmediateSwitch.IsChecked != true)
        {
            perInterval = true;
        }
        else if (!TargetEnabled)
        {
            firstDelay = 3.0;
        }

        foreach (var task in new[] { _kb, _mouse })
        {
            task.State = "idle";
            task.Phase = 0;
            task.Done = 0;
            task.PauseLeft = 0;
            if (!task.Enabled)
            {
                task.NextAt = Inf;
            }
            else
            {
                task.NextAt = now + (perInterval ? task.Interval : firstDelay);
            }
        }
        if (_together)
        {
            _mouse.NextAt = Inf;
        }

        _session = "off";
        _running = true;
        _paused = false;
        _oneshot = oneshot;
        _oneshotStarted = now;
        if (KeepAwakeSwitch.IsChecked == true)
        {
            NativeMethods.KeepAwake(true);
        }

        StartButton.Content = LocalizationService.Tr("■  Остановить");
        StartButton.Style = (Style)FindResource("StopButton");
        TestButton.IsEnabled = false;
        PauseButton.IsEnabled = true;
        PauseButton.Content = LocalizationService.Tr("Пауза");
        SetInputsEnabled(false);
        Progress.Value = 0;

        if (oneshot)
        {
            ShowInfo("Тест: через 3 секунды…", "MutedBrush", 5);
        }
        else if (!TargetEnabled && !perInterval && Math.Abs(firstDelay - 3.0) < 0.001)
        {
            ShowInfo("Переключись в игру — первый цикл через 3 секунды", "MutedBrush", 5);
        }
        else if (!TargetEnabled && perInterval)
        {
            ShowInfo("Работает — первый цикл по расписанию", "MutedBrush", 5);
        }
        else
        {
            ShowInfo("", "MutedBrush", 0);
        }
        UpdateOverlayFromUi();
        return true;
    }

    private void Stop(bool silent = false)
    {
        ReleaseAll();
        foreach (var task in new[] { _kb, _mouse })
        {
            task.State = "idle";
            task.Phase = 0;
            task.PauseLeft = 0;
        }
        if (_targetHwnd != IntPtr.Zero)
        {
            FinishCycle();
        }
        _session = "off";
        _running = false;
        _paused = false;
        _oneshot = false;
        NativeMethods.KeepAwake(false);

        StartButton.Content = LocalizationService.Tr("▶  Запустить");
        StartButton.Style = (Style)FindResource("AccentButton");
        TestButton.IsEnabled = true;
        PauseButton.IsEnabled = false;
        PauseButton.Content = LocalizationService.Tr("Пауза");
        SetInputsEnabled(true);
        SetStatus("Готов к запуску", "MutedBrush");
        BigTime.Text = "00:00";
        SubTime.Text = LocalizationService.Tr("таймер не запущен");
        Progress.Value = 0;
        if (!silent)
        {
            InfoText.Text = "";
        }
        UpdateOverlayFromUi();
    }

    private void Pause()
    {
        _paused = true;
        ReleaseAll();
        var now = Now;
        foreach (var task in new[] { _kb, _mouse })
        {
            var wasActive = task.State != "idle";
            if (task.Enabled && wasActive)
            {
                task.PauseLeft = 0.5;
            }
            else if (task.Enabled && !double.IsPositiveInfinity(task.NextAt))
            {
                task.PauseLeft = Math.Max(0, task.NextAt - now);
            }
            else
            {
                task.PauseLeft = task.Interval;
            }
            task.State = "idle";
            task.Phase = 0;
        }
        if (_targetHwnd != IntPtr.Zero)
        {
            FinishCycle();
        }
        _session = "off";
        PauseButton.Content = LocalizationService.Tr("Продолжить");
        SetStatus("Пауза", "WarnBrush");
        BigTime.Text = "—";
        SubTime.Text = LocalizationService.Tr("таймеры остановлены");
        Progress.Value = 0;
        NativeMethods.KeepAwake(false);
        ShowInfo("Пауза — таймеры остановлены", "MutedBrush", 4);
        UpdateOverlayFromUi();
    }

    private void Resume()
    {
        _paused = false;
        var now = Now;
        foreach (var task in new[] { _kb, _mouse })
        {
            if (task.Enabled)
            {
                task.NextAt = now + Math.Max(0.5, task.PauseLeft > 0 ? task.PauseLeft : task.Interval);
                task.PauseLeft = 0;
            }
        }
        if (_together)
        {
            _mouse.NextAt = Inf;
        }
        PauseButton.Content = LocalizationService.Tr("Пауза");
        if (KeepAwakeSwitch.IsChecked == true)
        {
            NativeMethods.KeepAwake(true);
        }
        ShowInfo("Продолжаю", "RunBrush", 2.5);
        UpdateOverlayFromUi();
    }

    private void SetInputsEnabled(bool enabled)
    {
        KeyboardPanel.IsEnabled = enabled;
        MousePanel.IsEnabled = enabled;
        WindowPanel.IsEnabled = enabled;
        MorePanel.IsEnabled = enabled;
        PresetsPanel.IsEnabled = enabled;
        var opacity = enabled ? 1.0 : 0.65;
        KeyboardPanel.Opacity = opacity;
        MousePanel.Opacity = opacity;
        WindowPanel.Opacity = opacity;
        MorePanel.Opacity = opacity;
        PresetsPanel.Opacity = opacity;
    }

    private void ResetSettings_Click(object sender, RoutedEventArgs e)
    {
        if (!AskModal("Сброс", "Вернуть все настройки по умолчанию?\nПресеты не изменятся."))
        {
            return;
        }
        var custom = _settings.CustomPresets;
        var deleted = _settings.DeletedPresets;
        _settings = new Settings { CustomPresets = custom, DeletedPresets = deleted };
        ApplySettingsToUi();
        RefreshWindows();
        UpdatePresets();
        RegisterHotkeys();
        ApplyTopmost();
        SaveSettings();
        ShowInfo("Настройки сброшены", "MutedBrush", 3);
    }

    // ---------------- Движок ----------------

    private List<TaskState> ActiveTasks()
    {
        var list = new List<TaskState>();
        if (_kb.Enabled) list.Add(_kb);
        if (_mouse.Enabled) list.Add(_mouse);
        return list;
    }

    private List<TaskState> DueTasks(double now) =>
        ActiveTasks().Where(t => t.State == "idle" && now >= t.NextAt).ToList();

    private void LaunchDue(double now)
    {
        for (var pass = 0; pass < 2; pass++)
        {
            var due = DueTasks(now);
            if (due.Count == 0)
            {
                return;
            }
            foreach (var task in due)
            {
                StartTask(task, now);
            }
        }
    }

    private void StartTask(TaskState task, double now)
    {
        task.Phase = 0;
        BeginPhase(task, now);
        if (task == _kb && _together && _mouse.State == "idle")
        {
            _mouse.NextAt = now + _mouseDelay;
        }
    }

    private void BeginPhase(TaskState task, double now)
    {
        if (task == _kb)
        {
            Press(_phases[task.Phase]);
        }
        else
        {
            StartMouse(now);
        }
        task.State = "holding";
        task.Until = now + task.Hold;
    }

    private void EndHold(TaskState task, double now)
    {
        if (task == _kb)
        {
            ReleaseKeys();
            task.Phase++;
            if (task.Phase < _phases.Length)
            {
                task.State = "gap";
                task.Until = now + 0.3;
                return;
            }
        }
        else
        {
            StopMouse();
        }
        task.State = "idle";
        task.Phase = 0;
        task.Done++;
        task.NextAt = task == _mouse && _together ? Inf : now + task.Interval;
    }

    private void StepTasks(double now)
    {
        foreach (var task in ActiveTasks())
        {
            if (task.State == "holding")
            {
                if (task == _mouse)
                {
                    StepMouse(now);
                }
                if (now >= task.Until)
                {
                    EndHold(task, now);
                }
            }
            else if (task.State == "gap" && now >= task.Until)
            {
                BeginPhase(task, now);
            }
        }
    }

    private void StepSession(double now)
    {
        if (!TargetEnabled)
        {
            LaunchDue(now);
            return;
        }
        if (_session == "off")
        {
            if (DueTasks(now).Count > 0)
            {
                BeginFocus(now);
            }
        }
        else if (_session == "focusing")
        {
            StepFocus(now);
        }
        else
        {
            LaunchDue(now);
            var tasks = ActiveTasks();
            if (tasks.All(t => t.State == "idle") && tasks.All(t => t.NextAt - now >= 2.0))
            {
                FinishCycle();
                _session = "off";
            }
        }
    }

    private void BeginFocus(double now)
    {
        var hwnd = NativeMethods.FindWindow(CurrentTitle);
        if (hwnd == IntPtr.Zero)
        {
            PostponeDue(now);
            ShowInfo(LocalizationService.TrFormat("Окно «{0}» не найдено. Повтор через 30 сек.", CurrentTitle), "WarnBrush", 0);
            return;
        }
        _targetHwnd = hwnd;
        _wasMin = NativeMethods.IsWindowMinimized(hwnd);
        var foreground = NativeMethods.GetForegroundWindowHandle();
        _prevFg = foreground != IntPtr.Zero && foreground != hwnd ? foreground : IntPtr.Zero;
        _focusTries = 0;
        NativeMethods.FocusWindow(hwnd);
        _session = "focusing";
        _focusAt = now + (_wasMin ? 1.5 : 0.5);
        ShowInfo("", "MutedBrush", 0);
    }

    private void StepFocus(double now)
    {
        if (now < _focusAt)
        {
            return;
        }
        var hwnd = _targetHwnd;
        if (hwnd != IntPtr.Zero && NativeMethods.IsWindowAlive(hwnd) &&
            NativeMethods.GetForegroundWindowHandle() == hwnd)
        {
            _session = "on";
            LaunchDue(now);
        }
        else if (hwnd != IntPtr.Zero && NativeMethods.IsWindowAlive(hwnd) && _focusTries < 3)
        {
            _focusTries++;
            NativeMethods.FocusWindow(hwnd);
            _focusAt = now + 0.7;
        }
        else
        {
            FinishCycle();
            _session = "off";
            PostponeDue(now);
            ShowInfo("Не удалось вывести игру на передний план. Повтор через 30 сек.", "WarnBrush", 0);
        }
    }

    private void FinishCycle()
    {
        var hwnd = _targetHwnd;
        _targetHwnd = IntPtr.Zero;
        if (hwnd == IntPtr.Zero || ReturnSwitch.IsChecked != true)
        {
            return;
        }
        if (_wasMin && NativeMethods.IsWindowAlive(hwnd))
        {
            NativeMethods.MinimizeWindow(hwnd);
        }
        if (_prevFg != IntPtr.Zero && _prevFg != hwnd && NativeMethods.IsWindowAlive(_prevFg))
        {
            NativeMethods.FocusWindow(_prevFg);
        }
    }

    private void PostponeDue(double now)
    {
        foreach (var task in DueTasks(now))
        {
            task.NextAt = now + 30;
        }
    }

    private void Press(List<string> keys)
    {
        _curKeys = new List<string>(keys);
        foreach (var key in keys)
        {
            NativeMethods.SendKey(key, true);
        }
    }

    private void ReleaseKeys()
    {
        foreach (var key in _curKeys)
        {
            NativeMethods.SendKey(key, false);
        }
        _curKeys.Clear();
    }

    private void StartMouse(double now)
    {
        _mx = 0;
        _my = 0;
        _mouseT0 = now;
        var button = _mouseCfg.Button;
        if (button is null)
        {
            return;
        }
        NativeMethods.SendMouseButton(button, true);
        _btnDown = button;
        if (_mouseCfg.Mode == "click")
        {
            var captured = button;
            _ = Dispatcher.InvokeAsync(async () =>
            {
                await Task.Delay(60);
                if (_btnDown == captured)
                {
                    NativeMethods.SendMouseButton(captured, false);
                    _btnDown = null;
                }
            });
        }
    }

    private void StepMouse(double now)
    {
        if (_mouseCfg.Move is null)
        {
            return;
        }
        var t = Math.Min(1.0, (now - _mouseT0) / Math.Max(0.001, _mouse.Hold));
        var theta = 2 * Math.PI * t;
        var amp = _mouseCfg.Amp;
        double tx = 0;
        double ty = 0;
        switch (_mouseCfg.Move)
        {
            case "horizontal":
                tx = amp * Math.Sin(theta);
                break;
            case "vertical":
                ty = amp * Math.Sin(theta);
                break;
            default:
                var r = amp / 2;
                tx = r * Math.Sin(theta);
                ty = r * (1 - Math.Cos(theta));
                break;
        }
        var ix = (int)Math.Round(tx);
        var iy = (int)Math.Round(ty);
        NativeMethods.SendMouseMove(ix - _mx, iy - _my);
        _mx = ix;
        _my = iy;
    }

    private void StopMouse()
    {
        if (_btnDown is not null)
        {
            NativeMethods.SendMouseButton(_btnDown, false);
            _btnDown = null;
        }
        if (_mx != 0 || _my != 0)
        {
            NativeMethods.SendMouseMove(-_mx, -_my);
        }
        _mx = 0;
        _my = 0;
    }

    private void ReleaseAll()
    {
        ReleaseKeys();
        StopMouse();
    }

    // ---------------- Статус и таймер ----------------

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_running)
        {
            var now = Now;
            if (!_paused)
            {
                StepTasks(now);
                var tasks = ActiveTasks();
                if (_oneshot && tasks.All(t => t.Done >= 1 && t.State == "idle"))
                {
                    FinishCycle();
                    Stop(true);
                    ShowInfo("Тест завершён — всё работает ✓", "RunBrush", 6);
                    _timer.Interval = TimeSpan.FromMilliseconds(100);
                    return;
                }
                if (_oneshot && now - _oneshotStarted > 90)
                {
                    FinishCycle();
                    Stop(true);
                    ShowInfo("Тест не удался: проверь окно игры", "WarnBrush", 8);
                    _timer.Interval = TimeSpan.FromMilliseconds(100);
                    return;
                }
                StepSession(now);
                if (AutoStopSwitch.IsChecked == true && TargetEnabled &&
                    _session == "on" && _targetHwnd != IntPtr.Zero && !_trayMenuOpen)
                {
                    var foregroundTitle = NativeMethods.ForegroundTitle();
                    var appForeground = foregroundTitle.StartsWith(
                        NativeMethods.AppTitle, StringComparison.OrdinalIgnoreCase);
                    var gameForeground = NativeMethods.GetForegroundWindowHandle() == _targetHwnd;
                    if (!NativeMethods.IsWindowAlive(_targetHwnd) || (!appForeground && !gameForeground))
                    {
                        Stop();
                        ShowInfo("Автостоп: игра закрыта или потеряла фокус", "WarnBrush", 6);
                        _timer.Interval = TimeSpan.FromMilliseconds(100);
                        return;
                    }
                }
            }
            UpdateStatus(now);
            UpdateOverlayFromUi();
        }

        var smooth = _running && !_paused && _mouse.Enabled &&
                     _mouse.State == "holding" && _mouseCfg.Move is not null;
        _timer.Interval = TimeSpan.FromMilliseconds(smooth ? 25 : 100);
    }

    private void UpdateStatus(double now)
    {
        if (_paused)
        {
            SetStatus("Пауза", "WarnBrush");
            BigTime.Text = "—";
            SubTime.Text = LocalizationService.Tr("таймеры остановлены");
            Progress.Value = 0;
            return;
        }
        if (_session == "focusing")
        {
            SetStatus("Переключаюсь в игру…", "FocusBrush");
            BigTime.Text = "…";
            SubTime.Text = string.IsNullOrWhiteSpace(CurrentTitle)
                ? LocalizationService.Tr("поиск окна")
                : CurrentTitle;
            Progress.Value = 100;
            return;
        }

        var tasks = ActiveTasks();
        var holding = tasks.Where(t => t.State != "idle").ToList();
        if (holding.Count > 0)
        {
            var task = holding.OrderBy(t => t.Until).First();
            var left = Math.Max(0, task.Until - now);
            SetStatus("Зажато…", "HoldBrush");
            BigTime.Text = FormatTime(left);
            var names = string.Join(" + ", holding.Select(t => LocalizationService.Tr(t.Name)));
            SubTime.Text = LocalizationService.TrFormat("{0} · отпускаю через {1:F1} с", names, left);
            var total = Math.Max(0.001, task.Hold);
            Progress.Value = Math.Max(0, Math.Min(1, 1 - left / total)) * 100;
            return;
        }

        var waiting = tasks.Where(t => !double.IsPositiveInfinity(t.NextAt)).ToList();
        if (waiting.Count == 0)
        {
            SetStatus("Работает", "RunBrush");
            BigTime.Text = "—";
            SubTime.Text = LocalizationService.Tr("нет активных таймеров");
            return;
        }

        var nearest = waiting.OrderBy(t => t.NextAt).First();
        var leftTime = Math.Max(0, nearest.NextAt - now);
        SetStatus("Работает", "RunBrush");
        BigTime.Text = FormatTime(leftTime);
        SubTime.Text = string.Join(" · ", waiting
            .OrderBy(t => t.NextAt)
            .Select(t => $"{LocalizationService.Tr(t.Name)} {FormatTime(Math.Max(0, t.NextAt - now))}"));
        var interval = Math.Max(nearest.Interval, 1);
        Progress.Value = Math.Max(0, Math.Min(1, 1 - leftTime / interval)) * 100;
    }

    private void SetStatus(string text, string brushKey)
    {
        _statusBrushKey = brushKey;
        text = LocalizationService.Tr(text);
        StatusText.Text = text;
        StatusText.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        StatusDot.SetResourceReference(Shape.FillProperty, brushKey);
        _trayIcon?.UpdateTooltip($"AFKTOOL — {text}");
    }

    private bool AskModal(string title, string message, string yes = "Да", string no = "Нет")
    {
        UnregisterHotkeys();
        try
        {
            return ConfirmDialog.Ask(this, title, message, yes, no);
        }
        finally
        {
            RegisterHotkeys();
        }
    }

    private void InfoModal(string title, string message)
    {
        UnregisterHotkeys();
        try
        {
            ConfirmDialog.Info(this, title, message);
        }
        finally
        {
            RegisterHotkeys();
        }
    }

    private void ShowInfo(string text, string brushKey, double seconds)
    {
        text = LocalizationService.Tr(text);
        InfoText.Text = text;
        InfoText.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        _toastTimer.Stop();
        if (seconds > 0)
        {
            _toastTimer.Interval = TimeSpan.FromSeconds(seconds);
            _toastTimer.Start();
        }
    }

    private static string FormatTime(double seconds)
    {
        var total = Math.Max(0, (int)Math.Round(seconds));
        return total >= 3600
            ? $"{total / 3600}:{total % 3600 / 60:00}:{total % 60:00}"
            : $"{total / 60:00}:{total % 60:00}";
    }

    private sealed class TaskState
    {
        public TaskState(string name) => Name = name;
        public string Name { get; }
        public bool Enabled { get; set; }
        public double Interval { get; set; } = 300;
        public double Hold { get; set; } = 3;
        public double NextAt { get; set; } = Inf;
        public string State { get; set; } = "idle";
        public double Until { get; set; }
        public int Phase { get; set; }
        public int Done { get; set; }
        public double PauseLeft { get; set; }
    }

    private sealed class MouseConfig
    {
        public string? Move { get; set; }
        public double Amp { get; set; }
        public string? Button { get; set; }
        public string Mode { get; set; } = "hold";
    }
}
