using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;

namespace Drona.Wpf.Overlay;

public sealed class OverlayWindowFactory(
    DisplayCanvasStore store, UndoCoordinator undo, ToolController tool, IWindowController controller)
    : IOverlayWindowFactory
{
    public IOverlayWindow Create(DisplayInfo display)
    {
        var canvas = new Rendering.AnnotationCanvas(store, undo, tool, display.Id);
        return new OverlayWindow(display, controller, canvas);
    }
}
