using Drona.Core.Domain.Shapes;
using Drona.Wpf.Rendering;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Rendering;

public class ShapeVisualHostTests
{
    private static readonly CoreStyle TestStyle = CoreStyle.Create(Swatches.All[0], 1.0, 4, 24);

    private static RectShape MakeShape() => new() { Style = TestStyle, Bounds = default };

    [WpfFact]
    public void Sync_adds_new_shapes_and_removes_missing_ones_individually()
    {
        var host = new ShapeVisualHost();
        var kept = MakeShape();
        var removed = MakeShape();

        host.Sync([kept, removed]);
        Assert.Equal(2, host.AddCount);
        Assert.Equal(2, host.VisualCount);

        host.Sync([kept]);
        Assert.Equal(1, host.RemoveCount);
        Assert.Equal(2, host.AddCount); // the kept shape was never re-added
        Assert.Equal(1, host.VisualCount);
    }

    [WpfFact]
    public void Sync_with_the_same_shapes_touches_nothing()
    {
        var host = new ShapeVisualHost();
        var shape = MakeShape();

        host.Sync([shape]);
        host.Sync([shape]);

        Assert.Equal(1, host.AddCount);
        Assert.Equal(0, host.RemoveCount);
    }
}
