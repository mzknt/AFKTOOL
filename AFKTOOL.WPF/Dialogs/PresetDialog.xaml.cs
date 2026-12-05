using System.Windows;
using System.Windows.Input;
using AFKTOOL.WPF.Services;

namespace AFKTOOL.WPF.Dialogs;

public partial class PresetDialog : Window
{
    public string PresetName { get; private set; } = "";

    public PresetDialog(string suggestedName = "Мой пресет")
    {
        InitializeComponent();
        NameBox.Text = LocalizationService.Tr(suggestedName);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LocalizationService.Apply(this);
        NameBox.Focus();
        NameBox.SelectAll();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            ShowError("Введи название");
            return;
        }
        if (name.Length > 20)
        {
            ShowError("Слишком длинное название (до 20 символов)");
            return;
        }
        PresetName = name;
        DialogResult = true;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = LocalizationService.Tr(message);
        ErrorText.Visibility = Visibility.Visible;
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

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
        else if (e.Key == Key.Enter)
        {
            Save_Click(sender, e);
        }
    }
}
