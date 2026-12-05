using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace AFKTOOL.WPF.Controls;

public partial class NumberBox : UserControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(string), typeof(NumberBox),
        new FrameworkPropertyMetadata("0", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step), typeof(double), typeof(NumberBox), new PropertyMetadata(1.0));

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum), typeof(double), typeof(NumberBox), new PropertyMetadata(0.0));

    public static readonly DependencyProperty SuffixProperty = DependencyProperty.Register(
        nameof(Suffix), typeof(string), typeof(NumberBox), new PropertyMetadata("", OnSuffixChanged));

    public event EventHandler? ValueChanged;

    public NumberBox()
    {
        InitializeComponent();
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Step
    {
        get => (double)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public string Suffix
    {
        get => (string)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    private static void OnSuffixChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumberBox box && box.SuffixText is not null)
        {
            box.SuffixText.Visibility = string.IsNullOrWhiteSpace(e.NewValue as string)
                ? Visibility.Collapsed
                : Visibility.Visible;
        }
    }

    private void Minus_Click(object sender, RoutedEventArgs e) => Bump(-Step);

    private void Plus_Click(object sender, RoutedEventArgs e) => Bump(Step);

    private void ValueBox_TextChanged(object sender, TextChangedEventArgs e) => ValueChanged?.Invoke(this, EventArgs.Empty);

    private void Bump(double delta)
    {
        var value = Parse(Value);
        value = Math.Max(Minimum, value + delta);
        Value = Format(value);
    }

    private double Parse(string text)
    {
        return double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : Minimum;
    }

    private static string Format(double value)
    {
        return Math.Abs(value - Math.Round(value)) < 1e-9
            ? ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture)
            : value.ToString("g", CultureInfo.InvariantCulture);
    }
}
