using System.Windows;
using System.Windows.Input;
using AFKTOOL.WPF.Services;

namespace AFKTOOL.WPF.Dialogs;

public partial class HotkeyDialog : Window
{
    public HotkeySpec? Result { get; private set; }

    public HotkeyDialog()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LocalizationService.Apply(this);
        Focus();
        Keyboard.Focus(this);
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (HotkeySpec.IsModifier(key))
        {
            PreviewText.Text = ModifierPreview();
            return;
        }

        var spec = HotkeySpec.FromKey(key, Keyboard.Modifiers);
        if (spec.VirtualKey == 0)
        {
            return;
        }
        Result = spec;
        PreviewText.Text = spec.Pretty();
        DialogResult = true;
        Close();
    }

    private static string ModifierPreview()
    {
        var parts = new List<string>();
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        return parts.Count > 0 ? string.Join(" + ", parts) + " + …" : "…";
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
