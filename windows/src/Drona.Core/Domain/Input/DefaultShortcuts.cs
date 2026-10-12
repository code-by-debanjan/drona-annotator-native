namespace Drona.Core.Domain.Input;

// Spec 3.6 "Windows default" column. Null means unassigned.
public static class DefaultShortcuts
{
    public static IReadOnlyDictionary<AppAction, KeyCombo?> Windows { get; } = new Dictionary<AppAction, KeyCombo?>
    {
        [AppAction.ToolArrow] = new KeyCombo(ModifierKeys.None, KeyCode.A),
        [AppAction.ToolRectangle] = new KeyCombo(ModifierKeys.None, KeyCode.R),
        [AppAction.ToolEllipse] = new KeyCombo(ModifierKeys.None, KeyCode.C),
        [AppAction.ToolPen] = new KeyCombo(ModifierKeys.None, KeyCode.P),
        [AppAction.ToolText] = new KeyCombo(ModifierKeys.None, KeyCode.T),
        [AppAction.ToolSelect] = new KeyCombo(ModifierKeys.None, KeyCode.E),
        [AppAction.DeleteSelected] = null,
        [AppAction.SelectColor1] = new KeyCombo(ModifierKeys.None, KeyCode.D1),
        [AppAction.SelectColor2] = new KeyCombo(ModifierKeys.None, KeyCode.D2),
        [AppAction.SelectColor3] = new KeyCombo(ModifierKeys.None, KeyCode.D3),
        [AppAction.SelectColor4] = new KeyCombo(ModifierKeys.None, KeyCode.D4),
        [AppAction.SelectColor5] = null,
        [AppAction.SelectColor6] = null,
        [AppAction.SelectColor7] = null,
        [AppAction.SelectColor8] = null,
        [AppAction.Undo] = new KeyCombo(ModifierKeys.Ctrl, KeyCode.Z),
        [AppAction.Redo] = new KeyCombo(ModifierKeys.Ctrl | ModifierKeys.Shift, KeyCode.Z),
        [AppAction.ClearAll] = new KeyCombo(ModifierKeys.Ctrl | ModifierKeys.Shift, KeyCode.Delete),
        [AppAction.ToggleLayout] = new KeyCombo(ModifierKeys.Ctrl | ModifierKeys.Shift, KeyCode.L),
        [AppAction.ToggleFrozenBackground] = null,
        [AppAction.RefreshBackground] = null,
        [AppAction.ExitDrawing] = new KeyCombo(ModifierKeys.None, KeyCode.Escape),
        [AppAction.ToggleClickThrough] = new KeyCombo(ModifierKeys.Ctrl | ModifierKeys.Shift, KeyCode.A),
        [AppAction.QuickAnnotate] = null,
        [AppAction.OpenSettings] = new KeyCombo(ModifierKeys.Ctrl, KeyCode.Comma),
    };
}
