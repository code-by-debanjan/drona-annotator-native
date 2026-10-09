using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Drona.Wpf.Toolbar;
using Xunit;

namespace Drona.Wpf.Tests.Toolbar;

public class ToolbarViewModelTests
{
    private sealed class NoopModeEffects : IModeEffects
    {
        public int ToggleClickThroughCalls { get; private set; }

        public int HideToolbarCalls { get; private set; }

        public void SetOverlaysClickThrough(bool enabled)
        {
        }

        public void SetToolbarVisible(bool visible)
        {
        }

        public void SetHotkeyScopeActive(HotkeyScope scope, bool active)
        {
        }

        public void BeginFrozenBackgroundCapture()
        {
        }

        public void ReleaseFrozenBackground()
        {
        }
    }

    private sealed class FakeIdleTimer : IIdleTimer
    {
        public int RestartCount { get; private set; }

        public int StopCount { get; private set; }

        public event EventHandler? Elapsed;

        public void Restart() => RestartCount++;

        public void Stop() => StopCount++;

        public void RaiseElapsed() => Elapsed?.Invoke(this, EventArgs.Empty);
    }

    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    private static (ToolbarViewModel ViewModel, DisplayCanvasStore Store, UndoCoordinator Undo, ToolController Tool) Make()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle);
        var mode = new ModeController(new NoopModeEffects());
        var viewModel = new ToolbarViewModel(tool, undo, store, mode);
        return (viewModel, store, undo, tool);
    }

    private static (ToolbarViewModel ViewModel, ModeController Mode, FakeIdleTimer Timer) MakeWithFakeIdleTimer()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle);
        var mode = new ModeController(new NoopModeEffects());
        var timer = new FakeIdleTimer();
        var viewModel = new ToolbarViewModel(tool, undo, store, mode, timer);
        return (viewModel, mode, timer);
    }

    // Roadmap Scenario 10 acceptance: "Given no marks anywhere, then Undo and Clear all show as
    // Toolbar UI spec 4.3: Undo/Redo/Clear all stay clickable (dimmed icon, not disabled) even
    // with nothing to do, so CanUndo/CanRedo/HasShapes drive icon opacity, not command enablement.
    [Fact]
    public void Undo_redo_and_clear_all_are_unavailable_with_no_shapes()
    {
        var (viewModel, _, _, _) = Make();

        Assert.False(viewModel.CanUndo);
        Assert.False(viewModel.CanRedo);
        Assert.False(viewModel.HasShapes);
        Assert.True(viewModel.UndoCommand.CanExecute(null)); // always clickable, safely no-ops
        Assert.True(viewModel.ClearAllCommand.CanExecute(null));
    }

    // Roadmap Scenario 10 acceptance (D5): "Given marks on both displays, when Undo, Redo or Clear
    // all is pressed, then the most recent mark anywhere is undone (or all are cleared)."
    [Fact]
    public void Undo_affects_the_most_recent_mark_across_any_display()
    {
        var (viewModel, store, undo, _) = Make();
        var onA = new RectShape { Style = TestStyle, Bounds = default };
        var onB = new RectShape { Style = TestStyle, Bounds = default };
        undo.Execute(new CommitShapeCommand(store, "A", onA));
        undo.Execute(new CommitShapeCommand(store, "B", onB));

        Assert.True(viewModel.CanUndo);
        viewModel.UndoCommand.Execute(null);

        Assert.Single(store.ShapesFor("A"));
        Assert.Empty(store.ShapesFor("B"));
    }

    [Fact]
    public void Clear_all_removes_shapes_on_every_display_and_is_one_undo_step()
    {
        var (viewModel, store, undo, _) = Make();
        undo.Execute(new CommitShapeCommand(store, "A", new RectShape { Style = TestStyle, Bounds = default }));
        undo.Execute(new CommitShapeCommand(store, "B", new RectShape { Style = TestStyle, Bounds = default }));

        Assert.True(viewModel.HasShapes);
        viewModel.ClearAllCommand.Execute(null);

        Assert.False(store.HasAnyShapes);

        undo.Undo();
        Assert.Single(store.ShapesFor("A"));
        Assert.Single(store.ShapesFor("B"));
    }

    [Fact]
    public void Enable_states_update_after_a_commit_and_after_an_undo()
    {
        var (viewModel, store, undo, _) = Make();
        Assert.False(viewModel.CanUndo);

        undo.Execute(new CommitShapeCommand(store, "A", new RectShape { Style = TestStyle, Bounds = default }));
        Assert.True(viewModel.CanUndo);
        Assert.True(viewModel.HasShapes);

        undo.Undo();
        Assert.False(viewModel.CanUndo);
        Assert.True(viewModel.CanRedo);
        Assert.False(viewModel.HasShapes);
    }

    [Fact]
    public void Selecting_a_tool_updates_the_shared_tool_controller()
    {
        var (viewModel, _, _, tool) = Make();

        viewModel.SelectToolCommand.Execute(Tool.Rectangle);

        Assert.Equal(Tool.Rectangle, tool.CurrentTool);
        Assert.Equal(Tool.Rectangle, viewModel.CurrentTool);
    }

    [Fact]
    public void Selecting_a_color_keeps_the_rest_of_the_style_unchanged()
    {
        var (viewModel, _, _, tool) = Make();
        var newColor = Swatches.All[3];

        viewModel.SelectColorCommand.Execute(newColor);

        Assert.Equal(newColor, tool.CurrentStyle.Color);
        Assert.Equal(TestStyle.Weight, tool.CurrentStyle.Weight);
        Assert.Equal(TestStyle.Opacity, tool.CurrentStyle.Opacity);
        Assert.Equal(TestStyle.FontSize, tool.CurrentStyle.FontSize);
    }

    [Fact]
    public void Toggle_click_through_and_hide_toolbar_drive_the_mode_controller()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle);
        var mode = new ModeController(new NoopModeEffects());
        var viewModel = new ToolbarViewModel(tool, undo, store, mode);

        viewModel.ToggleClickThroughCommand.Execute(null);
        Assert.Equal(AppMode.Drawing, mode.Current);

        viewModel.HideToolbarCommand.Execute(null);
        Assert.Equal(AppMode.Background, mode.Current);
    }

    // Roadmap Scenario 15 (TBR-3) acceptance: "Given the layout is switched, then it updates
    // immediately."
    [Fact]
    public void ToggleLayout_flips_between_horizontal_and_vertical()
    {
        var (viewModel, _, _, _) = Make();
        Assert.Equal(ToolbarLayout.Horizontal, viewModel.Layout);

        viewModel.ToggleLayoutCommand.Execute(null);
        Assert.Equal(ToolbarLayout.Vertical, viewModel.Layout);

        viewModel.ToggleLayoutCommand.Execute(null);
        Assert.Equal(ToolbarLayout.Horizontal, viewModel.Layout);
    }

    // Roadmap Scenario 15 acceptance: "Given ClickThroughWithToolbar and no interaction for the
    // idle time, then the toolbar collapses to a dot." Plan step 5: "dim at once" on entering.
    [Fact]
    public void Entering_click_through_with_toolbar_dims_and_starts_the_idle_timer()
    {
        var (viewModel, mode, timer) = MakeWithFakeIdleTimer();

        mode.Handle(ModeEvent.ShowToolbar); // Background -> Drawing
        mode.Handle(ModeEvent.ToggleClickThrough); // Drawing -> ClickThroughWithToolbar

        Assert.True(viewModel.IsDimmed);
        Assert.False(viewModel.IsCollapsed);
        Assert.Equal(1, timer.RestartCount);
    }

    [Fact]
    public void Idle_timer_elapsing_collapses_the_toolbar_to_a_dot()
    {
        var (viewModel, mode, timer) = MakeWithFakeIdleTimer();
        mode.Handle(ModeEvent.ShowToolbar);
        mode.Handle(ModeEvent.ToggleClickThrough);

        timer.RaiseElapsed();

        Assert.True(viewModel.IsCollapsed);
    }

    [Fact]
    public void A_locked_toolbar_ignores_hover_and_idle_collapse_until_unlocked()
    {
        var (viewModel, mode, timer) = MakeWithFakeIdleTimer();
        mode.Handle(ModeEvent.ShowToolbar);
        mode.Handle(ModeEvent.ToggleClickThrough);
        viewModel.SetInteractionLocked(true);
        var restarts = timer.RestartCount;
        timer.RaiseElapsed();
        viewModel.NotifyActivity();
        Assert.False(viewModel.IsCollapsed);
        Assert.True(viewModel.IsDimmed);
        Assert.Equal(restarts, timer.RestartCount);
        viewModel.SetInteractionLocked(false);
        Assert.Equal(restarts + 1, timer.RestartCount);
        timer.RaiseElapsed();
        Assert.True(viewModel.IsCollapsed);
    }

    // Roadmap Scenario 15 acceptance: "when the pointer hovers it, then it expands."
    [Fact]
    public void NotifyActivity_expands_the_collapsed_toolbar_and_restarts_the_idle_timer()
    {
        var (viewModel, mode, timer) = MakeWithFakeIdleTimer();
        mode.Handle(ModeEvent.ShowToolbar);
        mode.Handle(ModeEvent.ToggleClickThrough);
        timer.RaiseElapsed();
        Assert.True(viewModel.IsCollapsed);

        viewModel.NotifyActivity();

        Assert.False(viewModel.IsCollapsed);
        Assert.False(viewModel.IsDimmed);
        Assert.Equal(2, timer.RestartCount);
    }

    [Fact]
    public void NotifyActivity_outside_click_through_with_toolbar_is_a_noop()
    {
        var (viewModel, _, timer) = MakeWithFakeIdleTimer();

        viewModel.NotifyActivity();

        Assert.Equal(0, timer.RestartCount);
    }

    [Fact]
    public void Leaving_click_through_with_toolbar_undims_and_stops_the_idle_timer()
    {
        var (viewModel, mode, timer) = MakeWithFakeIdleTimer();
        mode.Handle(ModeEvent.ShowToolbar); // Background -> Drawing; also stops the (never-started) timer
        mode.Handle(ModeEvent.ToggleClickThrough);
        timer.RaiseElapsed();
        var stopsSoFar = timer.StopCount;

        mode.Handle(ModeEvent.ToggleClickThrough); // back to Drawing

        Assert.False(viewModel.IsDimmed);
        Assert.False(viewModel.IsCollapsed);
        Assert.Equal(stopsSoFar + 1, timer.StopCount);
    }
}
