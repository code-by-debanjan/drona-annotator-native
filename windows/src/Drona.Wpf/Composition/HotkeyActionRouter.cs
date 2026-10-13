using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Input;
using Drona.Core.Domain.Style;
using Drona.Wpf.Toolbar;

namespace Drona.Wpf.Composition;

// Roadmap Scenario 14 (KEY-2): routes a global hotkey press to the same effect a toolbar click
// would cause, through ToolbarViewModel so tool/color selection stays in sync with its UI state.
public sealed class HotkeyActionRouter
{
    private readonly ToolbarViewModel _toolbar;
    private readonly ModeController _mode;
    private readonly ToolbarGate _gate;
    private readonly ToolOptionsController _toolOptions;
    private readonly IPointerLocator? _pointer;

    public HotkeyActionRouter(ToolbarViewModel toolbar, ModeController mode, ToolbarGate? gate = null, ToolOptionsController? toolOptions = null, IPointerLocator? pointer = null)
    {
        _toolbar = toolbar;
        _mode = mode;
        _gate = gate ?? new ToolbarGate();
        _toolOptions = toolOptions ?? new ToolOptionsController(_gate);
        _pointer = pointer;
    }

    // Scenario 32: a shortcut acts on the display under the pointer, else on the toolbar's display.
    private string UndoTarget() => _toolbar.PerDisplayUndo
        ? UndoTargetResolver.Resolve(_pointer?.GetDisplayIdUnderPointer(), _toolbar.ToolbarDisplayId)
        : _toolbar.ToolbarDisplayId;

    public void Handle(AppAction action)
    {
        // Tool options popup spec FR-9: while the popup is open every toolbar/global shortcut is
        // ignored except Esc, which closes the popup instead of doing its usual thing (ExitDrawing).
        if (_gate.IsLocked)
        {
            if (action == AppAction.ExitDrawing)
            {
                _toolOptions.OnEscape();
            }

            return;
        }

        var toolbar = _toolbar;
        var mode = _mode;
        switch (action)
        {
            case AppAction.ToolArrow: toolbar.SelectToolCommand.Execute(Tool.Arrow); break;
            case AppAction.ToolRectangle: toolbar.SelectToolCommand.Execute(Tool.Rectangle); break;
            case AppAction.ToolEllipse: toolbar.SelectToolCommand.Execute(Tool.Ellipse); break;
            case AppAction.ToolPen: toolbar.SelectToolCommand.Execute(Tool.Pen); break;
            case AppAction.ToolText: toolbar.SelectToolCommand.Execute(Tool.Text); break;
            case AppAction.ToolSelect: toolbar.SelectToolCommand.Execute(Tool.Select); break;
            case AppAction.SelectColor1: toolbar.SelectColorCommand.Execute(Swatches.All[0]); break;
            case AppAction.SelectColor2: toolbar.SelectColorCommand.Execute(Swatches.All[1]); break;
            case AppAction.SelectColor3: toolbar.SelectColorCommand.Execute(Swatches.All[2]); break;
            case AppAction.SelectColor4: toolbar.SelectColorCommand.Execute(Swatches.All[3]); break;
            case AppAction.SelectColor5: toolbar.SelectColorCommand.Execute(Swatches.All[4]); break;
            case AppAction.SelectColor6: toolbar.SelectColorCommand.Execute(Swatches.All[5]); break;
            case AppAction.SelectColor7: toolbar.SelectColorCommand.Execute(Swatches.All[6]); break;
            case AppAction.SelectColor8: toolbar.SelectColorCommand.Execute(Swatches.All[7]); break;
            case AppAction.Undo: toolbar.UndoOn(UndoTarget()); break;
            case AppAction.Redo: toolbar.RedoOn(UndoTarget()); break;
            case AppAction.ClearAll: toolbar.ClearOn(UndoTarget()); break;
            case AppAction.ToggleClickThrough: toolbar.ToggleClickThroughCommand.Execute(null); break;
            case AppAction.ToggleLayout: toolbar.ToggleLayoutCommand.Execute(null); break;
            case AppAction.ToggleFrozenBackground: toolbar.ToggleFrozenBackgroundCommand.Execute(null); break;
            case AppAction.RefreshBackground: toolbar.RefreshBackgroundCommand.Execute(null); break;
            case AppAction.QuickAnnotate: mode.Handle(ModeEvent.QuickAnnotate); break;
            case AppAction.ExitDrawing: mode.Handle(ModeEvent.Escape); break;
        }
    }
}
