using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application;

namespace Drona.Wpf.Toolbar;

// Tool options popup spec §7.3/§7.4: a separate, borderless, topmost, non-activating-by-default
// window owned by the toolbar. Created once and reused (hidden/shown) per §7.3's "avoid first-open
// lag" guidance - BindTool rebinds it to whichever tool double-clicked it this time.
public partial class ToolOptionsPopup : Window
{
    private static readonly Dictionary<Tool, Func<FrameworkElement>> ToolIcons = new()
    {
        [Tool.Arrow] = ToolbarIcons.Arrow,
        [Tool.Rectangle] = ToolbarIcons.Rectangle,
        [Tool.Ellipse] = ToolbarIcons.Ellipse,
        [Tool.Pen] = ToolbarIcons.Pen,
        [Tool.Text] = ToolbarIcons.Text,
    };

    private readonly IWindowController _controller;
    private readonly ToolOptionsPopupViewModel _viewModel;
    private readonly Window _owner;
    private Controls.DialSlider? _primarySlider;
    private Controls.DialSlider? _opacitySlider;
    private DateTime _lastCueAt = DateTime.MinValue;
    private bool _ownerAssigned;

    public ToolOptionsPopup(ToolOptionsPopupViewModel viewModel, IWindowController controller, Window owner)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _controller = controller;
        _owner = owner;
        DataContext = viewModel;

        BuildRows();

        CloseCross.Content = ToolbarIcons.Close();
        CloseCross.Click += (_, _) => CloseRequested?.Invoke();

        // The header area (icon + name) drags the popup; the close button keeps its own click.
        Header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed && !CloseCross.IsMouseOver)
            {
                DragMove();
            }
        };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                CloseRequested?.Invoke();
            }
        };

        SourceInitialized += (_, _) =>
        {
            Hwnd = new WindowInteropHelper(this).Handle;
            _controller.Configure(Hwnd, OverlayLayer.Dialog);
        };
    }

    public nint Hwnd { get; private set; }

    // FR-6/FR-7: the cross, Esc (handled here AND centrally via HotkeyActionRouter while the
    // popup has no OS focus), canvas press, app deactivation, and display change all funnel the
    // same way back to ToolOptionsController.Close() - this event is the popup's own contribution.
    public event Action? CloseRequested;

    public void BindTool(Tool tool)
    {
        _viewModel.Bind(tool);
        ToolIconHost.Content = ToolIcons[tool]();
        ToolNameText.Text = _viewModel.ToolName;
    }

    // §7.2: placement is computed by the caller (ToolbarWindow, which has the display/monitor
    // context) and handed here as already-DIP-converted Left/Top. §7.3: non-activating when opened
    // by mouse (the annotated app keeps focus), activating when opened by keyboard (so Tab/Esc work).
    public void ShowAt(double left, double top, bool activate)
    {
        // Owner can only be assigned while this window is not yet visible, and the owner
        // (ToolbarWindow) itself must already be shown by the time this first happens - true in
        // real app usage (App.xaml.cs shows it immediately after construction) and safe to assign
        // here, well after that point, rather than in the constructor (which runs DURING the
        // owner's own constructor, before it has ever been shown).
        if (!_ownerAssigned)
        {
            Owner = _owner;
            _ownerAssigned = true;
        }

        Left = left;
        Top = top;
        Show();
        _controller.SetActivatable(Hwnd, activate);
        if (activate)
        {
            Activate();
            _primarySlider?.Focus();
        }
    }

    public new void Hide() => base.Hide();

    // §8.2/FR-12: a click on the locked toolbar flashes the popup border once, throttled so
    // repeated clicks don't strobe.
    public void FlashCue()
    {
        var now = DateTime.UtcNow;
        if ((now - _lastCueAt).TotalMilliseconds < 400)
        {
            return;
        }

        _lastCueAt = now;
        Frame.SetResourceReference(Border.BorderBrushProperty, "ink.primary");
        var timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(160) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Frame.SetResourceReference(Border.BorderBrushProperty, "Tb.Border");
        };
        timer.Start();
    }

    private void BuildRows()
    {
        _primarySlider = new Controls.DialSlider { Unit = string.Empty };
        _primarySlider.SetBinding(Controls.DialSlider.LabelProperty, new Binding(nameof(ToolOptionsPopupViewModel.PrimaryLabel)));
        _primarySlider.SetBinding(Controls.DialSlider.MinimumProperty, new Binding(nameof(ToolOptionsPopupViewModel.PrimaryMinimum)));
        _primarySlider.SetBinding(Controls.DialSlider.MaximumProperty, new Binding(nameof(ToolOptionsPopupViewModel.PrimaryMaximum)));
        _primarySlider.SetBinding(Controls.DialSlider.ValueProperty, new Binding(nameof(ToolOptionsPopupViewModel.PrimaryValue)) { Mode = BindingMode.TwoWay });
        AutomationProperties.SetName(_primarySlider, "Weight or size");

        _opacitySlider = new Controls.DialSlider { Label = "Opacity", Minimum = 10, Maximum = 100, Unit = "%" };
        _opacitySlider.SetBinding(Controls.DialSlider.ValueProperty, new Binding(nameof(ToolOptionsPopupViewModel.OpacityPercent)) { Mode = BindingMode.TwoWay });
        AutomationProperties.SetName(_opacitySlider, "Opacity");

        Rows.Children.Add(_primarySlider);
        var divider = new Border { Height = 1, Margin = new Thickness(0, 6, 0, 6) };
        divider.SetResourceReference(Border.BackgroundProperty, "divider");
        Rows.Children.Add(divider);
        Rows.Children.Add(_opacitySlider);
    }
}
