using System.Windows;
using System.Windows.Controls;
using AFKTOOL.WPF.Services;

namespace AFKTOOL.WPF.Controls;

public sealed record SegmentOption(string Value, string Label);

public partial class SegmentedControl : UserControl
{
    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue), typeof(string), typeof(SegmentedControl),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedChanged));

    private readonly Dictionary<string, Button> _buttons = new();
    private bool _suppress;

    public event EventHandler? SelectionChanged;

    public SegmentedControl()
    {
        InitializeComponent();
        ThemeService.Changed += (_, _) => RefreshStyles();
    }

    public string SelectedValue
    {
        get => (string)GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    public void SetOptions(IEnumerable<SegmentOption> options, string? selected = null)
    {
        var list = options.ToList();
        _buttons.Clear();
        ButtonGrid.Children.Clear();
        ButtonGrid.ColumnDefinitions.Clear();

        for (var i = 0; i < list.Count; i++)
        {
            ButtonGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var option = list[i];
            var button = new Button
            {
                Content = option.Label,
                Tag = option.Value,
                Style = (Style)FindResource("SegmentButton"),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
            };
            button.Click += (_, _) => SetSelected(option.Value, true);
            Grid.SetColumn(button, i);
            ButtonGrid.Children.Add(button);
            _buttons[option.Value] = button;
        }

        var target = selected;
        if (target is null || !_buttons.ContainsKey(target))
        {
            target = list.FirstOrDefault()?.Value ?? "";
        }
        SetSelected(target, false);
    }

    public void SetSelected(string value, bool raiseEvent)
    {
        if (!_buttons.ContainsKey(value))
        {
            return;
        }
        _suppress = true;
        SelectedValue = value;
        _suppress = false;
        RefreshStyles();
        if (raiseEvent)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static void OnSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControl control && !control._suppress)
        {
            control.RefreshStyles();
        }
    }

    private void RefreshStyles()
    {
        foreach (var (value, button) in _buttons)
        {
            button.Style = (Style)FindResource(value == SelectedValue ? "SegmentSelectedButton" : "SegmentButton");
        }
    }
}
