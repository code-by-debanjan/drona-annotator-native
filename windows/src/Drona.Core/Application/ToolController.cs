using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;

namespace Drona.Core.Application;

// Spec 3.2 tool list. Scenario 5 only needs Arrow; Scenario 6 adds the other four.
public enum Tool
{
    Arrow,
}

// Drives an in-progress (not yet committed) shape during a drag. Style is fixed on the shape at the
// moment the drag begins (Spec 3.2: style is fixed on each shape at creation).
public sealed class ToolController(Style initialStyle)
{
    public Tool CurrentTool { get; set; } = Tool.Arrow;

    public Style CurrentStyle { get; set; } = initialStyle;

    public Shape BeginDrag(Vec2 point) => CurrentTool switch
    {
        Tool.Arrow => new ArrowShape { Style = CurrentStyle, Start = point, End = point },
        _ => throw new NotSupportedException($"Tool '{CurrentTool}' is not implemented yet."),
    };

    public Shape UpdateDrag(Shape inProgress, Vec2 point) => inProgress switch
    {
        ArrowShape arrow => arrow with { End = point },
        _ => inProgress,
    };
}
