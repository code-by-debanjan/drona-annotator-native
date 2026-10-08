using Drona.Core.Application;
using Drona.Core.Domain.Input;
using Drona.Core.Domain.Style;
using Drona.Wpf.Toolbar;

namespace Drona.Wpf.Composition;

// Roadmap Scenario 14 (KEY-2): routes a global hotkey press to the same effect a toolbar click
// would cause, through ToolbarViewModel so tool/color selection stays in sync with its UI state.
// AppAction.ToggleFrozenBackground, RefreshBackground and OpenSettings have no effect yet - they
// are wired in the scenarios that build the feature they belong to (later, later, 19).
public sealed class HotkeyActionRouter(ToolbarViewModel toolbar, ModeController mode)
{
    public void Handle(AppAction action)
    {
        switch (action)
        {
            case AppAction.ToolArrow: toolbar.SelectToolCommand.Execute(Tool.Arrow); break;
            case AppAction.ToolRectangle: toolbar.SelectToolCommand.Execute(Tool.Rectangle); break;
            case AppAction.ToolEllipse: toolbar.SelectToolCommand.Execute(Tool.Ellipse); break;
            case AppAction.ToolPen: toolbar.SelectToolCommand.Execute(Tool.Pen); break;
            case AppAction.ToolText: toolbar.SelectToolCommand.Execute(Tool.Text); break;
            case AppAction.SelectColor1: toolbar.SelectColorCommand.Execute(Swatches.All[0]); break;
            case AppAction.SelectColor2: toolbar.SelectColorCommand.Execute(Swatches.All[1]); break;
            case AppAction.SelectColor3: toolbar.SelectColorCommand.Execute(Swatches.All[2]); break;
            case AppAction.SelectColor4: toolbar.SelectColorCommand.Execute(Swatches.All[3]); break;
            case AppAction.SelectColor5: toolbar.SelectColorCommand.Execute(Swatches.All[4]); break;
            case AppAction.SelectColor6: toolbar.SelectColorCommand.Execute(Swatches.All[5]); break;
            case AppAction.SelectColor7: toolbar.SelectColorCommand.Execute(Swatches.All[6]); break;
            case AppAction.SelectColor8: toolbar.SelectColorCommand.Execute(Swatches.All[7]); break;
            case AppAction.Undo: toolbar.UndoCommand.Execute(null); break;
            case AppAction.Redo: toolbar.RedoCommand.Execute(null); break;
            case AppAction.ClearAll: toolbar.ClearAllCommand.Execute(null); break;
            case AppAction.ToggleClickThrough: toolbar.ToggleClickThroughCommand.Execute(null); break;
            case AppAction.ToggleLayout: toolbar.ToggleLayoutCommand.Execute(null); break;
            case AppAction.QuickAnnotate: mode.Handle(ModeEvent.QuickAnnotate); break;
            case AppAction.ExitDrawing: mode.Handle(ModeEvent.Escape); break;
        }
    }
}
