namespace Drona.Wpf.Composition;

using Drona.Core.Abstractions;

// Spec 3.1: side effects ModeController drives on every mode change. Stub for now - real overlay
// click-through / toolbar visibility wiring is Scenario 12 (OVL-2); hotkey scope is Scenario 14;
// frozen background capture is a later scenario still. Lets ModeController/ToolbarViewModel work
// today without pulling those unfinished pieces in early.
public sealed class ModeEffects : IModeEffects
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
