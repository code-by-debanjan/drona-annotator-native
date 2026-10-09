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

    [WpfTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Ten_hotplug_cycles_release_closed_overlays_and_preserve_marks(bool drawing)
    {
        var store = new DisplayCanvasStore();
        var controller = new RecordingWindowController();
        var tool = new ToolController(CoreStyle.Create(Swatches.All[0], 1, 4, 24));
        var manager = new OverlayManager(new OverlayWindowFactory(store, new UndoCoordinator(), tool, controller), controller);
        var mode = new ModeController(new ModeEffects { OverlayManager = manager });
        var removed = new List<WeakReference>();
        try
        {
            manager.Reconcile([MakeDisplay()]);
            if (drawing) { mode.Handle(ModeEvent.ShowToolbar); }
            for (var cycle = 0; cycle < 10; cycle++)
            {
                removed.Add(PlugAndUnplug(manager, mode, store));
                await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                Assert.Single(manager.Windows);
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Assert.All(removed, reference => Assert.False(reference.IsAlive));
            Assert.Single(store.ShapesFor("secondary"));
        }
        finally { manager.Reconcile([]); }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference PlugAndUnplug(OverlayManager manager, ModeController mode, DisplayCanvasStore store)
    {
        var secondary = new DisplayInfo("secondary", "Secondary", new PixelRect(1920, 0, 640, 480), 1, false);
        manager.Reconcile([MakeDisplay(), secondary]);
        mode.Reapply();
        var window = (OverlayWindow)manager.Windows["secondary"];
        var canvas = ((Grid)window.Content).Children.OfType<AnnotationCanvas>().Single();
        Assert.Equal(mode.Current == AppMode.Background ? Visibility.Hidden : Visibility.Visible, canvas.Visibility);
        if (store.ShapesFor("secondary").Count == 0)
        {
            canvas.BeginDrag(new Point(20, 20));
            canvas.UpdateDrag(new Point(40, 40));
            canvas.CommitDrag();
        }
        Assert.Single(store.ShapesFor("secondary"));
        window.SetFrozenBackground(FrozenBackgroundLayer.CreateBitmap(
            new Drona.Core.Application.Export.CapturedImage([1, 2, 3, 255], 1, 1, 4, 1)));
        var reference = new WeakReference(window);
        manager.Reconcile([MakeDisplay()]);
        Assert.False(window.HasFrozenBackground);
        return reference;
    }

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
            var canvas = ((Grid)window.Content).Children.OfType<AnnotationCanvas>().Single();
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
            var layer = Assert.Single(root.Children.OfType<Canvas>());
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
    public async Task Frozen_layer_renders_opaque_pixels_below_annotations_and_clears_to_transparency()
    {
        var window = MakeWindow(new RecordingWindowController());
        try
        {
            var root = Assert.IsType<Grid>(window.Content);
            var layer = Assert.IsType<FrozenBackgroundLayer>(root.Children[0]);
            Assert.IsType<AnnotationCanvas>(root.Children[1]);
            window.SetFrozenBackground(FrozenBackgroundLayer.CreateBitmap(
                new Drona.Core.Application.Export.CapturedImage([30, 60, 90, 255], 1, 1, 4, 1.5)));
            root.Measure(new Size(20, 20));
            root.Arrange(new Rect(0, 0, 20, 20));
            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(20, 20, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            bitmap.Render(root);
            var pixels = new byte[20 * 20 * 4];
            bitmap.CopyPixels(pixels, 20 * 4, 0);
            Assert.InRange(pixels[0], 28, 30);
            Assert.InRange(pixels[1], 58, 60);
            Assert.InRange(pixels[2], 88, 90);
            Assert.Equal(255, pixels[3]);
            Assert.True(window.HasFrozenBackground);
            Assert.False(layer.IsHitTestVisible);
            window.SetFrozenBackground(null);
            Assert.False(window.HasFrozenBackground);
            Assert.Null(layer.Source);
            root.UpdateLayout();
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            var cleared = new System.Windows.Media.Imaging.RenderTargetBitmap(20, 20, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            cleared.Render(root);
            cleared.CopyPixels(pixels, 20 * 4, 0);
            Assert.Equal(2, pixels[3]);
        }
        finally { window.Close(); }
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
