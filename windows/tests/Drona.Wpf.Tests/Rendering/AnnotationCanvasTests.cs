using System.Windows;
using Drona.Core.Application;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Rendering;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Rendering;

public class AnnotationCanvasTests
{
    private static readonly CoreStyle TestStyle = CoreStyle.Create(Swatches.All[0], 1.0, 4, 24);

    private static byte[] RenderPixels(Shape shape)
    {
        var visual = new System.Windows.Media.DrawingVisual();
        using (var context = visual.RenderOpen()) { ShapeRenderer.Draw(context, shape); }
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(256, 128, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new byte[256 * 128 * 4];
        bitmap.CopyPixels(pixels, 256 * 4, 0);
        return pixels;
    }

    [WpfFact]
    public void Pixel_eraser_cuts_a_continuous_transparent_trail_and_undoes_the_whole_gesture()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var original = new PenShape { Style = TestStyle, Points = [new(10, 50), new(220, 50)] };
        store.Add("A", original);
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Select, EraserMode = EraserMode.Pixel };
        var canvas = new AnnotationCanvas(store, undo, tool, "A");
        canvas.BeginDrag(new Point(100, 50));
        canvas.UpdateDrag(new Point(160, 50));
        var preview = Assert.Single(store.ShapesFor("A"));
        var pixels = RenderPixels(preview);
        Assert.Equal(0, pixels[(50 * 256 + 100) * 4 + 3]);
        Assert.Equal(0, pixels[(50 * 256 + 130) * 4 + 3]);
        Assert.Equal(0, pixels[(50 * 256 + 160) * 4 + 3]);
        Assert.True(pixels[(50 * 256 + 30) * 4 + 3] > 0);
        Assert.Equal(original.Id, preview.Id);
        Assert.Equal(original.Style, preview.Style);
        canvas.CommitDrag();
        Assert.True(undo.CanUndo);
        undo.Undo();
        Assert.Same(original, Assert.Single(store.ShapesFor("A")));
        Assert.False(undo.CanUndo);
        undo.Redo();
        Assert.Equal(preview, Assert.Single(store.ShapesFor("A")));
        Assert.Equal(pixels, RenderPixels(Assert.Single(store.ShapesFor("A"))));

        canvas.BeginDrag(new Point(30, 50));
        canvas.CancelDrag();
        Assert.Equal(preview, Assert.Single(store.ShapesFor("A")));
        canvas.BeginDrag(new Point(30, 50));
        tool.IsInputSuspended = true;
        Assert.Equal(preview, Assert.Single(store.ShapesFor("A")));
    }

    [WpfTheory]
    [InlineData("arrow", 60, 50)]
    [InlineData("rectangle", 20, 40)]
    [InlineData("ellipse", 70, 20)]
    [InlineData("pen", 60, 50)]
    [InlineData("text", 40, 35)]
    public void Pixel_eraser_removes_only_part_of_each_shape_kind(string kind, double x, double y)
    {
        Shape original = kind switch
        {
            "arrow" => new ArrowShape { Style = TestStyle, Start = new(20, 50), End = new(120, 50) },
            "rectangle" => new RectShape { Style = TestStyle, Bounds = new(20, 20, 100, 60) },
            "ellipse" => new EllipseShape { Style = TestStyle, Bounds = new(20, 20, 100, 60) },
            "pen" => new PenShape { Style = TestStyle, Points = [new(20, 50), new(120, 50)] },
            _ => new TextShape { Style = TestStyle, Position = new(20, 20), Text = "MMMMMM" },
        };
        var store = new DisplayCanvasStore();
        store.Add("A", original);
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Select, EraserMode = EraserMode.Pixel };
        var canvas = new AnnotationCanvas(store, new UndoCoordinator(), tool, "A");
        canvas.BeginDrag(new Point(x, y));
        canvas.CommitDrag();
        var erased = Assert.Single(store.ShapesFor("A"));
        var before = RenderPixels(original).Where((_, index) => index % 4 == 3).Count(alpha => alpha > 0);
        var after = RenderPixels(erased).Where((_, index) => index % 4 == 3).Count(alpha => alpha > 0);
        Assert.InRange(after, 1, before - 1);
    }

    [WpfFact]
    public void Pixel_eraser_leaves_other_displays_and_future_marks_untouched()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var original = new PenShape { Style = TestStyle, Points = [new(10, 50), new(220, 50)] };
        store.Add("A", original);
        store.Add("B", original);
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Select, EraserMode = EraserMode.Pixel };
        var canvas = new AnnotationCanvas(store, undo, tool, "A");
        canvas.BeginDrag(new Point(240, 100));
        canvas.CommitDrag();
        Assert.False(undo.CanUndo);
        canvas.BeginDrag(new Point(100, 50));
        canvas.CommitDrag();
        Assert.Same(original, Assert.Single(store.ShapesFor("B")));
        tool.CurrentTool = Tool.Pen;
        canvas.BeginDrag(new Point(100, 50));
        canvas.CommitDrag();
        Assert.Empty(store.ShapesFor("A")[1].ErasedSegments);
    }

    [WpfFact]
    public void Pixel_eraser_does_not_record_undo_when_crossing_empty_rectangle_interior()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var original = new RectShape { Style = TestStyle, Bounds = new(10, 10, 200, 100) };
        store.Add("A", original);
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Select, EraserMode = EraserMode.Pixel };
        var canvas = new AnnotationCanvas(store, undo, tool, "A");
        canvas.BeginDrag(new Point(60, 60));
        canvas.UpdateDrag(new Point(100, 60));
        canvas.CommitDrag();
        Assert.Same(original, Assert.Single(store.ShapesFor("A")));
        Assert.False(undo.CanUndo);
    }

    [WpfFact]
    public void Eraser_click_removes_only_topmost_overlap_and_undo_restores_z_order()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle);
        var canvas = new AnnotationCanvas(store, undo, tool, "A");
        for (var index = 0; index < 2; index++)
        {
            canvas.BeginDrag(new Point(0, 0));
            canvas.UpdateDrag(new Point(40, 0));
            canvas.CommitDrag();
        }
        var originals = store.ShapesFor("A").ToArray();
        tool.CurrentTool = Tool.Select;
        canvas.BeginDrag(new Point(0, 0));
        canvas.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
        {
            RoutedEvent = System.Windows.Input.Mouse.MouseUpEvent,
        });
        Assert.Equal(originals[0], Assert.Single(store.ShapesFor("A")));
        undo.Undo();
        Assert.Equal(originals, store.ShapesFor("A"));
        undo.Redo();
        Assert.Equal(originals[0], Assert.Single(store.ShapesFor("A")));
    }

    [WpfFact]
    public void Eraser_deletes_shapes_without_drawing_and_undo_restores_them()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle);
        var canvas = new AnnotationCanvas(store, undo, tool, "A");
        canvas.BeginDrag(new Point(10, 10));
        canvas.UpdateDrag(new Point(50, 10));
        canvas.CommitDrag();
        var original = Assert.IsType<ArrowShape>(Assert.Single(store.ShapesFor("A")));
        var host = Assert.IsType<ShapeVisualHost>(canvas.Children[0]);
        var visual = Assert.IsType<System.Windows.Media.DrawingVisual>(System.Windows.Media.VisualTreeHelper.GetChild(host, 0));
        var originalBounds = visual.ContentBounds;

        tool.CurrentTool = Tool.Select;
        canvas.BeginDrag(new Point(200, 200));
        canvas.UpdateDrag(new Point(220, 220));
        canvas.CommitDrag();
        Assert.Same(original, Assert.Single(store.ShapesFor("A")));
        Assert.False(canvas.IsDragging);

        canvas.BeginDrag(new Point(30, 10));
        canvas.CommitDrag();
        Assert.Empty(store.ShapesFor("A"));
        Assert.Equal(0, host.VisualCount);
        undo.Undo();
        Assert.Equal(original, Assert.Single(store.ShapesFor("A")));
        Assert.Equal(originalBounds, Assert.IsType<System.Windows.Media.DrawingVisual>(System.Windows.Media.VisualTreeHelper.GetChild(host, 0)).ContentBounds);

        canvas.BeginDrag(new Point(200, 200));
        canvas.UpdateDrag(new Point(30, 10));
        Assert.Empty(store.ShapesFor("A"));
        tool.CurrentTool = Tool.Arrow;
        canvas.CommitDrag();
        undo.Undo();
        Assert.Equal(original, Assert.Single(store.ShapesFor("A")));
    }

    [WpfFact]
    public void Suspension_blocks_drawing_and_text_on_all_canvases_without_removing_marks()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle);
        var first = new AnnotationCanvas(store, undo, tool, "A");
        var second = new AnnotationCanvas(store, undo, tool, "B");
        first.BeginDrag(new Point(10, 10));
        first.UpdateDrag(new Point(30, 30));
        first.CommitDrag();
        var mark = Assert.Single(store.ShapesFor("A"));
        first.BeginDrag(new Point(50, 50));
        tool.IsInputSuspended = true;
        Assert.False(first.IsEnabled);
        Assert.False(second.IsEnabled);
        Assert.False(first.IsDragging);
        foreach (var canvas in new[] { first, second })
        {
            canvas.BeginDrag(new Point(20, 20));
            canvas.UpdateDrag(new Point(40, 40));
            canvas.CommitDrag();
            canvas.BeginTextEntry(new Point(60, 60));
            Assert.Empty(canvas.Children.OfType<Drona.Wpf.Overlay.TextEntryBox>());
        }
        Assert.Same(mark, Assert.Single(store.ShapesFor("A")));
        Assert.Empty(store.ShapesFor("B"));
        var addedDuringSuspension = new AnnotationCanvas(store, undo, tool, "C");
        Assert.False(addedDuringSuspension.IsEnabled);
        tool.IsInputSuspended = false;
        Assert.True(first.IsEnabled);
        Assert.True(second.IsEnabled);
        Assert.True(addedDuringSuspension.IsEnabled);
        second.BeginDrag(new Point(10, 10));
        second.CommitDrag();
        Assert.Single(store.ShapesFor("B"));
    }

    [WpfFact]
    public void Suspension_cancels_pending_text_before_focus_loss_can_commit_it()
    {
        var store = new DisplayCanvasStore();
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Text };
        var canvas = new AnnotationCanvas(store, new UndoCoordinator(), tool, "A");
        canvas.BeginTextEntry(new Point(20, 20));
        var box = Assert.Single(canvas.Children.OfType<Drona.Wpf.Overlay.TextEntryBox>());
        box.Text = "Unfinished annotation";
        tool.IsInputSuspended = true;
        box.Commit();
        Assert.Empty(store.ShapesFor("A"));
        Assert.Empty(canvas.Children.OfType<Drona.Wpf.Overlay.TextEntryBox>());
        tool.IsInputSuspended = false;
        canvas.BeginTextEntry(new Point(20, 20));
        var resumed = Assert.Single(canvas.Children.OfType<Drona.Wpf.Overlay.TextEntryBox>());
        resumed.Text = "New annotation";
        resumed.Commit();
        Assert.Single(store.ShapesFor("A"));
    }

    private static (AnnotationCanvas Canvas, DisplayCanvasStore Store, UndoCoordinator Undo) MakeCanvas(string displayId = "A")
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle);
        var canvas = new AnnotationCanvas(store, undo, tool, displayId);
        return (canvas, store, undo);
    }

    // Roadmap Scenario 5 acceptance: "a live arrow follows the pointer exactly and becomes a
    // committed arrow on release (the stored end point equals the release position)."
    [WpfFact]
    public void Dragging_commits_an_arrow_whose_end_equals_the_release_position()
    {
        var (canvas, store, _) = MakeCanvas();

        canvas.BeginDrag(new Point(10, 10));
        canvas.UpdateDrag(new Point(50, 60));
        canvas.CommitDrag();

        var committed = Assert.Single(store.ShapesFor("A"));
        var arrow = Assert.IsType<ArrowShape>(committed);
        Assert.Equal(10, arrow.Start.X);
        Assert.Equal(10, arrow.Start.Y);
        Assert.Equal(50, arrow.End.X);
        Assert.Equal(60, arrow.End.Y);
    }

    [WpfFact]
    public void Losing_mouse_capture_mid_drag_commits_nothing()
    {
        var (canvas, store, _) = MakeCanvas();

        canvas.BeginDrag(new Point(0, 0));
        canvas.UpdateDrag(new Point(30, 30));
        canvas.CancelDrag();

        Assert.Empty(store.ShapesFor("A"));
        Assert.False(canvas.IsDragging);
    }

    // Roadmap Scenario 5 acceptance: "Given 50 committed shapes, when the pointer moves during a
    // new drag, then the committed shapes are not re-rendered (verified by a render counter)."
    [WpfFact]
    public void Committed_shapes_are_not_rerendered_while_a_new_drag_is_in_progress()
    {
        var (canvas, _, _) = MakeCanvas();
        var committedHost = Assert.IsType<ShapeVisualHost>(canvas.Children[0]);
        var liveLayer = Assert.IsType<LiveLayer>(canvas.Children[1]);

        for (var i = 0; i < 50; i++)
        {
            canvas.BeginDrag(new Point(i, i));
            canvas.UpdateDrag(new Point(i + 5, i + 5));
            canvas.CommitDrag();
        }

        Assert.Equal(50, committedHost.AddCount);

        canvas.BeginDrag(new Point(0, 0));
        for (var i = 0; i < 20; i++)
        {
            canvas.UpdateDrag(new Point(i, i));
        }

        Assert.Equal(50, committedHost.AddCount);
        Assert.Equal(0, committedHost.RemoveCount);
        Assert.True(liveLayer.ShowCount >= 20);
    }

    // Roadmap Scenario 5 acceptance: "Given a committed arrow, when it is undone, then exactly
    // that shape disappears and nothing else is redrawn."
    [WpfFact]
    public void Undo_removes_only_that_shapes_visual()
    {
        var (canvas, store, undo) = MakeCanvas();
        var committedHost = Assert.IsType<ShapeVisualHost>(canvas.Children[0]);

        canvas.BeginDrag(new Point(0, 0));
        canvas.UpdateDrag(new Point(10, 10));
        canvas.CommitDrag();
        canvas.BeginDrag(new Point(20, 20));
        canvas.UpdateDrag(new Point(30, 30));
        canvas.CommitDrag();

        Assert.Equal(2, committedHost.AddCount);

        undo.Undo();

        Assert.Equal(1, committedHost.RemoveCount);
        Assert.Equal(2, committedHost.AddCount); // the remaining shape was never re-added
        Assert.Single(store.ShapesFor("A"));
    }
}
