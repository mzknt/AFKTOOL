using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AFKTOOL.WPF.Models;
using AFKTOOL.WPF.Services;
using Microsoft.Win32;

namespace AFKTOOL.WPF.Dialogs;

public partial class SettingsDialog : Window
{
    private readonly Settings _settings;
    private readonly Action _onChanged;
    private readonly Action<Settings> _onImport;
    private bool _loading;

    public SettingsDialog(Settings settings, Action onChanged, Action<Settings> onImport)
    {
        InitializeComponent();
        _settings = settings;
        _onChanged = onChanged;
        _onImport = onImport;

        _loading = true;
        var theme = ThemeService.Normalize(settings.Theme);
        ThemeCombo.SelectedItem = ThemeCombo.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag as string, theme, StringComparison.OrdinalIgnoreCase))
            ?? ThemeCombo.Items[0];
        LanguageCombo.ItemsSource = new[] { "Русский", "English" };
        LanguageCombo.SelectedIndex = settings.Language == "en" ? 1 : 0;
        AutostartSwitch.IsChecked = AutostartService.IsEnabled();
        MinimizedSwitch.IsChecked = settings.StartMinimized;
        OverlaySwitch.IsChecked = settings.OverlayEnabled;
        SetHotkeyButton(HotkeyToggleButton, settings.Hotkey);
        SetHotkeyButton(HotkeyPauseButton, settings.PauseHotkey);
        SetHotkeyButton(HotkeyPanicButton, settings.PanicHotkey);
        SetHotkeyButton(HotkeyOverlayButton, settings.OverlayHotkey);
        _loading = false;

        AutostartSwitch.CheckedChanged += Autostart_Changed;
        MinimizedSwitch.CheckedChanged += Minimized_Changed;
        OverlaySwitch.CheckedChanged += Overlay_Changed;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LocalizationService.Apply(this);
    }

    private void Autostart_Changed(object? sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }
        var enabled = AutostartSwitch.IsChecked == true;
        if (!AutostartService.IsSupported)
        {
            ShowAutostartError(LocalizationService.Tr("Автозапуск доступен только для собранного AFKTOOL.exe"));
            SetAutostartSilently(!enabled);
            return;
        }
        if (!AutostartService.SetEnabled(enabled))
        {
            ShowAutostartError(LocalizationService.Tr("Не удалось изменить автозапуск"));
            SetAutostartSilently(!enabled);
            return;
        }
        AutostartError.Visibility = Visibility.Collapsed;
        _settings.Autostart = enabled;
        _onChanged();
    }

    private void SetAutostartSilently(bool value)
    {
        _loading = true;
        AutostartSwitch.IsChecked = value;
        _loading = false;
    }

    private void ShowAutostartError(string message)
    {
        AutostartError.Text = message;
        AutostartError.Visibility = Visibility.Visible;
    }

    private void Minimized_Changed(object? sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }
        _settings.StartMinimized = MinimizedSwitch.IsChecked == true;
        if (AutostartSwitch.IsChecked == true)
        {
            AutostartService.SetEnabled(true);
        }
        _onChanged();
    }

    private void Overlay_Changed(object? sender, EventArgs e)
    {
        if (_loading)
        {
            return;
        }
        _settings.OverlayEnabled = OverlaySwitch.IsChecked == true;
        _onChanged();
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || ThemeCombo.SelectedItem is not ComboBoxItem { Tag: string theme })
        {
            return;
        }
        theme = ThemeService.Normalize(theme);
        if (_settings.Theme == theme)
        {
            return;
        }
        _settings.Theme = theme;
        ThemeService.Apply(theme);
        _onChanged();
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }
        var language = LanguageCombo.SelectedIndex == 1 ? "en" : "ru";
        if (_settings.Language == language)
        {
            return;
        }
        _settings.Language = language;
        LocalizationService.SetLanguage(language);
        LocalizationService.Apply(this);
        _onChanged();
    }

    private void HotkeyEdit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string tag)
        {
            return;
        }
        var dialog = new HotkeyDialog { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result is null)
        {
            return;
        }
        switch (tag)
        {
            case "toggle":
                _settings.Hotkey = dialog.Result.ToStorage();
                break;
            case "pause":
                _settings.PauseHotkey = dialog.Result.ToStorage();
                break;
            case "panic":
                _settings.PanicHotkey = dialog.Result.ToStorage();
                break;
            case "overlay":
                _settings.OverlayHotkey = dialog.Result.ToStorage();
                break;
        }
        button.Content = dialog.Result.Pretty();
        _onChanged();
    }

    private static void SetHotkeyButton(Button button, string value)
    {
        var spec = HotkeySpec.Parse(value);
        button.Content = spec?.Pretty() ?? value;
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "AFKTOOL settings (*.json)|*.json|All files (*.*)|*.*",
            FileName = "AFKTOOL-settings.json",
            DefaultExt = ".json",
            AddExtension = true,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        var ok = SettingsStore.Export(_settings, dialog.FileName);
        ConfirmDialog.Info(this, "Экспорт", ok
            ? "Настройки сохранены"
            : "Не удалось сохранить настройки");
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "AFKTOOL settings (*.json)|*.json|All files (*.*)|*.*",
            DefaultExt = ".json",
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        var imported = SettingsStore.Import(dialog.FileName);
        if (imported is null)
        {
            ConfirmDialog.Info(this, "Импорт", "Не удалось прочитать файл настроек");
            return;
        }
        if (!ConfirmDialog.Ask(this, "Импорт", "Заменить текущие настройки?"))
        {
            return;
        }
        _onImport(imported);
        Close();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
