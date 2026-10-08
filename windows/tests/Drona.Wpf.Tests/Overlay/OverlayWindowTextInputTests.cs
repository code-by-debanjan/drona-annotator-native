using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Wpf.Overlay;
using Drona.Wpf.Rendering;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Overlay;

// Roadmap Scenario 12 (OVL-2) acceptance: "Given the Text tool, when the user types, then the text
// box receives keys; after commit, the overlay no longer takes focus and the previous app is
// active again." OverlayWindow implements ITextInputHost itself and is handed to its own
// AnnotationCanvas, closing the Scenario 6 gap where BeginTextInput/EndTextInput were no-ops.
public class OverlayWindowTextInputTests
{
    private sealed class RecordingWindowController : IWindowController
    {
        public List<(nint Hwnd, bool Activatable)> ActivatableCalls { get; } = [];

        public nint ForegroundWindowToReturn { get; set; } = 777;

        public nint RestoredForegroundWindow { get; private set; } = nint.Zero;

        public void Configure(nint hwnd, OverlayLayer layer)
        {
        }

        public void SetBounds(nint hwnd, DisplayInfo display)
        {
        }

        public void SetClickThrough(nint hwnd, bool enabled)
        {
        }

        public void SetActivatable(nint hwnd, bool activatable) => ActivatableCalls.Add((hwnd, activatable));

        public void BringToFront(nint hwnd, OverlayLayer layer)
        {
        }

        public IDisposable ExcludeFromCapture(nint hwnd) => throw new NotSupportedException();

        public nint GetForegroundWindow() => ForegroundWindowToReturn;

        public void RestoreForegroundWindow(nint hwnd) => RestoredForegroundWindow = hwnd;
    }

    private static DisplayInfo MakeDisplay() => new("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);

    private static OverlayWindow MakeWindow(RecordingWindowController controller)
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24));
        return new OverlayWindow(
            MakeDisplay(), controller, textInputHost => new AnnotationCanvas(store, undo, tool, "primary", textInputHost));
    }

    [WpfFact]
    public void BeginTextInput_captures_the_foreground_window_and_makes_itself_activatable()
    {
        var controller = new RecordingWindowController { ForegroundWindowToReturn = 42 };
        var window = MakeWindow(controller);
        window.Show();

        ((ITextInputHost)window).BeginTextInput();

        Assert.Contains((window.Hwnd, true), controller.ActivatableCalls);

        window.Close();
    }

    [WpfFact]
    public void EndTextInput_makes_itself_unactivatable_and_restores_the_previous_foreground_window()
    {
        var controller = new RecordingWindowController { ForegroundWindowToReturn = 99 };
        var window = MakeWindow(controller);
        window.Show();

        var host = (ITextInputHost)window;
        host.BeginTextInput();
        host.EndTextInput();

        Assert.Contains((window.Hwnd, false), controller.ActivatableCalls);
        Assert.Equal(99, controller.RestoredForegroundWindow);

        window.Close();
    }
}
