using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Application;

public class TrayControllerTests
{
    private sealed class FakeTray : ITrayHost
    {
        public IReadOnlyList<TrayMenuItem> Menu { get; private set; } = [];
        public AppMode Mode { get; private set; }
        public void SetMenu(IReadOnlyList<TrayMenuItem> items) => Menu = items;
        public void SetIconState(AppMode mode) => Mode = mode;
        public event EventHandler? Clicked;
        public event EventHandler<TrayAction>? CommandInvoked;
        public void Click() => Clicked?.Invoke(this, EventArgs.Empty);
        public void Invoke(TrayAction action) => CommandInvoked?.Invoke(this, action);
        public void Dispose() { }
    }

    // contract: C-MODE-1,C-MODE-2,C-MODE-3,C-TRY-2
    [Fact]
    public void Quick_annotate_round_trip_and_escape_keep_toolbar_hidden_and_retain_tool_style()
    {
        var tray = new FakeTray();
        var effects = new RecordingModeEffects();
        var mode = new ModeController(effects);
        var style = Style.Create(Swatches.All[3], 0.4, 9, 48);
        var tool = new ToolController(style) { CurrentTool = Tool.Pen };
        using var controller = new TrayController(tray, mode, () => { }, () => { }, () => { }, () => { });
        mode.Reapply();
        Assert.True(effects.ClickThroughEnabled);
        Assert.False(effects.ToolbarVisible);
        Assert.False(effects.DrawingScopeActive);
        tray.Click();
        Assert.Equal(AppMode.QuickDrawing, mode.Current);
        Assert.False(effects.ToolbarVisible);
        Assert.False(effects.ClickThroughEnabled);
        Assert.True(effects.DrawingScopeActive);
        Assert.Equal(Tool.Pen, tool.CurrentTool);
        Assert.Same(style, tool.CurrentStyle);
        Assert.True(tray.Menu.Single(item => item.Action == TrayAction.QuickAnnotate).Checked);
        tray.Invoke(TrayAction.QuickAnnotate);
        Assert.Equal(AppMode.Background, mode.Current);
        Assert.True(effects.ClickThroughEnabled);
        tray.Click();
        mode.Handle(ModeEvent.Escape);
        Assert.Equal(AppMode.Background, tray.Mode);
        Assert.False(effects.ToolbarVisible);
        controller.Dispose();
        tray.Click();
        Assert.Equal(AppMode.Background, mode.Current);
    }

    [Fact]
    public void Toolbar_shown_from_quick_drawing_returns_to_quick_drawing_when_hidden()
    {
        var tray = new FakeTray();
        var effects = new RecordingModeEffects();
        var mode = new ModeController(effects);
        var shown = 0;
        using var controller = new TrayController(tray, mode, () => shown++, () => { }, () => { }, () => { });
        tray.Click();
        tray.Invoke(TrayAction.ShowToolbar);
        Assert.Equal(AppMode.Drawing, mode.Current);
        Assert.True(effects.ToolbarVisible);
        Assert.Equal(1, shown);
        mode.Handle(ModeEvent.HideToolbar);
        Assert.Equal(AppMode.QuickDrawing, mode.Current);
        Assert.False(effects.ToolbarVisible);
    }

    // contract: C-TRY-1
    [Fact]
    public void Menu_has_all_entry_points_and_modal_lock_blocks_only_drawing_actions()
    {
        var tray = new FakeTray();
        var mode = new ModeController(new RecordingModeEffects());
        var settings = 0;
        var about = 0;
        var quits = 0;
        var blocked = true;
        using var controller = new TrayController(tray, mode, () => { }, () => settings++, () => about++, () => quits++, () => blocked);
        Assert.Equal(Enum.GetValues<TrayAction>(), tray.Menu.Select(item => item.Action));
        tray.Click();
        tray.Invoke(TrayAction.ShowToolbar);
        Assert.Equal(AppMode.Background, mode.Current);
        tray.Invoke(TrayAction.Settings);
        tray.Invoke(TrayAction.About);
        tray.Invoke(TrayAction.Quit);
        Assert.Equal(1, settings);
        Assert.Equal(1, about);
        Assert.Equal(1, quits);
        blocked = false;
        controller.Refresh();
        tray.Click();
        Assert.Equal(AppMode.QuickDrawing, mode.Current);
    }
}