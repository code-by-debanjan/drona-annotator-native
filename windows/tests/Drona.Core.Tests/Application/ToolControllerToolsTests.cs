using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Application;

public class ToolControllerToolsTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    // contract: C-TOOL-2
    [Fact]
    public void Rectangle_normalizes_regardless_of_drag_direction()
    {
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Rectangle };

        var shape = tool.BeginDrag(new Vec2(200, 150));
        var updated = tool.UpdateDrag(shape, new Vec2(100, 100));

        var rect = Assert.IsType<RectShape>(updated);
        Assert.Equal(new Rect2(100, 100, 100, 50), rect.Bounds);
    }

    [Fact]
    public void Ellipse_uses_the_same_bounding_box_model_as_rectangle()
    {
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Ellipse };

        var shape = tool.BeginDrag(new Vec2(10, 10));
        var updated = tool.UpdateDrag(shape, new Vec2(60, 40));

        var ellipse = Assert.IsType<EllipseShape>(updated);
        Assert.Equal(new Rect2(10, 10, 50, 30), ellipse.Bounds);
    }

    [Fact]
    public void Pen_accumulates_every_sampled_point_in_order()
    {
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Pen };

        var shape = tool.BeginDrag(new Vec2(0, 0));
        shape = tool.UpdateDrag(shape, new Vec2(5, 5));
        shape = tool.UpdateDrag(shape, new Vec2(10, 10));

        var pen = Assert.IsType<PenShape>(shape);
        Assert.Equal([new Vec2(0, 0), new Vec2(5, 5), new Vec2(10, 10)], pen.Points);
    }

    [Fact]
    public void CreateText_places_text_at_the_click_point()
    {
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Text };

        var shape = tool.CreateText(new Vec2(40, 50), "hello");

        Assert.Equal(new Vec2(40, 50), shape.Position);
        Assert.Equal("hello", shape.Text);
        Assert.Same(TestStyle, shape.Style);
    }
}
