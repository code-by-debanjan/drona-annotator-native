using System.Windows;
using System.Windows.Controls;

namespace Drona.Wpf.Toolbar.Controls;

// Roadmap Scenario 11: "a Slider with a custom template plus a numeric readout." Reused for
// Weight, FontSize and Opacity - only Minimum/Maximum/Label/Unit differ per use.
public partial class DialSlider : UserControl
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(DialSlider), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty UnitProperty =
        DependencyProperty.Register(nameof(Unit), typeof(string), typeof(DialSlider), new PropertyMetadata(string.Empty, OnReadoutInputChanged));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(DialSlider), new PropertyMetadata(0.0));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(DialSlider), new PropertyMetadata(100.0));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value), typeof(double), typeof(DialSlider),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnReadoutInputChanged));

    private static readonly DependencyPropertyKey ReadoutPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Readout), typeof(string), typeof(DialSlider), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ReadoutProperty = ReadoutPropertyKey.DependencyProperty;

    // Roadmap Scenario 15 (TBR-3): vertical toolbar layout needs vertical sliders.
    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(DialSlider),
            new PropertyMetadata(Orientation.Horizontal, OnOrientationChanged));

    public DialSlider()
    {
        InitializeComponent();
        UpdateReadout();
        ApplyOrientation();
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string Readout => (string)GetValue(ReadoutProperty);

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    private static void OnReadoutInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((DialSlider)d).UpdateReadout();

    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((DialSlider)d).ApplyOrientation();

    private void UpdateReadout() => SetValue(ReadoutPropertyKey, $"{Math.Round(Value)}{Unit}");

    private void ApplyOrientation()
    {
        var vertical = Orientation == Orientation.Vertical;
        ContentPanel.Orientation = Orientation;
        SliderControl.Orientation = Orientation;
        SliderControl.Width = vertical ? double.NaN : 110;
        SliderControl.Height = vertical ? 110 : double.NaN;
    }
}
