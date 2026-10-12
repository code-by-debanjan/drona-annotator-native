namespace Drona.Core.Domain.Input;

// Spec 3.6: every shortcutable action, Drawing-scope and Always-scope alike.
public enum AppAction
{
    ToolArrow,
    ToolRectangle,
    ToolEllipse,
    ToolPen,
    ToolText,
    ToolSelect,
    DeleteSelected,
    SelectColor1,
    SelectColor2,
    SelectColor3,
    SelectColor4,
    SelectColor5,
    SelectColor6,
    SelectColor7,
    SelectColor8,
    Undo,
    Redo,
    ClearAll,
    ToggleLayout,
    ToggleFrozenBackground,
    RefreshBackground,
    ExitDrawing,
    ToggleClickThrough,
    QuickAnnotate,
    OpenSettings,
}
