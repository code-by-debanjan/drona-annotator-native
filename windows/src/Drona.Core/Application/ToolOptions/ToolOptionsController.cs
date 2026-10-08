namespace Drona.Core.Application.ToolOptions;

// Tool options popup spec §5.1/§7.1/§7.5: owns the open/closed state machine and is the only place
// that locks/unlocks the ToolbarGate. The WPF layer subscribes to Opened/Closed to actually
// show/hide/position the real popup window and apply the locked-toolbar visuals - this class knows
// nothing about windows, placement, or pixels.
public sealed class ToolOptionsController(ToolbarGate gate)
{
    public Tool? OpenFor { get; private set; }

    public bool IsOpen => OpenFor is not null;

    public event Action<Tool>? Opened;

    public event Action? Closed;

    public event Action? BlockedClickCue;

    // FR-1/FR-2: a single click never opens the popup; only a genuine second click on the SAME
    // tool button does (the caller is expected to already have selected the tool on click 1).
    public void OnToolPointerUp(Tool tool, int clickCount)
    {
        if (clickCount == 2)
        {
            Open(tool);
        }
    }

    // §5.3: F4/Alt+Down on a focused tool button opens the popup without needing a double click.
    public void OnKeyboardOpenRequested(Tool tool) => Open(tool);

    public void OnCloseCrossClicked() => Close();

    public void OnEscape() => Close();

    public void OnAppDeactivated() => Close();

    public void OnDisplayChanged() => Close();

    // §5.1/open question 3: the press is not swallowed - it closes the popup AND starts the stroke
    // in the same gesture. The caller (ToolController) raises this before beginning the drag.
    public void OnCanvasPointerDown() => Close();

    // FR-12: a click on the (hit-test-shielded) locked toolbar does nothing except cue the popup.
    public void OnBlockedToolbarClick() => BlockedClickCue?.Invoke();

    public void Open(Tool tool)
    {
        if (gate.IsLocked || IsOpen)
        {
            return;
        }

        try
        {
            // §7.5 rule 1: lock BEFORE the popup is shown.
            gate.Lock(tool);
            OpenFor = tool;
            Opened?.Invoke(tool);
        }
        catch
        {
            // FR-17 failsafe: if anything in the show path throws, never leave the toolbar locked.
            ForceClose();
            throw;
        }
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        OpenFor = null;

        // §7.5 rule 1: hide the popup (via the synchronous Closed handler) BEFORE unlocking.
        Closed?.Invoke();
        gate.Unlock();
    }

    // FR-17 failsafe entry point for the WPF layer: call this if the popup window is ever found to
    // be invisible/destroyed while the gate still reports locked.
    public void ForceClose()
    {
        OpenFor = null;
        Closed?.Invoke();
        gate.Unlock();
    }
}
