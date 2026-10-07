using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Domain;

public class ShapeTests
{
    // contract: C-TOOL-5
    [Fact]
    public void Style_is_fixed_on_the_shape_at_creation()
    {
        var style = Style.Create(Swatches.All[0], 1.0, 4, 24);
        var shape = new ArrowShape { Style = style, Start = new Vec2(0, 0), End = new Vec2(10, 10) };

        // Style only changes by creating a new shape with a new Style; there is no mutation path.
        Assert.Same(style, shape.Style);
    }

    [Fact]
    public void Each_shape_gets_a_distinct_id()
    {
        var style = Style.Create(Swatches.All[0], 1.0, 4, 24);
        var first = new RectShape { Style = style, Bounds = new Rect2(0, 0, 10, 10) };
        var second = new RectShape { Style = style, Bounds = new Rect2(0, 0, 10, 10) };

        Assert.NotEqual(first.Id, second.Id);
    }

    // contract: C-SET-3
    [Fact]
    public void There_are_exactly_eight_swatches_with_the_expected_default_keys()
    {
        Assert.Equal(8, Swatches.All.Count);
        var defaultKeys = Swatches.All.Select(s => s.DefaultKey).ToList();
        Assert.Equal(new[] { "1", "2", "3", "4", null, null, null, null }, defaultKeys);
    }
}
