using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Displays;
using Drona.Wpf.Settings;
using Xunit;

namespace Drona.Wpf.Tests.Settings;

// Roadmap Scenario 34: Settings > Whiteboard - pick a display, open the board, change its color.
public class WhiteboardSettingsViewModelTests
{
    private sealed class Displays(params DisplayInfo[] displays) : IDisplayService
    {
        public List<DisplayInfo> Items { get; } = [.. displays];
        public event EventHandler? DisplaysChanged { add { } remove { } }
        public IReadOnlyList<DisplayInfo> GetDisplays() => Items;
    }

    private sealed class NoEffects : IModeEffects
    {
        public void SetOverlaysClickThrough(bool enabled) { }
        public void SetToolbarVisible(bool visible) { }
        public void SetHotkeyScopeActive(HotkeyScope scope, bool active) { }
        public void BeginFrozenBackgroundCapture() { }
        public void ReleaseFrozenBackground() { }
    }

    private static readonly DisplayInfo Primary = new("p", "Display 1", new PixelRect(0, 0, 1920, 1080), 1.5, true);
    private static readonly DisplayInfo Second = new("s", "Display 2", new PixelRect(1920, 0, 2560, 864), 1.25, false);

    private static (WhiteboardSettingsViewModel Model, WhiteboardController Board, Displays Displays, ModeController Mode) Make(
        string toolbarDisplay = "p", Func<string, string?>? pick = null, params DisplayInfo[] displays)
    {
        var list = new Displays(displays.Length == 0 ? [Primary, Second] : displays);
        var mode = new ModeController(new NoEffects());
        var board = new WhiteboardController(mode, () => list.Items.Select(display => display.Id).ToArray());
        return (new WhiteboardSettingsViewModel(board, list, () => toolbarDisplay, pick), board, list, mode);
    }

    [Fact]
    public void Lists_every_monitor_with_primary_and_toolbar_hints_and_selects_the_toolbars_display()
    {
        var (model, _, _, _) = Make(toolbarDisplay: "s");

        Assert.Equal(["Display 1 (Primary)", "Display 2 (Toolbar is here)"], model.Displays.Select(choice => choice.Label));
        Assert.Equal("s", model.SelectedDisplay!.Id);
    }

    [Fact]
    public void A_single_display_has_no_toolbar_hint()
    {
        var (model, _, _, _) = Make("p", null, Primary);

        Assert.Equal(["Display 1 (Primary)"], model.Displays.Select(choice => choice.Label));
    }

    // contract: C-WB-1
    [Fact]
    public void Open_board_opens_on_the_selected_display_only_and_reports_it()
    {
        var (model, board, _, mode) = Make();
        string? opened = null;
        model.BoardOpened += id => opened = id;
        model.SelectedDisplay = model.Displays.Single(choice => choice.Id == "s");

        Assert.True(model.OpenBoardCommand.CanExecute(null));
        model.OpenBoardCommand.Execute(null);

        Assert.Equal("s", board.DisplayId);
        Assert.Equal("s", opened);
        Assert.True(model.IsBoardOpen);
        Assert.Equal(AppMode.Drawing, mode.Current);
        Assert.Equal(string.Empty, model.Status);
    }

    // contract: C-WB-2
    [Fact]
    public void Opening_again_on_another_display_moves_the_board()
    {
        var (model, board, _, _) = Make();
        model.SelectedDisplay = model.Displays[0];
        model.OpenBoardCommand.Execute(null);

        model.SelectedDisplay = model.Displays[1];
        model.OpenBoardCommand.Execute(null);

        Assert.Equal("s", board.DisplayId);
    }

    [Fact]
    public void A_selected_display_that_was_unplugged_is_refused_with_a_message_and_the_list_refreshes()
    {
        var (model, board, displays, _) = Make();
        model.SelectedDisplay = model.Displays.Single(choice => choice.Id == "s");
        displays.Items.Remove(Second);

        model.OpenBoardCommand.Execute(null);

        Assert.False(board.IsOpen);
        Assert.Contains("no longer connected", model.Status);
        Assert.Equal(["p"], model.Displays.Select(choice => choice.Id));
        Assert.Equal("p", model.SelectedDisplay!.Id);
    }

    [Fact]
    public void Close_board_closes_it_and_a_refresh_keeps_the_users_selection()
    {
        var (model, board, _, _) = Make();
        model.SelectedDisplay = model.Displays[1];
        model.OpenBoardCommand.Execute(null);

        model.CloseBoardCommand.Execute(null);
        model.Refresh();

        Assert.False(board.IsOpen);
        Assert.False(model.IsBoardOpen);
        Assert.Equal("s", model.SelectedDisplay!.Id);
    }

    [Fact]
    public void The_color_picker_and_presets_change_the_board_color_and_a_cancelled_picker_changes_nothing()
    {
        string? initial = null;
        var next = "#123456";
        var (model, board, _, _) = Make(pick: current => { initial = current; return next; });

        model.ChooseColorCommand.Execute(null);

        Assert.Equal("#FFFFFF", initial);
        Assert.Equal("#123456", board.Color);
        Assert.Equal("#123456", model.BoardColor);

        next = null!;
        model.ChooseColorCommand.Execute(null);
        Assert.Equal("#123456", board.Color);

        model.ApplyPresetCommand.Execute("#1F3D2B");
        Assert.Equal("#1F3D2B", board.Color);
        Assert.Contains(WhiteboardSettingsViewModel.Presets, preset => preset.Name == "Chalkboard" && preset.Hex == "#1F3D2B");
    }

    [Fact]
    public void Without_a_whiteboard_controller_the_tab_is_unavailable_and_inert()
    {
        var model = new WhiteboardSettingsViewModel(null, new Displays(Primary));

        Assert.False(model.IsAvailable);
        Assert.False(model.OpenBoardCommand.CanExecute(null));
        model.ChooseColorCommand.Execute(null);
        model.CloseBoardCommand.Execute(null);
        Assert.False(model.IsBoardOpen);
    }
}
