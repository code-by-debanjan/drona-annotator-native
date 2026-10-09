using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Input;
using System.Windows;
using System.Windows.Controls;
using Drona.Wpf.Overlay;
using Drona.Wpf.Rendering;
using Drona.Wpf.Composition;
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
        public List<bool> ClickThroughCalls { get; } = [];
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
            ClickThroughCalls.Add(enabled);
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

    [WpfFact]
    public void Background_quick_drawing_and_escape_preserve_marks_and_current_style()
    {
        var store = new DisplayCanvasStore();
        var controller = new RecordingWindowController();
        var style = CoreStyle.Create(Swatches.All[2], 0.4, 9, 48);
        var tool = new ToolController(style) { CurrentTool = Tool.Pen };
        var manager = new OverlayManager(new OverlayWindowFactory(store, new UndoCoordinator(), tool, controller), controller);
        var mode = new ModeController(new ModeEffects { OverlayManager = manager });
        try
        {
            manager.Reconcile([MakeDisplay()]);
            var window = (OverlayWindow)manager.Windows["primary"];
            var canvas = (AnnotationCanvas)((Grid)window.Content).Children[0];
            mode.Reapply();
            Assert.Equal(Visibility.Hidden, canvas.Visibility);
            Assert.True(controller.ClickThroughCalls.Last());
            mode.Handle(ModeEvent.QuickAnnotate);
            Assert.Equal(Visibility.Visible, canvas.Visibility);
            Assert.False(controller.ClickThroughCalls.Last());
            canvas.BeginDrag(new Point(20, 20));
            canvas.UpdateDrag(new Point(40, 40));
            canvas.CommitDrag();
            var mark = Assert.Single(store.ShapesFor("primary"));
            Assert.Same(style, mark.Style);
            mode.Handle(ModeEvent.Escape);
            Assert.Equal(Visibility.Hidden, canvas.Visibility);
            Assert.True(controller.ClickThroughCalls.Last());
            mode.Handle(ModeEvent.QuickAnnotate);
            Assert.Equal(Visibility.Visible, canvas.Visibility);
            Assert.Same(mark, Assert.Single(store.ShapesFor("primary")));
            Assert.Equal(Tool.Pen, tool.CurrentTool);
            Assert.Same(style, tool.CurrentStyle);
        }
        finally
        {
            foreach (var window in manager.Windows.Values) { window.Close(); }
        }
    }

    private static OverlayWindow MakeWindow(RecordingWindowController controller)
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24));
        return new OverlayWindow(
            MakeDisplay(), controller, textInputHost => new AnnotationCanvas(store, undo, tool, "primary", textInputHost));
    }

    [WpfFact]
    public void Overlay_hides_cursor_in_click_through_and_detaches_it_when_closed()
    {
        var store = new DisplayCanvasStore();
        var tool = new ToolController(CoreStyle.Create(Swatches.All[0], 1, 4, 24));
        var shortcuts = new ShortcutMap(DefaultShortcuts.Windows);
        var window = new OverlayWindow(MakeDisplay(), new RecordingWindowController(),
            host => new AnnotationCanvas(store, new UndoCoordinator(), tool, "primary", host), tool, shortcuts);
        try
        {
            window.Show();
            var root = Assert.IsType<Grid>(window.Content);
            var layer = Assert.IsType<Canvas>(root.Children[1]);
            var chip = Assert.IsType<CursorIndicator>(layer.Children[0]);
            chip.MoveTo(new Point(100, 100));
            Assert.Equal(Visibility.Visible, chip.Visibility);
            tool.CurrentTool = Tool.Pen;
            Assert.Equal("P", chip.Text);
            window.SetClickThrough(true);
            Assert.Equal(Visibility.Collapsed, chip.Visibility);
            window.SetClickThrough(false);
            chip.MoveTo(new Point(100, 100));
            Assert.Equal(Visibility.Visible, chip.Visibility);
            window.Close();
            tool.CurrentTool = Tool.Text;
            Assert.Equal("P", chip.Text);
        }
        finally
        {
            window.Close();
        }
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
