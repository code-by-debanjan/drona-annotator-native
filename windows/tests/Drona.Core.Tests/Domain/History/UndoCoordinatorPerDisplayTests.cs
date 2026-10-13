using Drona.Core.Application;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Domain.History;

// Roadmap Scenario 32 (CORE-4): the optional per-display undo mode of UndoCoordinator.
public class UndoCoordinatorPerDisplayTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    private static RectShape NewShape() => new() { Style = TestStyle, Bounds = default };

    private static (UndoCoordinator Coordinator, DisplayCanvasStore Store) Make(bool perDisplay = true)
    {
        var coordinator = new UndoCoordinator();
        coordinator.SetPerDisplay(perDisplay);
        return (coordinator, new DisplayCanvasStore());
    }

    // contract: C-HIST-6
    [Fact]
    public void Undo_targets_one_display_and_leaves_the_others_untouched()
    {
        var (coordinator, store) = Make();
        var s1 = NewShape();
        var s2 = NewShape();
        var s3 = NewShape();
        coordinator.Execute(new CommitShapeCommand(store, "A", s1));
        coordinator.Execute(new CommitShapeCommand(store, "B", s2));
        coordinator.Execute(new CommitShapeCommand(store, "A", s3));

        coordinator.Undo("A");
        Assert.Equal([s1.Id], store.ShapesFor("A").Select(shape => shape.Id));

        coordinator.Undo("A");
        Assert.Empty(store.ShapesFor("A"));
        Assert.Equal([s2.Id], store.ShapesFor("B").Select(shape => shape.Id));

        coordinator.Undo("B");
        Assert.Empty(store.ShapesFor("B"));
    }

    // contract: C-HIST-6
    [Fact]
    public void Redo_restores_only_the_target_displays_last_undone_step()
    {
        var (coordinator, store) = Make();
        var s1 = NewShape();
        var s2 = NewShape();
        coordinator.Execute(new CommitShapeCommand(store, "A", s1));
        coordinator.Execute(new CommitShapeCommand(store, "B", s2));
        coordinator.Undo("A");
        coordinator.Undo("B");

        coordinator.Redo("A");

        Assert.Equal([s1.Id], store.ShapesFor("A").Select(shape => shape.Id));
        Assert.Empty(store.ShapesFor("B"));
        Assert.True(coordinator.CanRedoFor("B"));
        Assert.False(coordinator.CanRedoFor("A"));
    }

    // contract: C-HIST-6
    [Fact]
    public void Can_undo_and_can_redo_are_answered_per_display()
    {
        var (coordinator, store) = Make();
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));

        Assert.True(coordinator.CanUndoFor("A"));
        Assert.False(coordinator.CanUndoFor("B"));
        Assert.False(coordinator.CanRedoFor("A"));

        coordinator.Undo("A");

        Assert.False(coordinator.CanUndoFor("A"));
        Assert.True(coordinator.CanRedoFor("A"));
        Assert.False(coordinator.CanRedoFor("B"));
    }

    // contract: C-HIST-6
    [Fact]
    public void Clear_display_clears_only_that_display_and_is_one_undo_step_for_it()
    {
        var (coordinator, store) = Make();
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        coordinator.Execute(new CommitShapeCommand(store, "B", NewShape()));

        coordinator.Execute(new ClearDisplayCommand(store, "A"));

        Assert.Empty(store.ShapesFor("A"));
        Assert.Single(store.ShapesFor("B"));

        coordinator.Undo("A");

        Assert.Equal(2, store.ShapesFor("A").Count);
        Assert.Single(store.ShapesFor("B"));
    }

    // contract: C-HIST-6
    [Fact]
    public void Undoing_a_clear_display_keeps_marks_drawn_on_other_displays_afterwards()
    {
        var (coordinator, store) = Make();
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        coordinator.Execute(new ClearDisplayCommand(store, "A"));
        coordinator.Execute(new CommitShapeCommand(store, "B", NewShape()));

        coordinator.Undo("A");

        Assert.Single(store.ShapesFor("A"));
        Assert.Single(store.ShapesFor("B"));
    }

    // contract: C-HIST-6
    [Fact]
    public void Whole_shape_deletions_and_pixel_erasures_belong_to_the_affected_display()
    {
        var (coordinator, store) = Make();
        var onA = NewShape();
        var onB = NewShape();
        coordinator.Execute(new CommitShapeCommand(store, "A", onA));
        coordinator.Execute(new CommitShapeCommand(store, "B", onB));

        coordinator.Execute(new DeleteShapeCommand(store, "A", onA, 0));
        var erased = onB with { ErasedSegments = [new ErasedSegment(default, default, 10)] };
        coordinator.Execute(new ErasePixelsCommand(store, "B", [onB], [erased]));

        Assert.Equal(new HashSet<string> { "A" }, new DeleteShapeCommand(store, "A", onA, 0).DisplayIds);
        Assert.Equal(erased, store.ShapesFor("B")[0]);
        coordinator.Undo("B");
        Assert.Equal(onB, store.ShapesFor("B")[0]);
        Assert.Empty(store.ShapesFor("A"));

        coordinator.Undo("A");
        Assert.Single(store.ShapesFor("A"));
    }

    // contract: C-HIST-8
    [Fact]
    public void A_new_mark_clears_only_that_displays_redo()
    {
        var (coordinator, store) = Make();
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        coordinator.Execute(new CommitShapeCommand(store, "B", NewShape()));
        coordinator.Undo("A");
        coordinator.Undo("B");

        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));

        Assert.False(coordinator.CanRedoFor("A"));
        Assert.True(coordinator.CanRedoFor("B"));
    }

    // contract: C-HIST-8
    [Fact]
    public void The_depth_cap_applies_per_display()
    {
        var (coordinator, store) = Make();
        for (var i = 0; i < 5; i++)
        {
            coordinator.Execute(new CommitShapeCommand(store, "B", NewShape()));
        }

        for (var i = 0; i < UndoCoordinator.MaxDepth + 10; i++)
        {
            coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        }

        for (var i = 0; i < UndoCoordinator.MaxDepth + 10; i++)
        {
            coordinator.Undo("A");
        }

        Assert.False(coordinator.CanUndoFor("A"));
        Assert.Equal(10, store.ShapesFor("A").Count);
        Assert.Equal(5, store.ShapesFor("B").Count);

        for (var i = 0; i < 5; i++)
        {
            coordinator.Undo("B");
        }

        Assert.Empty(store.ShapesFor("B"));
    }

    // contract: C-HIST-8, C-HIST-5
    [Fact]
    public void A_displays_marks_and_history_survive_while_it_is_unplugged()
    {
        var (coordinator, store) = Make();
        var onB = NewShape();
        coordinator.Execute(new CommitShapeCommand(store, "B", onB));

        // Display B is "unplugged": nothing touches it while A is used.
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        coordinator.Undo("A");

        Assert.Equal([onB.Id], store.ShapesFor("B").Select(shape => shape.Id));
        Assert.True(coordinator.CanUndoFor("B"));

        coordinator.Undo("B");
        Assert.Empty(store.ShapesFor("B"));
    }

    // contract: C-HIST-7
    [Fact]
    public void Changing_the_setting_resets_undo_and_redo_but_keeps_the_marks()
    {
        var (coordinator, store) = Make(perDisplay: false);
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        coordinator.Execute(new CommitShapeCommand(store, "B", NewShape()));
        coordinator.Undo();
        var raised = 0;
        coordinator.Changed += (_, _) => raised++;

        coordinator.SetPerDisplay(true);

        Assert.Equal(1, raised);
        Assert.True(coordinator.PerDisplay);
        Assert.False(coordinator.CanUndo);
        Assert.False(coordinator.CanRedo);
        Assert.Single(store.ShapesFor("A"));

        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        coordinator.Undo("A");
        coordinator.SetPerDisplay(false);

        Assert.False(coordinator.PerDisplay);
        Assert.False(coordinator.CanUndoFor("A"));
        Assert.False(coordinator.CanRedoFor("A"));
        Assert.Single(store.ShapesFor("A"));
    }

    // contract: C-HIST-7
    [Fact]
    public void Setting_the_same_mode_again_keeps_the_history()
    {
        var (coordinator, store) = Make();
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));

        coordinator.SetPerDisplay(true);

        Assert.True(coordinator.CanUndoFor("A"));
    }

    [Fact]
    public void Per_display_mode_without_a_target_does_nothing()
    {
        var (coordinator, store) = Make();
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));

        coordinator.Undo();
        coordinator.Redo();

        Assert.Single(store.ShapesFor("A"));
    }

    // contract: C-HIST-1
    [Fact]
    public void Global_mode_ignores_the_display_argument()
    {
        var (coordinator, store) = Make(perDisplay: false);
        coordinator.Execute(new CommitShapeCommand(store, "A", NewShape()));
        coordinator.Execute(new CommitShapeCommand(store, "B", NewShape()));

        coordinator.Undo("A");

        Assert.Single(store.ShapesFor("A"));
        Assert.Empty(store.ShapesFor("B"));
        Assert.True(coordinator.CanUndoFor("anything"));
    }
}
