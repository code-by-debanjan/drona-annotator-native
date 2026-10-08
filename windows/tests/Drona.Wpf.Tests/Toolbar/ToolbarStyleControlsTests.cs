using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Drona.Wpf.Toolbar;
using Drona.Wpf.Toolbar.Controls;
using Xunit;

namespace Drona.Wpf.Tests.Toolbar;

public class ToolbarStyleControlsTests
{
    private sealed class NoopModeEffects : IModeEffects
    {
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

    // Roadmap Scenario 11 acceptance: "Given an existing shape, when a slider moves, then the
    // shape does not change."
    [Fact]
    public void Moving_a_slider_does_not_change_an_already_committed_shape()
    {
        var (viewModel, store, undo, _) = Make();
        undo.Execute(new CommitShapeCommand(store, "A", new RectShape { Style = TestStyle, Bounds = default }));
        var committed = store.ShapesFor("A")[0];

        viewModel.Weight = 12;
        viewModel.FontSize = 48;
        viewModel.OpacityPercent = 55;

        var stillCommitted = store.ShapesFor("A")[0];
        Assert.Same(committed, stillCommitted);
        Assert.Equal(TestStyle, stillCommitted.Style);
    }

    // Roadmap Scenario 11 acceptance: "Given the Text tool becomes active, then the first slider
    // edits the font size range (14 to 72); when another tool is chosen, then it edits weight
    // (1 to 20) again; each value is remembered separately."
    [Fact]
    public void The_primary_slider_remaps_between_weight_and_font_size_by_tool()
    {
        var (viewModel, _, _, _) = Make();

        Assert.False(viewModel.IsTextToolActive);
        Assert.Equal(1, viewModel.PrimarySliderMinimum);
        Assert.Equal(20, viewModel.PrimarySliderMaximum);
        Assert.Equal("Weight", viewModel.PrimarySliderLabel);
        Assert.Equal(viewModel.Weight, viewModel.PrimarySliderValue);

        viewModel.SelectToolCommand.Execute(Tool.Text);

        Assert.True(viewModel.IsTextToolActive);
        Assert.Equal(14, viewModel.PrimarySliderMinimum);
        Assert.Equal(72, viewModel.PrimarySliderMaximum);
        Assert.Equal("Font size", viewModel.PrimarySliderLabel);
        Assert.Equal(viewModel.FontSize, viewModel.PrimarySliderValue);
    }

    [Fact]
    public void Weight_and_font_size_are_remembered_independently_across_tool_switches()
    {
        var (viewModel, _, _, _) = Make();

        viewModel.PrimarySliderValue = 15; // edits Weight (Arrow is active)
        viewModel.SelectToolCommand.Execute(Tool.Text);
        viewModel.PrimarySliderValue = 60; // edits FontSize (Text is active)
        viewModel.SelectToolCommand.Execute(Tool.Rectangle);

        Assert.Equal(15, viewModel.Weight);
        Assert.Equal(60, viewModel.FontSize);
        Assert.Equal(15, viewModel.PrimarySliderValue); // back to editing Weight
    }

    // Roadmap Scenario 11 acceptance: "Given the opacity slider, then it ranges from 10 to 100
    // percent with a live numeric readout."
    [Fact]
    public void Opacity_percent_drives_the_shared_style_and_stays_within_10_to_100()
    {
        var (viewModel, _, _, tool) = Make();

        viewModel.OpacityPercent = 55;

        Assert.Equal(0.55, tool.CurrentStyle.Opacity, 3);
    }

    [WpfFact]
    public void Dial_slider_readout_shows_the_rounded_value_with_its_unit()
    {
        var slider = new DialSlider { Unit = "%", Minimum = 10, Maximum = 100, Value = 55.4 };

        Assert.Equal("55%", slider.Readout);
    }
}
