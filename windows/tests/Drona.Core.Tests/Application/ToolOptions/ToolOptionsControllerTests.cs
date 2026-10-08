using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Xunit;

namespace Drona.Core.Tests.Application.ToolOptions;

// Tool options popup spec §5.1/§7.1/§7.5: the state machine. FR numbers below refer to that spec.
public class ToolOptionsControllerTests
{
    private static (ToolOptionsController Controller, ToolbarGate Gate) Make()
    {
        var gate = new ToolbarGate();
        return (new ToolOptionsController(gate), gate);
    }

    // FR-2: a double click (ClickCount 2) opens the popup for that tool.
    [Fact]
    public void A_second_click_opens_the_popup_and_locks_the_gate()
    {
        var (controller, gate) = Make();

        controller.OnToolPointerUp(Tool.Rectangle, clickCount: 2);

        Assert.True(controller.IsOpen);
        Assert.Equal(Tool.Rectangle, controller.OpenFor);
        Assert.True(gate.IsLocked);
        Assert.Equal(Tool.Rectangle, gate.OwnerTool);
    }

    // FR-1: a single click never opens the popup.
    [Fact]
    public void A_single_click_does_not_open_the_popup()
    {
        var (controller, gate) = Make();

        controller.OnToolPointerUp(Tool.Rectangle, clickCount: 1);

        Assert.False(controller.IsOpen);
        Assert.False(gate.IsLocked);
    }

    [Fact]
    public void Opened_fires_with_the_tool_that_was_double_clicked()
    {
        var (controller, _) = Make();
        Tool? opened = null;
        controller.Opened += t => opened = t;

        controller.OnToolPointerUp(Tool.Text, clickCount: 2);

        Assert.Equal(Tool.Text, opened);
    }

    // §7.5 rule 4: re-entrancy - opening again while already open is a no-op.
    [Fact]
    public void Opening_again_while_already_open_is_a_noop()
    {
        var (controller, _) = Make();
        controller.OnToolPointerUp(Tool.Arrow, clickCount: 2);
        var openedCount = 0;
        controller.Opened += _ => openedCount++;

        controller.OnToolPointerUp(Tool.Text, clickCount: 2);

        Assert.Equal(Tool.Arrow, controller.OpenFor); // unchanged
        Assert.Equal(0, openedCount);
    }

    [Theory]
    [InlineData(0)] // OnCloseCrossClicked
    [InlineData(1)] // OnEscape
    [InlineData(2)] // OnAppDeactivated
    [InlineData(3)] // OnDisplayChanged
    [InlineData(4)] // OnCanvasPointerDown
    public void Every_close_trigger_closes_the_popup_and_unlocks_the_gate(int trigger)
    {
        var (controller, gate) = Make();
        controller.Open(Tool.Arrow);

        Action act = trigger switch
        {
            0 => controller.OnCloseCrossClicked,
            1 => controller.OnEscape,
            2 => controller.OnAppDeactivated,
            3 => controller.OnDisplayChanged,
            _ => controller.OnCanvasPointerDown,
        };
        act();

        Assert.False(controller.IsOpen);
        Assert.Null(controller.OpenFor);
        Assert.False(gate.IsLocked);
    }

    // §7.5 rule 1: hide (Closed) must fire BEFORE the gate unlocks, in the same call.
    [Fact]
    public void Close_raises_Closed_before_unlocking_the_gate()
    {
        var (controller, gate) = Make();
        controller.Open(Tool.Arrow);
        var gateWasLockedWhenClosedFired = false;
        controller.Closed += () => gateWasLockedWhenClosedFired = gate.IsLocked;

        controller.Close();

        Assert.True(gateWasLockedWhenClosedFired);
        Assert.False(gate.IsLocked);
    }

    [Fact]
    public void Closing_again_while_already_closed_is_a_noop()
    {
        var (controller, _) = Make();
        var closedCount = 0;
        controller.Closed += () => closedCount++;

        controller.Close();

        Assert.Equal(0, closedCount);
    }

    // FR-12: a click on the locked toolbar cues the popup instead of doing anything.
    [Fact]
    public void OnBlockedToolbarClick_raises_BlockedClickCue()
    {
        var (controller, _) = Make();
        controller.Open(Tool.Arrow);
        var cued = 0;
        controller.BlockedClickCue += () => cued++;

        controller.OnBlockedToolbarClick();

        Assert.Equal(1, cued);
    }

    // FR-17 failsafe: a throwing Opened subscriber must never leave the toolbar locked.
    [Fact]
    public void A_throwing_Opened_subscriber_still_force_unlocks_the_gate()
    {
        var (controller, gate) = Make();
        controller.Opened += _ => throw new InvalidOperationException("popup failed to show");

        Assert.Throws<InvalidOperationException>(() => controller.Open(Tool.Arrow));

        Assert.False(gate.IsLocked);
        Assert.False(controller.IsOpen);
    }

    // §5.3: F4/Alt+Down on a focused tool button opens the popup without a double click.
    [Fact]
    public void OnKeyboardOpenRequested_opens_the_popup()
    {
        var (controller, gate) = Make();

        controller.OnKeyboardOpenRequested(Tool.Ellipse);

        Assert.True(controller.IsOpen);
        Assert.Equal(Tool.Ellipse, gate.OwnerTool);
    }
}
