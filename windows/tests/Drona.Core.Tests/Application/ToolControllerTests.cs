using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Application;

public class ToolControllerTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    [Fact]
    public void BeginDrag_starts_an_arrow_with_start_equal_to_end()
    {
        var tool = new ToolController(TestStyle);

        var shape = tool.BeginDrag(new Vec2(10, 20));

        var arrow = Assert.IsType<ArrowShape>(shape);
        Assert.Equal(new Vec2(10, 20), arrow.Start);
        Assert.Equal(new Vec2(10, 20), arrow.End);
        Assert.Same(TestStyle, arrow.Style);
    }

    [Fact]
    public void UpdateDrag_moves_only_the_end_point()
    {
        var tool = new ToolController(TestStyle);
        var shape = tool.BeginDrag(new Vec2(10, 20));

        var updated = tool.UpdateDrag(shape, new Vec2(50, 60));

        var arrow = Assert.IsType<ArrowShape>(updated);
        Assert.Equal(new Vec2(10, 20), arrow.Start);
        Assert.Equal(new Vec2(50, 60), arrow.End);
        Assert.Equal(shape.Id, arrow.Id);
    }

    // Tool options popup spec FR-7/S24: AnnotationCanvas raises this before acting on a press, so
    // a listener can close the popup without the press itself being swallowed.
    [Fact]
    public void NotifyCanvasPointerDown_raises_CanvasPointerDown()
    {
        var tool = new ToolController(TestStyle);
        var raised = 0;
        tool.CanvasPointerDown += () => raised++;

        tool.NotifyCanvasPointerDown();

        Assert.Equal(1, raised);
    }
}
