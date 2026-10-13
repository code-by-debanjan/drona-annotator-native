namespace Drona.Core.Application;

// Scenario 32: with per-display undo on, a shortcut acts on the display under the pointer, and a
// toolbar button (or an unknown pointer) acts on the display that holds the toolbar.
public static class UndoTargetResolver
{
    public static string Resolve(string? pointerDisplayId, string toolbarDisplayId) =>
        string.IsNullOrEmpty(pointerDisplayId) ? toolbarDisplayId : pointerDisplayId;
}
