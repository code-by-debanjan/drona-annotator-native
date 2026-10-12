using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using Drona.Core.Application;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Input;

namespace Drona.Wpf.Overlay;

public partial class CursorIndicator : UserControl, IDisposable
{
    private readonly ToolController _tool;
    private readonly ShortcutMap _shortcuts;
    private bool _drawingEnabled;
    private bool _pointerInside;

    public CursorIndicator(ToolController tool, ShortcutMap shortcuts)
    {
        InitializeComponent();
        _tool = tool;
        _shortcuts = shortcuts;
        _tool.ToolChanged += OnBindingChanged;
        _tool.InputSuspensionChanged += OnBindingChanged;
        _shortcuts.Changed += OnBindingChanged;
        UpdateText();
    }

    public string Text => ShortcutText.Text;

    public void SetDrawingEnabled(bool enabled)
    {
        _drawingEnabled = enabled;
        if (!enabled)
        {
            _pointerInside = false;
        }
        UpdateVisibility();
    }

    public void MoveTo(Point position)
    {
        _pointerInside = true;
        UpdateVisibility();
        Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(this, position.X + 4);
        Canvas.SetTop(this, Math.Max(0, position.Y - DesiredSize.Height / 2));
    }

    public void HidePointer()
    {
        _pointerInside = false;
        UpdateVisibility();
    }

    private void OnBindingChanged(object? sender, EventArgs e) => UpdateText();

    private void UpdateText()
    {
        var action = _tool.CurrentTool switch
        {
            Tool.Arrow => AppAction.ToolArrow,
            Tool.Rectangle => AppAction.ToolRectangle,
            Tool.Ellipse => AppAction.ToolEllipse,
            Tool.Pen => AppAction.ToolPen,
            Tool.Text => AppAction.ToolText,
            Tool.Select => AppAction.ToolSelect,
            _ => throw new ArgumentOutOfRangeException(),
        };
        var binding = _shortcuts.Get(action);
        ShortcutText.Text = binding is null ? string.Empty : new KeyCombo(ModifierKeys.None, binding.Key).ToString()[..1];
        UpdateVisibility();
    }

    private void UpdateVisibility()
    {
        var visible = _drawingEnabled && !_tool.IsInputSuspended && _pointerInside && Text.Length > 0;
        if (visible && Visibility != Visibility.Visible)
        {
            Visibility = Visibility.Visible;
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(100)));
        }
        else if (!visible)
        {
            BeginAnimation(OpacityProperty, null);
            Opacity = 0;
            Visibility = Visibility.Collapsed;
        }
    }

    public void Dispose()
    {
        _tool.ToolChanged -= OnBindingChanged;
        _tool.InputSuspensionChanged -= OnBindingChanged;
        _shortcuts.Changed -= OnBindingChanged;
    }
}