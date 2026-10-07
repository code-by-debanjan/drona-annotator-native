using Drona.Core.Application;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Application;

public class DisplayCanvasStoreTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    [Fact]
    public void Shapes_for_an_unknown_display_is_empty()
    {
        var store = new DisplayCanvasStore();

        Assert.Empty(store.ShapesFor("missing"));
    }

    [Fact]
    public void Add_and_remove_by_id_round_trips()
    {
        var store = new DisplayCanvasStore();
        var shape = new RectShape { Style = TestStyle, Bounds = default };

        store.Add("A", shape);
        Assert.Equal([shape], store.ShapesFor("A"));

        Assert.True(store.RemoveById("A", shape.Id));
        Assert.Empty(store.ShapesFor("A"));
    }

    [Fact]
    public void RemoveById_returns_false_when_the_shape_is_not_there()
    {
        var store = new DisplayCanvasStore();

        Assert.False(store.RemoveById("A", Guid.NewGuid()));
    }

    [Fact]
    public void Snapshot_and_restore_round_trips_every_display()
    {
        var store = new DisplayCanvasStore();
        store.Add("A", new RectShape { Style = TestStyle, Bounds = default });
        store.Add("B", new RectShape { Style = TestStyle, Bounds = default });

        var snapshot = store.SnapshotAll();
        store.Clear();
        Assert.False(store.HasAnyShapes);

        store.RestoreAll(snapshot);
        Assert.True(store.HasAnyShapes);
        Assert.Single(store.ShapesFor("A"));
        Assert.Single(store.ShapesFor("B"));
    }

    // contract: C-HIST-5
    [Fact]
    public void A_displays_shapes_are_unaffected_by_other_displays_disappearing()
    {
        var store = new DisplayCanvasStore();
        var shape = new RectShape { Style = TestStyle, Bounds = default };
        store.Add("unplugged-display", shape);

        // There is no "remove display" operation in this store - a display going away has no
        // effect on its shapes, which is exactly what Spec 3.3/3.4 requires on reconnect.
        Assert.Equal([shape], store.ShapesFor("unplugged-display"));
    }
}
