using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;

namespace Drona.Core.Application;

// Spec 3.2 tool list.
public enum Tool
{
    Arrow,
    Rectangle,
    Ellipse,
    Pen,
    Text,
    Select,
}

// Drives an in-progress (not yet committed) shape during a drag. Style is fixed on the shape at the
// moment the drag begins (Spec 3.2: style is fixed on each shape at creation). Text is placed, not
// dragged (see CreateText); BeginDrag/UpdateDrag only cover the four drag-based tools.
public enum EraserMode { Shape, Pixel }

public sealed class ToolController(Style initialStyle)
{
    private Vec2 _anchor;

    private Tool _currentTool = Tool.Arrow;
    private bool _isInputSuspended;
    private bool _imageEditing;

    public event EventHandler? ToolChanged;
    public event EventHandler? InputSuspensionChanged;
    public event EventHandler? ImageEditingChanged;

    // Scenario 36: the whiteboard's picture edit mode (select, move, resize). Not stored; drawing is paused while it is on.
    public bool ImageEditing
    {
        get => _imageEditing;
        set
        {
            if (_imageEditing == value) { return; }
            _imageEditing = value;
            ImageEditingChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool IsInputSuspended
    {
        get => _isInputSuspended;
        set
        {
            if (_isInputSuspended == value) { return; }
            _isInputSuspended = value;
            InputSuspensionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public Tool CurrentTool
    {
        get => _currentTool;
        set
        {
            if (_currentTool == value)
            {
                return;
            }

            _currentTool = value;
            ToolChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public Style CurrentStyle { get; set; } = initialStyle;
    public EraserMode EraserMode { get; set; } = EraserMode.Shape;

    // Tool options popup spec FR-7/S24: a press on the canvas closes the popup without swallowing
    // the press - the caller (AnnotationCanvas) raises this before acting on the press itself.
    public event Action? CanvasPointerDown;

    public void NotifyCanvasPointerDown() => CanvasPointerDown?.Invoke();

    public Shape BeginDrag(Vec2 point)
    {
        _anchor = point;
        return CurrentTool switch
        {
            Tool.Arrow => new ArrowShape { Style = CurrentStyle, Start = point, End = point },
            Tool.Rectangle => new RectShape { Style = CurrentStyle, Bounds = Rect2.FromPoints(point, point) },
            Tool.Ellipse => new EllipseShape { Style = CurrentStyle, Bounds = Rect2.FromPoints(point, point) },
            Tool.Pen => new PenShape { Style = CurrentStyle, Points = [point] },
            _ => throw new NotSupportedException($"Tool '{CurrentTool}' is not draggable."),
        };
    }

    public Shape UpdateDrag(Shape inProgress, Vec2 point) => inProgress switch
    {
        ArrowShape arrow => arrow with { End = point },
        RectShape rect => rect with { Bounds = Rect2.FromPoints(_anchor, point) },
        EllipseShape ellipse => ellipse with { Bounds = Rect2.FromPoints(_anchor, point) },
        PenShape pen => pen with { Points = [.. pen.Points, point] },
        _ => inProgress,
    };

    // Text is placed by a click, not dragged (Spec 3.2): the host shows a text box, then calls this
    // once the user commits.
    public TextShape CreateText(Vec2 point, string text) => new() { Style = CurrentStyle, Position = point, Text = text };
}
