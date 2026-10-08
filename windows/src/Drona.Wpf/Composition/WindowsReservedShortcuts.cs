using Drona.Core.Domain.Input;

namespace Drona.Wpf.Composition;

// Spec 3.6: Windows reserved combos (Alt+F4, Alt+Tab, Win+*, Ctrl+Alt+Del) passed into
// Drona.Core.Application.Shortcuts.ShortcutValidator, which has no OS knowledge of its own.
public static class WindowsReservedShortcuts
{
    private static readonly KeyCombo AltF4 = new(ModifierKeys.Alt, KeyCode.F4);
    private static readonly KeyCombo AltTab = new(ModifierKeys.Alt, KeyCode.Tab);
    private static readonly KeyCombo CtrlAltDelete = new(ModifierKeys.Ctrl | ModifierKeys.Alt, KeyCode.Delete);

    public static bool IsReserved(KeyCombo combo) =>
        combo.Modifiers.HasFlag(ModifierKeys.Win) || combo == AltF4 || combo == AltTab || combo == CtrlAltDelete;
}
