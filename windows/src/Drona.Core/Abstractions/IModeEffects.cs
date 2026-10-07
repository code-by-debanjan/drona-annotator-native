namespace Drona.Core.Abstractions;

// Spec 3.1: the side effects ModeController drives on every mode change. Implemented in Drona.Wpf
// once overlays (Scenario 8, done), the toolbar (Scenario 10), hotkeys (Scenario 11) and frozen
// background capture exist to back each method; this scenario only owns the state machine itself.
public interface IModeEffects
{
    void SetOverlaysClickThrough(bool enabled);

    void SetToolbarVisible(bool visible);

    void SetHotkeyScopeActive(HotkeyScope scope, bool active);

    void BeginFrozenBackgroundCapture();

    void ReleaseFrozenBackground();
}
