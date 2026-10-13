using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Application;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Images;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Drona.Wpf.Rendering;
using Drona.Wpf.Tests.Composition;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Rendering;

// Roadmap Scenario 36: drawing pictures, moving and resizing them on the canvas, and exporting them.
public class BoardImageCanvasTests
{
    private static readonly CoreStyle TestStyle = CoreStyle.Create(Swatches.All[0], 1.0, 4, 24);
    private static readonly Color Blue = Color.FromRgb(0x33, 0x66, 0x99);

    private static ImageAsset PngAsset(int width = 8, int height = 8) =>
        new(Guid.NewGuid(), "a.png", ImageKind.Raster, ImageFixtures.Raster(".png", width, height, Blue), width, height);

    private sealed class Rig
    {
        public Rig()
        {
            Tool = new ToolController(TestStyle);
            Edit = new ImageEditController();
            Store = new DisplayCanvasStore();
            Undo = new UndoCoordinator();
            Canvas = new AnnotationCanvas(Store, Undo, Tool, "A", null, Edit);
            Canvas.Measure(new Size(1000, 600));
            Canvas.Arrange(new Rect(0, 0, 1000, 600));
            Picture = ImageFixtures.Shape(PngAsset(), 100, 100, 400, 200);
            Store.Add("A", Picture);
            Tool.ImageEditing = true;
        }

        public ToolController Tool { get; }
        public ImageEditController Edit { get; }
        public DisplayCanvasStore Store { get; }
        public UndoCoordinator Undo { get; }
        public AnnotationCanvas Canvas { get; }
        public ImageShape Picture { get; }
        public ImageShape Current => (ImageShape)Store.ShapesFor("A").Single(shape => shape.Id == Picture.Id);
        public int HandleParts => Canvas.Children.OfType<ImageSelectionLayer>().Single().Children.Count;
    }

    private static byte[] Pixel(BitmapSource bitmap, int x, int y)
    {
        var pixel = new byte[4];
        bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return pixel; // B, G, R, A (premultiplied)
    }

    private static void AssertBlue(byte[] pixel)
    {
        Assert.Equal(255, pixel[3]);
        Assert.InRange(pixel[0], Blue.B - 2, Blue.B + 2);
        Assert.InRange(pixel[1], Blue.G - 2, Blue.G + 2);
        Assert.InRange(pixel[2], Blue.R - 2, Blue.R + 2);
    }

    // contract: C-IMG-3
    [WpfFact]
    public void Dragging_a_picture_moves_it_live_and_records_one_undo_step_on_release()
    {
        var rig = new Rig();

        rig.Canvas.BeginImageEdit(new Point(300, 200));
        rig.Canvas.UpdateImageEdit(new Point(350, 230));
        Assert.Equal(new Rect2(150, 130, 400, 200), rig.Current.Bounds);
        Assert.False(rig.Undo.CanUndo);

        rig.Canvas.EndImageEdit(new Point(350, 230));

        Assert.Equal(new Rect2(150, 130, 400, 200), rig.Current.Bounds);
        rig.Undo.Undo();
        Assert.Equal(new Rect2(100, 100, 400, 200), rig.Current.Bounds);
        Assert.False(rig.Undo.CanUndo);
        rig.Undo.Redo();
        Assert.Equal(new Rect2(150, 130, 400, 200), rig.Current.Bounds);
    }

    // contract: C-IMG-3
    [WpfFact]
    public void A_press_and_release_without_moving_selects_but_records_nothing()
    {
        var rig = new Rig();

        rig.Canvas.BeginImageEdit(new Point(300, 200));
        rig.Canvas.EndImageEdit(new Point(300, 200));

        Assert.Equal(rig.Picture.Id, rig.Edit.SelectedId);
        Assert.Equal(rig.Picture, rig.Current);
        Assert.False(rig.Undo.CanUndo);
        Assert.Equal(5, rig.HandleParts);
    }

    // contract: C-IMG-3
    [WpfFact]
    public void A_press_on_empty_board_clears_the_selection_and_its_handles()
    {
        var rig = new Rig();
        rig.Canvas.BeginImageEdit(new Point(300, 200));
        rig.Canvas.EndImageEdit(new Point(300, 200));

        rig.Canvas.BeginImageEdit(new Point(900, 550));
        rig.Canvas.EndImageEdit(new Point(900, 550));

        Assert.False(rig.Edit.HasSelection);
        Assert.Equal(0, rig.HandleParts);
    }

    // contract: C-IMG-3
    [WpfFact]
    public void A_drag_that_is_interrupted_restores_the_original_and_records_nothing()
    {
        var rig = new Rig();
        rig.Canvas.BeginImageEdit(new Point(300, 200));
        rig.Canvas.UpdateImageEdit(new Point(400, 300));
        Assert.NotEqual(rig.Picture.Bounds, rig.Current.Bounds);

        rig.Tool.IsInputSuspended = true;

        Assert.Equal(rig.Picture, rig.Current);
        Assert.False(rig.Undo.CanUndo);

        rig.Tool.IsInputSuspended = false;
        rig.Canvas.BeginImageEdit(new Point(300, 200));
        rig.Canvas.UpdateImageEdit(new Point(400, 300));
        rig.Tool.ImageEditing = false;

        Assert.Equal(rig.Picture, rig.Current);
        Assert.Equal(0, rig.HandleParts);
        Assert.False(rig.Undo.CanUndo);
    }

    // contract: C-IMG-4
    [WpfFact]
    public void A_corner_handle_of_the_selected_picture_resizes_with_the_aspect_ratio_kept()
    {
        var rig = new Rig();
        rig.Edit.Select(rig.Picture.Id);

        rig.Canvas.BeginImageEdit(new Point(500, 300));
        rig.Canvas.UpdateImageEdit(new Point(700, 500));
        rig.Canvas.EndImageEdit(new Point(700, 500));

        Assert.Equal(new Rect2(100, 100, 800, 400), rig.Current.Bounds);
        rig.Undo.Undo();
        Assert.Equal(rig.Picture, rig.Current);
    }

    // contract: C-IMG-5
    [WpfFact]
    public void The_pixel_eraser_leaves_a_picture_untouched_and_the_shape_eraser_deletes_it_with_undo()
    {
        var rig = new Rig();
        rig.Tool.ImageEditing = false;
        rig.Tool.CurrentTool = Tool.Select;
        rig.Tool.EraserMode = EraserMode.Pixel;
        rig.Canvas.BeginDrag(new Point(300, 200));
        rig.Canvas.UpdateDrag(new Point(320, 200));
        rig.Canvas.CommitDrag();
        Assert.Equal(rig.Picture, rig.Current);
        Assert.False(rig.Undo.CanUndo);

        rig.Tool.EraserMode = EraserMode.Shape;
        rig.Canvas.BeginDrag(new Point(300, 200));
        rig.Canvas.CommitDrag();
        Assert.Empty(rig.Store.ShapesFor("A"));

        rig.Undo.Undo();
        Assert.Equal(rig.Picture, rig.Current);
    }

    // contract: C-IMG-5
    [WpfFact]
    public void A_raster_picture_is_drawn_inside_its_bounds_only()
    {
        var shape = ImageFixtures.Shape(PngAsset(), 20, 20, 100, 60);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen()) { ShapeRenderer.Draw(context, shape); }
        var bitmap = new RenderTargetBitmap(256, 128, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        AssertBlue(Pixel(bitmap, 60, 50));
        AssertBlue(Pixel(bitmap, 25, 25));
        Assert.Equal(0, Pixel(bitmap, 5, 5)[3]);
        Assert.Equal(0, Pixel(bitmap, 200, 100)[3]);
    }

    // contract: C-IMG-5
    [WpfFact]
    public async Task An_svg_picture_is_drawn_scaled_to_its_bounds()
    {
        var path = Path.Combine(Path.GetTempPath(), $"drona-{Guid.NewGuid():N}.svg");
        await File.WriteAllTextAsync(path, ImageFixtures.Svg(10, 10, "#336699"));
        ImageAsset asset;
        try { asset = await ImageAssetLoader.LoadAsync(path); }
        finally { File.Delete(path); }
        var shape = ImageFixtures.Shape(asset, 20, 20, 100, 60);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen()) { ShapeRenderer.Draw(context, shape); }
        var bitmap = new RenderTargetBitmap(256, 128, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        AssertBlue(Pixel(bitmap, 70, 50));
        Assert.Equal(0, Pixel(bitmap, 5, 5)[3]);
    }

    // contract: C-IMG-5
    [WpfFact]
    public async Task A_picture_is_part_of_a_board_screenshot()
    {
        const int size = 160;
        var white = Enumerable.Repeat((byte)255, size * size * 4).ToArray();
        var capture = new CapturedImage(white, size, size, size * 4, 1);
        var shape = ImageFixtures.Shape(PngAsset(), 20, 20, 80, 60);

        var png = await new WpfExportCompositor().ComposeAsync(capture, [shape]);

        using var stream = new MemoryStream(png);
        var decoded = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var converted = new FormatConvertedBitmap(decoded, PixelFormats.Pbgra32, null, 0);
        AssertBlue(Pixel(converted, 60, 50));
        Assert.Equal([255, 255, 255, 255], Pixel(converted, 5, 5));
    }
}
