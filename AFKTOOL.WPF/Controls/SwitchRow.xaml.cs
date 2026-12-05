using System.Windows;
using System.Windows.Controls;

namespace AFKTOOL.WPF.Controls;

public partial class SwitchRow : UserControl
{
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(SwitchRow), new PropertyMetadata(""));

    public static readonly DependencyProperty HintProperty = DependencyProperty.Register(
        nameof(Hint), typeof(string), typeof(SwitchRow),
        new PropertyMetadata("", OnHintChanged));

    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked), typeof(bool), typeof(SwitchRow),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public event EventHandler? CheckedChanged;

    public SwitchRow()
    {
        InitializeComponent();
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string Hint
    {
        get => (string)GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    private static void OnHintChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SwitchRow row)
        {
            if (row.HintText is not null)
            {
                row.HintText.Visibility = string.IsNullOrWhiteSpace(e.NewValue as string)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }
    }

    private void Switch_OnChecked(object sender, RoutedEventArgs e) => CheckedChanged?.Invoke(this, EventArgs.Empty);

    private void Switch_OnUnchecked(object sender, RoutedEventArgs e) => CheckedChanged?.Invoke(this, EventArgs.Empty);
}
