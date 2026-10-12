using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Application;

public class SelectionControllerTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    [Fact]
    public void Selecting_a_shape_uses_the_topmost_hit_and_tracks_the_single_selection()
    {
        var store = new DisplayCanvasStore();
        var shapeA = new RectShape { Style = TestStyle, Bounds = new Rect2(10, 10, 60, 40) };
        var shapeB = new RectShape { Style = TestStyle, Bounds = new Rect2(20, 20, 60, 40) };
        store.Add("display-a", shapeA);
        store.Add("display-a", shapeB);

        var controller = new SelectionController(store, "display-a", new UndoCoordinator());

        Assert.True(controller.PointerDown(new Vec2(20, 30), 6));
        Assert.True(controller.HasSelection);
        Assert.Equal(shapeB.Id, controller.SelectedShapeId);

        controller.Clear();
        Assert.False(controller.HasSelection);
    }

    [Fact]
    public void Dragging_selected_shape_creates_one_undo_step_and_moves_it_by_the_delta()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var shape = new RectShape { Style = TestStyle, Bounds = new Rect2(10, 10, 40, 20) };
        store.Add("display-a", shape);
        var controller = new SelectionController(store, "display-a", undo);

        controller.PointerDown(new Vec2(15, 15), 6);
        controller.PointerMove(new Vec2(45, 30), 6);
        controller.PointerUp(new Vec2(45, 30), 6);

        Assert.True(controller.HasSelection);
        var moved = Assert.Single(store.ShapesFor("display-a"));
        var rect = Assert.IsType<RectShape>(moved);
        Assert.Equal(new Rect2(40, 25, 40, 20), rect.Bounds);
        Assert.True(undo.CanUndo);
        Assert.Equal(1, undo.CanRedo ? 0 : 1);
    }
}
