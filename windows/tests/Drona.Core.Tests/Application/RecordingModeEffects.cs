using Drona.Core.Abstractions;

namespace Drona.Core.Tests.Application;

public sealed class RecordingModeEffects : IModeEffects
{
    public bool ClickThroughEnabled { get; private set; }

    public bool ToolbarVisible { get; private set; }

    public bool DrawingScopeActive { get; private set; }

    public bool FrozenBackgroundActive { get; private set; }

    public int ApplyCount { get; private set; }

    public void SetOverlaysClickThrough(bool enabled)
    {
        ClickThroughEnabled = enabled;
        ApplyCount++;
    }

    public void SetToolbarVisible(bool visible) => ToolbarVisible = visible;

    public void SetHotkeyScopeActive(HotkeyScope scope, bool active)
    {
        if (scope == HotkeyScope.Drawing)
        {
            DrawingScopeActive = active;
        }
    }

    public void BeginFrozenBackgroundCapture() => FrozenBackgroundActive = true;

    public void ReleaseFrozenBackground() => FrozenBackgroundActive = false;
}
