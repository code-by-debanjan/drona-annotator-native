using System.Text.Json;
using Drona.Core.Application;
using Xunit;

namespace Drona.Core.Tests.Application;

public class ModeControllerTests
{
    // contract: C-MODE-1,C-MODE-2
    [Fact]
    public void Matches_every_shared_mode_transition_and_effects_vector()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("mode-transitions.json")));
        var effectsByMode = document.RootElement.GetProperty("effects");

        foreach (var transition in document.RootElement.GetProperty("transitions").EnumerateArray())
        {
            var from = Enum.Parse<AppMode>(transition.GetProperty("from").GetString()!);
            var modeEvent = Enum.Parse<ModeEvent>(transition.GetProperty("event").GetString()!);
            var toRaw = transition.GetProperty("to").GetString()!;

            var effects = new RecordingModeEffects();
            var controller = new ModeController(effects);
            DriveFromBackground(controller, from);

            // DriveFromBackground always reaches Drawing/ClickThroughWithToolbar directly from
            // Background, so "modeBeforeToolbar" resolves to Background for every vector row here.
            var expectedTo = toRaw == "modeBeforeToolbar" ? AppMode.Background : Enum.Parse<AppMode>(toRaw);

            controller.Handle(modeEvent);

            Assert.Equal(expectedTo, controller.Current);
            AssertEffectsMatch(effectsByMode.GetProperty(expectedTo.ToString()), effects);
        }
    }

    // contract: C-MODE-3
    [Fact]
    public void Hiding_the_toolbar_shown_from_quick_drawing_returns_to_quick_drawing()
    {
        var controller = new ModeController(new RecordingModeEffects());
        controller.Handle(ModeEvent.QuickAnnotate); // Background -> QuickDrawing
        controller.Handle(ModeEvent.ShowToolbar); // QuickDrawing -> Drawing

        controller.Handle(ModeEvent.HideToolbar);

        Assert.Equal(AppMode.QuickDrawing, controller.Current);
    }

    [Fact]
    public void Hiding_the_toolbar_shown_from_background_returns_to_background()
    {
        var controller = new ModeController(new RecordingModeEffects());
        controller.Handle(ModeEvent.ShowToolbar); // Background -> Drawing

        controller.Handle(ModeEvent.HideToolbar);

        Assert.Equal(AppMode.Background, controller.Current);
    }

    [Fact]
    public void Toggling_click_through_while_the_toolbar_is_shown_does_not_lose_the_remembered_mode()
    {
        var controller = new ModeController(new RecordingModeEffects());
        controller.Handle(ModeEvent.QuickAnnotate); // Background -> QuickDrawing
        controller.Handle(ModeEvent.ShowToolbar); // QuickDrawing -> Drawing
        controller.Handle(ModeEvent.ToggleClickThrough); // Drawing -> ClickThroughWithToolbar
        controller.Handle(ModeEvent.ToggleClickThrough); // ClickThroughWithToolbar -> Drawing

        controller.Handle(ModeEvent.HideToolbar);

        Assert.Equal(AppMode.QuickDrawing, controller.Current);
    }

    // contract: C-MODE-2
    [Fact]
    public void Reapply_applies_the_current_states_effects_again()
    {
        var effects = new RecordingModeEffects();
        var controller = new ModeController(effects);
        controller.Handle(ModeEvent.ShowToolbar); // Background -> Drawing
        var countAfterHandle = effects.ApplyCount;

        controller.Reapply();

        Assert.Equal(AppMode.Drawing, controller.Current);
        Assert.True(effects.ApplyCount > countAfterHandle);
        Assert.False(effects.ClickThroughEnabled);
        Assert.True(effects.ToolbarVisible);
    }

    [Fact]
    public void An_event_with_no_defined_transition_is_ignored()
    {
        var effects = new RecordingModeEffects();
        var controller = new ModeController(effects);

        controller.Handle(ModeEvent.HideToolbar); // Background has no HideToolbar transition

        Assert.Equal(AppMode.Background, controller.Current);
        Assert.Equal(0, effects.ApplyCount);
    }

    private static void DriveFromBackground(ModeController controller, AppMode target)
    {
        switch (target)
        {
            case AppMode.Background:
                break;
            case AppMode.QuickDrawing:
                controller.Handle(ModeEvent.QuickAnnotate);
                break;
            case AppMode.Drawing:
                controller.Handle(ModeEvent.ShowToolbar);
                break;
            case AppMode.ClickThroughWithToolbar:
                controller.Handle(ModeEvent.ShowToolbar);
                controller.Handle(ModeEvent.ToggleClickThrough);
                break;
        }
    }

    private static void AssertEffectsMatch(JsonElement expected, RecordingModeEffects actual)
    {
        Assert.Equal(expected.GetProperty("clickThrough").GetBoolean(), actual.ClickThroughEnabled);
        Assert.Equal(expected.GetProperty("toolbar").GetBoolean(), actual.ToolbarVisible);
        Assert.Equal(expected.GetProperty("drawingScope").GetBoolean(), actual.DrawingScopeActive);
        Assert.Equal(expected.GetProperty("frozenBackground").GetBoolean(), actual.FrozenBackgroundActive);
    }
}
