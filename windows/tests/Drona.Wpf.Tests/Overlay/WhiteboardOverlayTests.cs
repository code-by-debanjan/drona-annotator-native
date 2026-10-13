using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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

// Roadmap Scenario 34: the overlay shows the board surface and the board's own canvas in place of the screen marks.
public class WhiteboardOverlayTests
{
    private sealed class Controller : IWindowController
    {
        public void Configure(nint hwnd, OverlayLayer layer) { }
        public void SetBounds(nint hwnd, DisplayInfo display) { }
        public void SetClickThrough(nint hwnd, bool enabled) { }
        public void SetActivatable(nint hwnd, bool activatable) { }
        public void BringToFront(nint hwnd, OverlayLayer layer) { }
        public IDisposable ExcludeFromCapture(nint hwnd) => throw new NotSupportedException();
        public nint GetForegroundWindow() => nint.Zero;
        public void RestoreForegroundWindow(nint hwnd) { }
    }

    private sealed class NoEffects : IModeEffects
    {
        public void SetOverlaysClickThrough(bool enabled) { }
        public void SetToolbarVisible(bool visible) { }
        public void SetHotkeyScopeActive(HotkeyScope scope, bool active) { }
        public void BeginFrozenBackgroundCapture() { }
        public void ReleaseFrozenBackground() { }
    }

    private static (OverlayWindow Window, DisplayCanvasStore Screen, WhiteboardController Board, AnnotationCanvas ScreenCanvas, AnnotationCanvas BoardCanvas, WhiteboardLayer Layer) Make(bool withBoard = true)
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var screen = new DisplayCanvasStore();
        var board = new WhiteboardController(new ModeController(new NoEffects()), () => ["primary"]);
        var tool = new ToolController(CoreStyle.Create(Swatches.All[0], 1, 4, 24));
        var factory = new OverlayWindowFactory(screen, new UndoCoordinator(), tool, new Controller(), board: withBoard ? board : null);
        var window = (OverlayWindow)factory.Create(display);
        var children = ((Grid)window.Content).Children;
        var canvases = children.OfType<AnnotationCanvas>().ToArray();
        return (window, screen, board, canvases[0], canvases.Length > 1 ? canvases[1] : canvases[0], children.OfType<WhiteboardLayer>().FirstOrDefault()!);
    }

    [WpfFact]
    public void Showing_the_board_replaces_the_screen_marks_with_the_board_surface_and_canvas()
    {
        var (window, _, _, screenCanvas, boardCanvas, layer) = Make();
        Assert.Equal(Visibility.Visible, screenCanvas.Visibility);
        Assert.Equal(Visibility.Collapsed, layer.Visibility);
        Assert.Equal(Visibility.Collapsed, boardCanvas.Visibility);

        window.SetBoard(true, "#1F3D2B");

        Assert.Equal(Visibility.Hidden, screenCanvas.Visibility);
        Assert.Equal(Visibility.Visible, layer.Visibility);
        Assert.Equal(Visibility.Visible, boardCanvas.Visibility);
        Assert.Equal(Color.FromRgb(0x1F, 0x3D, 0x2B), ((SolidColorBrush)layer.Background).Color);
        Assert.True(window.IsBoardShown);

        window.SetBoard(false, "#1F3D2B");

        Assert.Equal(Visibility.Visible, screenCanvas.Visibility);
        Assert.Equal(Visibility.Collapsed, layer.Visibility);
        Assert.False(window.IsBoardShown);
    }

    // contract: C-WB-4
    [WpfFact]
    public void Click_through_hides_the_board_and_drawing_brings_it_back_with_its_content()
    {
        var (window, _, _, screenCanvas, boardCanvas, layer) = Make();
        window.SetBoard(true, "#FFFFFF");

        window.SetAnnotationsVisible(false);

        Assert.Equal(Visibility.Hidden, screenCanvas.Visibility);
        Assert.Equal(Visibility.Collapsed, layer.Visibility);
        Assert.Equal(Visibility.Collapsed, boardCanvas.Visibility);
        Assert.False(window.IsBoardShown);

        window.SetAnnotationsVisible(true);

        Assert.Equal(Visibility.Visible, layer.Visibility);
        Assert.Equal(Visibility.Visible, boardCanvas.Visibility);
        Assert.Equal(Visibility.Hidden, screenCanvas.Visibility);
    }

    // contract: C-WB-3
    [WpfFact]
    public void Marks_drawn_on_the_board_go_to_the_board_store_not_the_screen_store()
    {
        var (window, screen, board, _, boardCanvas, _) = Make();
        window.SetBoard(true, "#FFFFFF");

        boardCanvas.BeginDrag(new Point(10, 10));
        boardCanvas.UpdateDrag(new Point(60, 60));
        boardCanvas.CommitDrag();

        Assert.Single(board.Store.ShapesFor("primary"));
        Assert.Empty(screen.ShapesFor("primary"));
        Assert.True(board.Undo.CanUndoFor("primary"));
    }

    private static byte[] Pixel(System.Windows.Media.Imaging.BitmapSource bitmap, int x, int y)
    {
        var pixel = new byte[4];
        bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return pixel; // B, G, R, A (premultiplied)
    }

    private static bool IsRedInk(byte[] pixel) => pixel[3] == 255 && pixel[2] > pixel[0] + 60 && pixel[2] > pixel[1] + 60;

    private static bool IsBoardBlue(byte[] pixel) =>
        pixel[3] == 255 && Math.Abs(pixel[0] - 0x99) <= 2 && Math.Abs(pixel[1] - 0x66) <= 2 && Math.Abs(pixel[2] - 0x33) <= 2;

    // contract: C-WB-3
    [WpfFact]
    public void The_rendered_overlay_shows_the_board_color_and_board_marks_but_not_the_screen_marks()
    {
        var (window, screen, board, _, _, _) = Make();
        var ink = CoreStyle.Create(Swatches.All[0], 1, 20, 24);
        board.Store.Add("primary", new Drona.Core.Domain.Shapes.RectShape { Style = ink, Bounds = new Drona.Core.Domain.Geometry.Rect2(50, 50, 100, 100) });
        screen.Add("primary", new Drona.Core.Domain.Shapes.RectShape { Style = ink, Bounds = new Drona.Core.Domain.Geometry.Rect2(250, 50, 100, 100) });
        var root = (FrameworkElement)window.Content;
        root.Measure(new Size(400, 200));
        root.Arrange(new Rect(0, 0, 400, 200));
        root.UpdateLayout();

        System.Windows.Media.Imaging.BitmapSource Render()
        {
            root.UpdateLayout();
            var target = new System.Windows.Media.Imaging.RenderTargetBitmap(400, 200, 96, 96, PixelFormats.Pbgra32);
            target.Render(root);
            return target;
        }

        window.SetBoard(true, "#336699");
        var onBoard = Render();
        Assert.True(IsBoardBlue(Pixel(onBoard, 150, 180)), "empty board area is the opaque board color");
        Assert.True(IsRedInk(Pixel(onBoard, 50, 100)), "the board's own mark is drawn");
        Assert.True(IsBoardBlue(Pixel(onBoard, 250, 100)), "the screen mark is hidden");

        window.SetBoard(false, "#336699");
        var onScreen = Render();
        Assert.True(IsRedInk(Pixel(onScreen, 250, 100)), "the screen mark is drawn again");
        Assert.True(Pixel(onScreen, 150, 180)[3] <= 2); // back to the transparent overlay
        Assert.True(Pixel(onScreen, 50, 100)[3] <= 2); // and the board mark is hidden
    }

    [WpfFact]
    public void An_overlay_without_a_board_has_a_single_canvas_and_ignores_SetBoard()
    {
        var (window, _, _, screenCanvas, _, layer) = Make(withBoard: false);

        window.SetBoard(true, "#000000");

        Assert.Null(layer);
        Assert.Equal(Visibility.Visible, screenCanvas.Visibility);
        Assert.False(window.IsBoardShown);
    }
}
