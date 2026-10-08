using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.Input;
using ToolEnum = Drona.Core.Application.Tool;
using WpfStyle = System.Windows.Style;
using SwatchColor = Drona.Core.Domain.Style.SwatchColor;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Toolbar;

// Toolbar UI spec: a separate, always-interactive window - never click-through - with a drag
// handle, 5 tool buttons, 8 swatches, undo/redo/clear, action buttons and window buttons, grouped
// with hairline dividers. Styling lives in ToolbarWindow.xaml (design tokens + control templates);
// this file assembles the content and wires live state.
public partial class ToolbarWindow : Window
{
    // Icon FACTORIES, not instances: a FrameworkElement can only live in one visual tree, and
    // multiple ToolbarWindow instances (e.g. in tests) would otherwise fight over shared icons.
    private static readonly (ToolEnum Tool, Func<FrameworkElement> Icon, AppAction Action, string Name)[] Tools =
    [
        (ToolEnum.Arrow, ToolbarIcons.Arrow, AppAction.ToolArrow, "Arrow"),
        (ToolEnum.Rectangle, ToolbarIcons.Rectangle, AppAction.ToolRectangle, "Rectangle"),
        (ToolEnum.Ellipse, ToolbarIcons.Ellipse, AppAction.ToolEllipse, "Ellipse"),
        (ToolEnum.Pen, ToolbarIcons.Pen, AppAction.ToolPen, "Pen"),
        (ToolEnum.Text, ToolbarIcons.Text, AppAction.ToolText, "Text"),
    ];

    private readonly IWindowController _controller;
    private readonly ToolbarViewModel _viewModel;
    private ToggleButton? _hideAnnotationsButton;
    private ContentControl? _hideAnnotationsIconHost;
    private FrameworkElement? _dragHandle;
    private FrameworkElement? _stylePanelBorder;
    private readonly List<Controls.DialSlider> _sliders = [];

    public ToolbarWindow(ToolbarViewModel viewModel, IWindowController controller, DisplayInfo primaryDisplay)
    {
        InitializeComponent();
        _controller = controller;
        _viewModel = viewModel;
        DataContext = viewModel;

        Left = (primaryDisplay.Bounds.X / primaryDisplay.Scale) + 24;
        Top = (primaryDisplay.Bounds.Y / primaryDisplay.Scale) + 24;

        BuildContent();
        ApplyLayout();
        ApplyIdleState();
        SourceInitialized += OnSourceInitialized;

        // Roadmap Scenario 15: any activity over the toolbar keeps it expanded in
        // ClickThroughWithToolbar and restarts the idle-to-collapse countdown.
        MouseMove += (_, _) => _viewModel.NotifyActivity();
        MouseEnter += (_, _) => _viewModel.NotifyActivity();

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ToolbarViewModel.Layout))
            {
                ApplyLayout();
            }
            else if (e.PropertyName is nameof(ToolbarViewModel.IsDimmed) or nameof(ToolbarViewModel.IsCollapsed))
            {
                ApplyIdleState();
            }
        };
    }

    public nint Hwnd { get; private set; }

    public void BringToFront() => _controller.BringToFront(Hwnd, OverlayLayer.Toolbar);

    private void BuildContent()
    {
        _dragHandle = MakeDragHandle();
        RootPanel.Children.Add(_dragHandle);
        AddDivider();

        foreach (var (tool, icon, action, name) in Tools)
        {
            var button = new RadioButton
            {
                Style = (WpfStyle)FindResource("ToolButtonStyle"),
                GroupName = "Tools",
                Content = icon(),
                ToolTip = MakeTooltip(name, Shortcut(action)),
                IsChecked = tool == _viewModel.CurrentTool,
            };
            AutomationProperties.SetName(button, $"Tool: {name}");
            button.Checked += (_, _) => _viewModel.SelectToolCommand.Execute(tool);
            RootPanel.Children.Add(button);
        }

        AddDivider();

        foreach (var swatch in Swatches.All)
        {
            RootPanel.Children.Add(MakeSwatchButton(swatch));
        }

        AddDivider();

        AddActionButton(ToolbarIcons.Undo(), "Undo", Shortcut(AppAction.Undo), _viewModel.UndoCommand, () => _viewModel.CanUndo);
        AddActionButton(ToolbarIcons.Redo(), "Redo", Shortcut(AppAction.Redo), _viewModel.RedoCommand, () => _viewModel.CanRedo);
        AddActionButton(ToolbarIcons.Trash(), "Clear all", Shortcut(AppAction.ClearAll), _viewModel.ClearAllCommand, () => _viewModel.HasShapes);

        AddDivider();

        AddActionButton(ToolbarIcons.Save(), "Save screenshot", null, _viewModel.SaveScreenshotCommand);

        var eyeIconHost = new ContentControl();
        _hideAnnotationsIconHost = eyeIconHost;
        UpdateEyeIcon();
        _hideAnnotationsButton = new ToggleButton
        {
            Style = (WpfStyle)FindResource("ToggleActionButtonStyle"),
            Content = eyeIconHost,
            Command = _viewModel.ToggleClickThroughCommand,
            ToolTip = MakeTooltip("Hide annotations", Shortcut(AppAction.ToggleClickThrough)),
            IsChecked = _viewModel.IsClickThroughOn,
        };
        AutomationProperties.SetName(_hideAnnotationsButton, "Hide annotations");
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ToolbarViewModel.IsClickThroughOn))
            {
                _hideAnnotationsButton.IsChecked = _viewModel.IsClickThroughOn;
                UpdateEyeIcon();
            }
        };
        RootPanel.Children.Add(_hideAnnotationsButton);

        var freezeBackground = new ToggleButton
        {
            Style = (WpfStyle)FindResource("ToggleActionButtonStyle"),
            Content = ToolbarIcons.Snowflake(),
            IsEnabled = false, // Toolbar UI spec/Roadmap Scenario 10: wired in Scenario 25
        };
        AutomationProperties.SetName(freezeBackground, "Freeze background (coming soon)");
        RootPanel.Children.Add(freezeBackground);

        AddActionButton(ToolbarIcons.Settings(), "Settings", Shortcut(AppAction.OpenSettings), _viewModel.OpenSettingsCommand);

        AddDivider();

        AddActionButton(ToolbarIcons.Minimize(), "Minimize", null, _viewModel.HideToolbarCommand);

        var closeButton = new Button
        {
            Style = (WpfStyle)FindResource("CloseButtonStyle"),
            Content = ToolbarIcons.Close(),
            Command = _viewModel.QuitCommand,
            ToolTip = MakeTooltip("Close", null),
        };
        AutomationProperties.SetName(closeButton, "Close");
        RootPanel.Children.Add(closeButton);

        _stylePanelBorder = MakeStylePanel();
        OuterPanel.Children.Add(_stylePanelBorder);
    }

    private void UpdateEyeIcon()
    {
        if (_hideAnnotationsIconHost is not null)
        {
            _hideAnnotationsIconHost.Content = ToolbarIcons.Eye(crossedOut: _viewModel.IsClickThroughOn);
        }
    }

    // Spec 3.5/Roadmap Scenario 11: "Settings panel: Weight (or Font size) and Opacity sliders with
    // live numeric readouts." The primary slider's Minimum/Maximum/Label/Value swap between Weight
    // and FontSize based on the active tool - same physical control, bound through the view model's
    // PrimarySlider* properties rather than two separate sliders.
    private FrameworkElement MakeStylePanel()
    {
        var primarySlider = new Controls.DialSlider { Unit = string.Empty };
        primarySlider.SetBinding(Controls.DialSlider.LabelProperty, new System.Windows.Data.Binding(nameof(ToolbarViewModel.PrimarySliderLabel)));
        primarySlider.SetBinding(Controls.DialSlider.MinimumProperty, new System.Windows.Data.Binding(nameof(ToolbarViewModel.PrimarySliderMinimum)));
        primarySlider.SetBinding(Controls.DialSlider.MaximumProperty, new System.Windows.Data.Binding(nameof(ToolbarViewModel.PrimarySliderMaximum)));
        primarySlider.SetBinding(Controls.DialSlider.ValueProperty, new System.Windows.Data.Binding(nameof(ToolbarViewModel.PrimarySliderValue)) { Mode = System.Windows.Data.BindingMode.TwoWay });

        var opacitySlider = new Controls.DialSlider { Label = "Opacity", Minimum = 10, Maximum = 100, Unit = "%" };
        opacitySlider.SetBinding(Controls.DialSlider.ValueProperty, new System.Windows.Data.Binding(nameof(ToolbarViewModel.OpacityPercent)) { Mode = System.Windows.Data.BindingMode.TwoWay });

        _sliders.Add(primarySlider);
        _sliders.Add(opacitySlider);

        // Roadmap Scenario 15 acceptance: "Weight above Opacity and a divider between."
        var panel = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
        panel.Children.Add(primarySlider);
        panel.Children.Add(new Border { Height = 1, Margin = new Thickness(0, 6, 0, 6), Background = (Brush)FindResource("Tb.Border") });
        panel.Children.Add(opacitySlider);

        AutomationProperties.SetName(primarySlider, "Style: weight or font size");
        AutomationProperties.SetName(opacitySlider, "Style: opacity");

        var border = new Border
        {
            Background = (Brush)FindResource("Tb.Bg"),
            BorderBrush = (Brush)FindResource("Tb.Border"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(10, 6, 10, 6),
            Margin = new Thickness(0, 6, 0, 0),
            Child = panel,
        };
        return border;
    }

    // Roadmap Scenario 15 (TBR-3): flips the bar between horizontal and vertical, rotating the drag
    // handle and the style sliders with it. The style panel itself always stays beside the bar
    // (OuterPanel is always horizontal) rather than stacking under it.
    private void ApplyLayout()
    {
        var vertical = _viewModel.Layout == Drona.Core.Application.ToolbarLayout.Vertical;
        var orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;

        RootPanel.Orientation = orientation;
        if (_dragHandle is not null)
        {
            _dragHandle.LayoutTransform = vertical ? new RotateTransform(90) : Transform.Identity;
        }

        foreach (var slider in _sliders)
        {
            slider.Orientation = orientation;
        }
    }

    // Roadmap Scenario 15: dim at once on entering ClickThroughWithToolbar, collapse to a dot after
    // the idle timer elapses; the style panel collapses with the bar so nothing is left floating.
    //
    // The dot is built fresh in code the first time it's needed, not declared Visibility="Collapsed"
    // in XAML from startup - an element that starts hidden and is never measured on its first real
    // layout pass left this AllowsTransparency window's layered surface stale (logic/size/hit-testing
    // all correct, but its pixels never painted, even after UpdateLayout/InvalidateVisual and even
    // after swapping Grid.Children instead of toggling Visibility).
    private void ApplyIdleState()
    {
        if (_viewModel.IsCollapsed)
        {
            BarHost.Children.Remove(BarBorder);
            var dot = EnsureCollapsedDot();
            if (!BarHost.Children.Contains(dot))
            {
                BarHost.Children.Add(dot);
            }
        }
        else
        {
            if (_collapsedDot is not null)
            {
                BarHost.Children.Remove(_collapsedDot);
            }

            if (!BarHost.Children.Contains(BarBorder))
            {
                BarHost.Children.Add(BarBorder);
            }

            BarBorder.Visibility = Visibility.Visible;
        }

        if (_stylePanelBorder is not null)
        {
            _stylePanelBorder.Visibility = _viewModel.IsCollapsed ? Visibility.Collapsed : Visibility.Visible;
        }

        Opacity = _viewModel.IsCollapsed ? CollapsedDotOpacity : _viewModel.IsDimmed ? DimOpacity : 1.0;

        UpdateLayout();
        InvalidateVisual();
    }

    // Spec appendix C design tokens: motion.dimOpacity and sizes.collapsedDot.alpha/diameter.
    private const double DimOpacity = 0.60;
    private const double CollapsedDotOpacity = 0.85;
    private const double CollapsedDotSize = 24;

    private Ellipse? _collapsedDot;

    private Ellipse EnsureCollapsedDot() => _collapsedDot ??= new Ellipse
    {
        Width = CollapsedDotSize,
        Height = CollapsedDotSize,
        Fill = (Brush)FindResource("Tb.Bg"),
        Stroke = (Brush)FindResource("Tb.Border"),
        StrokeThickness = 1,
    };

    private void AddDivider() => RootPanel.Children.Add(new Border { Style = (WpfStyle)FindResource("DividerStyle") });

    private void AddActionButton(FrameworkElement icon, string name, string? shortcut, ICommand command, Func<bool>? isAvailable = null)
    {
        var button = new Button
        {
            Style = (WpfStyle)FindResource("ActionButtonStyle"),
            Content = icon,
            Command = command,
            ToolTip = MakeTooltip(name, shortcut),
        };
        AutomationProperties.SetName(button, name);

        if (isAvailable is not null)
        {
            void Refresh() => button.Opacity = isAvailable() ? 1.0 : 0.4;
            Refresh();
            _viewModel.PropertyChanged += (_, _) => Refresh();
        }

        RootPanel.Children.Add(button);
    }

    private static FrameworkElement MakeTooltip(string name, string? shortcut)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(new TextBlock { Text = name });
        if (shortcut is not null)
        {
            panel.Children.Add(new TextBlock
            {
                Text = $"   {shortcut}",
                Foreground = new SolidColorBrush(Color.FromRgb(0x5B, 0x62, 0x73)),
            });
        }

        return panel;
    }

    private FrameworkElement MakeDragHandle()
    {
        var handle = new Border
        {
            Width = 20,
            Margin = new Thickness(0, 0, 0, 0),
            Background = Brushes.Transparent,
            Cursor = Cursors.SizeAll,
            Child = ToolbarIcons.Grip(),
        };
        handle.SetValue(TextElement.ForegroundProperty, FindResource("Icon.Muted"));
        AutomationProperties.SetName(handle, "Drag toolbar");
        handle.MouseLeftButtonDown += OnDragHandleMouseDown;
        return handle;
    }

    private void OnDragHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private RadioButton MakeSwatchButton(SwatchColor swatch)
    {
        var button = new RadioButton
        {
            Style = (WpfStyle)FindResource("SwatchButtonStyle"),
            GroupName = "Colors",
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(swatch.Hex)),
            IsChecked = Equals(swatch, _viewModel.CurrentColor),
            ToolTip = MakeTooltip(swatch.Name, swatch.DefaultKey),
        };
        AutomationProperties.SetName(button, $"Color: {swatch.Name}");
        button.Checked += (_, _) => _viewModel.SelectColorCommand.Execute(swatch);
        return button;
    }

    private static string? Shortcut(AppAction action) =>
        DefaultShortcuts.Windows.TryGetValue(action, out var combo) ? combo?.ToString() : null;

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        Hwnd = new WindowInteropHelper(this).Handle;
        _controller.Configure(Hwnd, OverlayLayer.Toolbar);
    }
}

