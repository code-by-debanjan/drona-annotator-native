using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Input;
using Drona.Core.Domain.Style;
using Drona.Wpf.Composition;
using Drona.Wpf.Toolbar;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;

namespace Drona.Wpf.Tests.Composition;

// Roadmap Scenario 14 (KEY-2): routes a hotkey press (AppAction) to the same effect a toolbar click
// causes.
public class HotkeyActionRouterTests
{
    private static (HotkeyActionRouter Router, ToolController Tool, UndoCoordinator Undo, DisplayCanvasStore Store, ModeController Mode)
        MakeRouter()
    {
        var tool = new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24));
        var undo = new UndoCoordinator();
        var store = new DisplayCanvasStore();
        var mode = new ModeController(new ModeEffects());
        var toolbar = new ToolbarViewModel(tool, undo, store, mode);
        return (new HotkeyActionRouter(toolbar, mode), tool, undo, store, mode);
    }

    private static (HotkeyActionRouter Router, ToolbarViewModel Toolbar) MakeRouterWithToolbar()
    {
        var tool = new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24));
        var undo = new UndoCoordinator();
        var store = new DisplayCanvasStore();
        var mode = new ModeController(new ModeEffects());
        var toolbar = new ToolbarViewModel(tool, undo, store, mode);
        return (new HotkeyActionRouter(toolbar, mode), toolbar);
    }

    [Theory]
    [InlineData(AppAction.ToolArrow, Tool.Arrow)]
    [InlineData(AppAction.ToolRectangle, Tool.Rectangle)]
    [InlineData(AppAction.ToolEllipse, Tool.Ellipse)]
    [InlineData(AppAction.ToolPen, Tool.Pen)]
    [InlineData(AppAction.ToolText, Tool.Text)]
    public void Tool_actions_select_the_matching_tool(AppAction action, Tool expected)
    {
        var (router, tool, _, _, _) = MakeRouter();

        router.Handle(action);

        Assert.Equal(expected, tool.CurrentTool);
    }

    [Fact]
    public void Color_actions_select_the_matching_swatch()
    {
        var (router, tool, _, _, _) = MakeRouter();

        router.Handle(AppAction.SelectColor2);

        Assert.Equal(Swatches.All[1], tool.CurrentStyle.Color);
    }

    [Fact]
    public void Undo_action_undoes_the_most_recent_command()
    {
        var (router, _, undo, store, _) = MakeRouter();
        undo.Execute(new ClearAllCommand(store));
        Assert.True(undo.CanUndo);

        router.Handle(AppAction.Undo);

        Assert.False(undo.CanUndo);
        Assert.True(undo.CanRedo);
    }

    [Fact]
    public void Toggle_click_through_action_drives_the_mode_controller()
    {
        var (router, _, _, _, mode) = MakeRouter();
        mode.Handle(ModeEvent.ShowToolbar);

        router.Handle(AppAction.ToggleClickThrough);

        Assert.Equal(AppMode.ClickThroughWithToolbar, mode.Current);
    }

    [Fact]
    public void Quick_annotate_action_drives_the_mode_controller()
    {
        var (router, _, _, _, mode) = MakeRouter();

        router.Handle(AppAction.QuickAnnotate);

        Assert.Equal(AppMode.QuickDrawing, mode.Current);
        router.Handle(AppAction.QuickAnnotate);
        Assert.Equal(AppMode.Background, mode.Current);
        router.Handle(AppAction.QuickAnnotate);
        router.Handle(AppAction.ExitDrawing);
        Assert.Equal(AppMode.Background, mode.Current);
    }

    [Fact]
    public void Exit_drawing_action_sends_escape_to_the_mode_controller()
    {
        var (router, _, _, _, mode) = MakeRouter();
        mode.Handle(ModeEvent.QuickAnnotate);

        router.Handle(AppAction.ExitDrawing);

        Assert.Equal(AppMode.Background, mode.Current);
    }

    [Fact]
    public void Toggle_layout_action_flips_the_toolbar_layout()
    {
        var (router, toolbar) = MakeRouterWithToolbar();

        Assert.Equal(Drona.Core.Application.ToolbarLayout.Horizontal, toolbar.Layout);

        router.Handle(AppAction.ToggleLayout);

        Assert.Equal(Drona.Core.Application.ToolbarLayout.Vertical, toolbar.Layout);
    }

    [Fact]
    public void Frozen_background_actions_use_the_toolbar_commands()
    {
        var (router, toolbar) = MakeRouterWithToolbar();
        var refreshed = 0;
        toolbar.RefreshBackgroundRequested += () => refreshed++;
        Assert.True(toolbar.FrozenBackground);
        router.Handle(AppAction.ToggleFrozenBackground);
        Assert.False(toolbar.FrozenBackground);
        router.Handle(AppAction.RefreshBackground);
        Assert.Equal(1, refreshed);
        router.Handle(AppAction.OpenSettings); // must not throw
    }

    // Tool options popup spec FR-9: while the popup is open, every toolbar/global shortcut is
    // ignored except Esc, which closes the popup instead of its usual action (ExitDrawing).
    [Fact]
    public void While_locked_every_action_except_escape_is_ignored()
    {
        var (router, tool, _, _, _) = MakeRouter();
        var gate = new ToolbarGate();
        var toolOptions = new ToolOptionsController(gate);
        var lockedRouter = new HotkeyActionRouter(new ToolbarViewModel(tool, new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new ModeEffects())), new ModeController(new ModeEffects()), gate, toolOptions);
        toolOptions.Open(Tool.Arrow);

        lockedRouter.Handle(AppAction.ToolRectangle);

        Assert.Equal(Tool.Arrow, tool.CurrentTool); // unchanged - the lock blocked it

        Assert.True(toolOptions.IsOpen);
        lockedRouter.Handle(AppAction.ExitDrawing);

        Assert.False(toolOptions.IsOpen); // Escape closed the popup instead of exiting drawing
    }
}
