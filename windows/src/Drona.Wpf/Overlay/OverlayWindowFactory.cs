using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;

namespace Drona.Wpf.Overlay;

public sealed class OverlayWindowFactory(
    DisplayCanvasStore store, UndoCoordinator undo, ToolController tool, IWindowController controller,
    ShortcutMap? shortcuts = null, WhiteboardController? board = null)
    : IOverlayWindowFactory
{
    public IOverlayWindow Create(DisplayInfo display) =>
        new OverlayWindow(
            display,
            controller,
            textInputHost => new Rendering.AnnotationCanvas(store, undo, tool, display.Id, textInputHost),
            tool,
            shortcuts ?? new ShortcutMap(Drona.Core.Domain.Input.DefaultShortcuts.Windows),
            board is null ? null : textInputHost => new Rendering.AnnotationCanvas(board.Store, board.Undo, tool, display.Id, textInputHost, board.ImageEdit));

}
