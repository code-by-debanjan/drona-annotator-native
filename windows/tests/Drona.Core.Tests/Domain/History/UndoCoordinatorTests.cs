using Drona.Core.Application;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Domain.History;

public class UndoCoordinatorTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    // contract: C-HIST-1
    [Fact]
    public void Undo_removes_the_most_recent_mark_on_any_display()
    {
        var store = new DisplayCanvasStore();
        var coordinator = new UndoCoordinator();
        var onA = new RectShape { Style = TestStyle, Bounds = default };
        var onB = new RectShape { Style = TestStyle, Bounds = default };

        coordinator.Execute(new CommitShapeCommand(store, "A", onA));
        coordinator.Execute(new CommitShapeCommand(store, "B", onB));
        coordinator.Undo();

        Assert.Single(store.ShapesFor("A"));
        Assert.Empty(store.ShapesFor("B"));
    }

    // contract: C-HIST-2
    [Fact]
    public void A_new_commit_after_undo_clears_redo()
    {
        var store = new DisplayCanvasStore();
        var coordinator = new UndoCoordinator();
        var first = new RectShape { Style = TestStyle, Bounds = default };
        var second = new RectShape { Style = TestStyle, Bounds = default };

        coordinator.Execute(new CommitShapeCommand(store, "A", first));
        coordinator.Undo();
        Assert.True(coordinator.CanRedo);

        coordinator.Execute(new CommitShapeCommand(store, "A", second));

        Assert.False(coordinator.CanRedo);
        coordinator.Redo();
        Assert.Single(store.ShapesFor("A"));
        Assert.Equal(second.Id, store.ShapesFor("A")[0].Id);
    }

    // contract: C-HIST-3
    [Fact]
    public void Clear_all_is_one_undo_step()
    {
        var store = new DisplayCanvasStore();
        var coordinator = new UndoCoordinator();
        coordinator.Execute(new CommitShapeCommand(store, "A", new RectShape { Style = TestStyle, Bounds = default }));
        coordinator.Execute(new CommitShapeCommand(store, "B", new RectShape { Style = TestStyle, Bounds = default }));

        coordinator.Execute(new ClearAllCommand(store));
        Assert.False(store.HasAnyShapes);

        coordinator.Undo();

        Assert.Single(store.ShapesFor("A"));
        Assert.Single(store.ShapesFor("B"));
    }

    // contract: C-HIST-4
    [Fact]
    public void Depth_cap_drops_the_oldest_command_without_error()
    {
        var store = new DisplayCanvasStore();
        var coordinator = new UndoCoordinator();
        var shapes = new List<Shape>();

        for (var i = 0; i < UndoCoordinator.MaxDepth + 10; i++)
        {
            var shape = new RectShape { Style = TestStyle, Bounds = default };
            shapes.Add(shape);
            coordinator.Execute(new CommitShapeCommand(store, "A", shape));
        }

        Assert.Equal(UndoCoordinator.MaxDepth + 10, store.ShapesFor("A").Count);

        for (var i = 0; i < UndoCoordinator.MaxDepth; i++)
        {
            coordinator.Undo();
        }

        // The oldest 10 commits fell off the undo stack, so they cannot be undone; the newest
        // MaxDepth commits were undone, leaving exactly the oldest 10 shapes behind.
        Assert.False(coordinator.CanUndo);
        Assert.Equal(10, store.ShapesFor("A").Count);
    }

    [Fact]
    public void Undo_and_redo_are_no_ops_when_there_is_nothing_to_do()
    {
        var coordinator = new UndoCoordinator();

        coordinator.Undo();
        coordinator.Redo();

        Assert.False(coordinator.CanUndo);
        Assert.False(coordinator.CanRedo);
    }
}
