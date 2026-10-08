using Drona.Core.Abstractions;
using Drona.Core.Domain.Input;

namespace Drona.Core.Application.Shortcuts;

// Spec 3.6: Always for Quick Annotate and the click-through toggle, Drawing for everything else.
public static class ShortcutScopes
{
    public static HotkeyScope For(AppAction action) => action switch
    {
        AppAction.QuickAnnotate or AppAction.ToggleClickThrough => HotkeyScope.Always,
        _ => HotkeyScope.Drawing,
    };
}
