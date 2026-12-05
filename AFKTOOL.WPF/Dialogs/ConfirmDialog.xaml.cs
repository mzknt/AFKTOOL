using System.Windows;
using System.Windows.Input;
using AFKTOOL.WPF.Services;

namespace AFKTOOL.WPF.Dialogs;

public partial class ConfirmDialog : Window
{
    public ConfirmDialog(string title, string message, string yes = "Да", string no = "Нет", bool showNo = true)
    {
        InitializeComponent();
        TitleText.Text = LocalizationService.Tr(title);
        MessageText.Text = LocalizationService.Tr(message);
        YesButton.Content = LocalizationService.Tr(yes);
        NoButton.Content = LocalizationService.Tr(no);
        NoButton.Visibility = showNo ? Visibility.Visible : Visibility.Collapsed;
        YesButton.Margin = showNo ? new Thickness(8, 0, 0, 0) : new Thickness(0);
    }

    public static bool Ask(Window owner, string title, string message, string yes = "Да", string no = "Нет")
    {
        var dialog = new ConfirmDialog(title, message, yes, no) { Owner = owner };
        return dialog.ShowDialog() == true;
    }

    public static void Info(Window owner, string title, string message, string button = "Понятно")
    {
        var dialog = new ConfirmDialog(title, message, button, "", false) { Owner = owner };
        dialog.ShowDialog();
    }

    private void Yes_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void No_Click(object sender, RoutedEventArgs e)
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
            DialogResult = true;
            Close();
        }
    }
}
