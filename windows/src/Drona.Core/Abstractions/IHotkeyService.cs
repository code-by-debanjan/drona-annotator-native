using Drona.Core.Domain.Input;

namespace Drona.Core.Abstractions;

public enum HotkeyResult
{
    Ok,
    AlreadyInUse,
    Failed,
}

// Spec 5.4.5 / Roadmap Scenario 14 (KEY-2): real global hotkeys, scoped so a Drawing-only binding
// never hijacks a key while Drona is Background or ClickThroughWithToolbar (decision D9).
public interface IHotkeyService
{
    HotkeyResult Register(AppAction action, KeyCombo combo, HotkeyScope scope);

    void Unregister(AppAction action);

    void SetScopeActive(HotkeyScope scope, bool active);

    // Scenario 19: the shortcut editor suspends every registration while it records a combo, so
    // pressing that combo does not also trigger its old action.
    void SuspendAll();

    void ResumeAll();

    event EventHandler<AppAction>? Pressed;
}
