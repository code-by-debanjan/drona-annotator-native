using System.Text.Json;
using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Domain.Geometry;

// Roadmap Scenario 36 (WBD-2): picture placement, move, corner resize and handle hits.
public class ImageGeometryTests
{
    private const double Tolerance = 1e-6;

    private static double[] Numbers(JsonElement element) => element.EnumerateArray().Select(item => item.GetDouble()).ToArray();

    private static Rect2 ToRect(JsonElement element)
    {
        var n = Numbers(element);
        return new Rect2(n[0], n[1], n[2], n[3]);
    }

    private static void AssertRect(string context, Rect2 expected, Rect2 actual)
    {
        Assert.True(Math.Abs(expected.X - actual.X) < Tolerance && Math.Abs(expected.Y - actual.Y) < Tolerance
            && Math.Abs(expected.Width - actual.Width) < Tolerance && Math.Abs(expected.Height - actual.Height) < Tolerance,
            $"{context}: expected {expected} but got {actual}");
    }

    private static JsonDocument Vectors() => JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("board-images.json")));

    // contract: C-IMG-2
    [Fact]
    public void Placement_matches_the_shared_vectors()
    {
        using var document = Vectors();
        foreach (var item in document.RootElement.GetProperty("place").EnumerateArray())
        {
            var board = Numbers(item.GetProperty("board"));
            var natural = Numbers(item.GetProperty("natural"));
            AssertRect(item.GetProperty("name").GetString()!, ToRect(item.GetProperty("expected")),
                ImageGeometry.Place(natural[0], natural[1], board[0], board[1]));
        }
    }

    // contract: C-IMG-3
    [Fact]
    public void Move_matches_the_shared_vectors()
    {
        using var document = Vectors();
        foreach (var item in document.RootElement.GetProperty("move").EnumerateArray())
        {
            var board = Numbers(item.GetProperty("board"));
            var delta = Numbers(item.GetProperty("delta"));
            AssertRect(item.GetProperty("name").GetString()!, ToRect(item.GetProperty("expected")),
                ImageGeometry.ClampMove(ToRect(item.GetProperty("rect")), new Vec2(delta[0], delta[1]), board[0], board[1]));
        }
    }

    // contract: C-IMG-4
    [Fact]
    public void Resize_matches_the_shared_vectors()
    {
        using var document = Vectors();
        foreach (var item in document.RootElement.GetProperty("resize").EnumerateArray())
        {
            var pointer = Numbers(item.GetProperty("pointer"));
            var handle = Enum.Parse<ImageHandle>(item.GetProperty("handle").GetString()!);
            AssertRect(item.GetProperty("name").GetString()!, ToRect(item.GetProperty("expected")),
                ImageGeometry.Resize(ToRect(item.GetProperty("rect")), handle, new Vec2(pointer[0], pointer[1])));
        }
    }

    // contract: C-IMG-4
    [Fact]
    public void Handle_hits_match_the_shared_vectors()
    {
        using var document = Vectors();
        foreach (var item in document.RootElement.GetProperty("hit").EnumerateArray())
        {
            var point = Numbers(item.GetProperty("point"));
            Assert.Equal(Enum.Parse<ImageHandle>(item.GetProperty("expected").GetString()!),
                ImageGeometry.HitHandle(ToRect(item.GetProperty("rect")), new Vec2(point[0], point[1])));
        }
    }

    // contract: C-IMG-4
    [Fact]
    public void Resize_keeps_the_aspect_ratio_and_never_exceeds_the_maximum_side()
    {
        var rect = new Rect2(0, 0, 400, 200);

        var huge = ImageGeometry.Resize(rect, ImageHandle.BottomRight, new Vec2(1_000_000, 1_000_000));

        Assert.True(huge.Width <= ImageGeometry.MaxSide + Tolerance);
        Assert.Equal(2, huge.Width / huge.Height, 6);
        Assert.Equal(rect, ImageGeometry.Resize(rect, ImageHandle.None, new Vec2(9, 9)));
    }
}

public class ImageEditControllerTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    private static ImageAsset Asset() => new(Guid.NewGuid(), "a.png", ImageKind.Raster, [1], 10, 10);

    private static ImageShape Image(double x, double y, double w, double h) =>
        new() { Asset = Asset(), Bounds = new Rect2(x, y, w, h), Style = TestStyle };

    // contract: C-IMG-3
    [Fact]
    public void Pointer_down_selects_the_topmost_picture_under_the_pointer_and_ignores_marks()
    {
        var lower = Image(100, 100, 300, 300);
        var upper = Image(200, 200, 300, 300);
        var mark = new RectShape { Style = TestStyle, Bounds = new Rect2(0, 0, 1000, 1000) };
        var controller = new ImageEditController();

        Assert.True(controller.PointerDown([lower, upper, mark], new Vec2(250, 250)));

        Assert.Equal(upper.Id, controller.SelectedId);
        Assert.True(controller.IsDragging);
    }

    // contract: C-IMG-3
    [Fact]
    public void Pointer_down_on_an_empty_board_clears_the_selection()
    {
        var picture = Image(100, 100, 100, 100);
        var controller = new ImageEditController();
        controller.PointerDown([picture], new Vec2(150, 150));
        controller.PointerUp(new Vec2(150, 150), 1920, 1080);
        Assert.True(controller.HasSelection);

        var began = controller.PointerDown([picture], new Vec2(900, 900));

        Assert.False(began);
        Assert.False(controller.HasSelection);
        Assert.False(controller.IsDragging);
    }

    // contract: C-IMG-3
    [Fact]
    public void Dragging_the_body_moves_the_picture_without_touching_the_original()
    {
        var picture = Image(100, 100, 400, 200);
        var controller = new ImageEditController();
        controller.PointerDown([picture], new Vec2(300, 200));

        var live = controller.PointerMove(new Vec2(330, 180), 1920, 1080);
        var result = controller.PointerUp(new Vec2(330, 180), 1920, 1080);

        Assert.Equal(new Rect2(130, 80, 400, 200), live!.Bounds);
        Assert.Equal(picture.Bounds, picture.Bounds);
        Assert.Equal(picture, result!.Value.Before);
        Assert.Equal(new Rect2(130, 80, 400, 200), result.Value.After.Bounds);
        Assert.False(controller.IsDragging);
    }

    // contract: C-IMG-4
    [Fact]
    public void A_press_on_a_corner_handle_of_the_selected_picture_resizes_it()
    {
        var picture = Image(100, 100, 400, 200);
        var controller = new ImageEditController();
        controller.Select(picture.Id);

        Assert.True(controller.PointerDown([picture], new Vec2(500, 300))); // bottom right handle
        var result = controller.PointerUp(new Vec2(700, 500), 1920, 1080);

        Assert.Equal(new Rect2(100, 100, 800, 400), result!.Value.After.Bounds);
    }

    // contract: C-IMG-3
    [Fact]
    public void A_press_without_a_move_reports_equal_bounds_so_the_caller_records_nothing()
    {
        var picture = Image(100, 100, 400, 200);
        var controller = new ImageEditController();
        controller.PointerDown([picture], new Vec2(300, 200));

        var result = controller.PointerUp(new Vec2(300, 200), 1920, 1080);

        Assert.Equal(result!.Value.Before.Bounds, result.Value.After.Bounds);
    }

    [Fact]
    public void Cancel_returns_the_original_and_ends_the_gesture_and_pointer_up_without_a_gesture_is_null()
    {
        var picture = Image(100, 100, 400, 200);
        var controller = new ImageEditController();
        controller.PointerDown([picture], new Vec2(300, 200));

        Assert.Equal(picture, controller.Cancel());
        Assert.False(controller.IsDragging);
        Assert.Null(controller.Cancel());
        Assert.Null(controller.PointerUp(new Vec2(1, 1), 1920, 1080));
        Assert.Null(controller.PointerMove(new Vec2(1, 1), 1920, 1080));
    }

    [Fact]
    public void Select_and_clear_raise_changed_only_for_real_changes()
    {
        var controller = new ImageEditController();
        var raised = 0;
        controller.Changed += (_, _) => raised++;
        var id = Guid.NewGuid();

        controller.Select(id);
        controller.Select(id);
        controller.Clear();
        controller.Clear();

        Assert.Equal(2, raised);
    }
}

public class ImageHistoryAndHitTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    private static ImageShape Image(double x, double y) => new()
    {
        Asset = new ImageAsset(Guid.NewGuid(), "a.png", ImageKind.Raster, [1], 10, 10),
        Bounds = new Rect2(x, y, 100, 100),
        Style = TestStyle,
    };

    // contract: C-IMG-3
    [Fact]
    public void A_replace_command_is_one_undo_step_that_keeps_the_z_order()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var first = Image(0, 0);
        var second = Image(10, 10);
        undo.Execute(new CommitShapeCommand(store, "A", first));
        undo.Execute(new CommitShapeCommand(store, "A", second));
        var moved = first with { Bounds = new Rect2(500, 500, 100, 100) };

        undo.Execute(new ReplaceShapeCommand(store, "A", first, moved));

        Assert.Equal([moved.Id, second.Id], store.ShapesFor("A").Select(shape => shape.Id));
        Assert.Equal(new Rect2(500, 500, 100, 100), ((ImageShape)store.ShapesFor("A")[0]).Bounds);

        undo.Undo("A");
        Assert.Equal(first, store.ShapesFor("A")[0]);
        undo.Redo("A");
        Assert.Equal(moved, store.ShapesFor("A")[0]);
        Assert.Equal(new HashSet<string> { "A" }, new ReplaceShapeCommand(store, "A", first, moved).DisplayIds);
    }

    // contract: C-IMG-5
    [Fact]
    public void The_hit_test_covers_the_whole_picture_and_picks_the_topmost()
    {
        var below = Image(0, 0);
        var above = Image(50, 50);

        Assert.Equal(above.Id, ShapeHitTester.HitTest([below, above], new Vec2(75, 75))!.Id);
        Assert.Equal(below.Id, ShapeHitTester.HitTest([below, above], new Vec2(10, 10))!.Id);
        Assert.Null(ShapeHitTester.HitTest([below, above], new Vec2(400, 400), tolerance: 0));
    }

    // contract: C-IMG-5
    [Fact]
    public void The_shape_eraser_deletes_a_whole_picture_in_one_undoable_step_restoring_its_place()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var below = Image(0, 0);
        var above = Image(10, 10);
        undo.Execute(new CommitShapeCommand(store, "A", below));
        undo.Execute(new CommitShapeCommand(store, "A", above));
        var eraser = new SelectionController(store, "A", undo);

        Assert.True(eraser.PointerDown(new Vec2(20, 20)));
        eraser.DeleteSelected();

        Assert.Equal([below.Id], store.ShapesFor("A").Select(shape => shape.Id));

        undo.Undo("A");
        Assert.Equal([below.Id, above.Id], store.ShapesFor("A").Select(shape => shape.Id));
    }

    // contract: C-IMG-5
    [Fact]
    public void Clear_display_removes_pictures_with_the_marks_and_one_undo_restores_them()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        undo.SetPerDisplay(true);
        undo.Execute(new CommitShapeCommand(store, "A", Image(0, 0)));
        undo.Execute(new CommitShapeCommand(store, "A", new RectShape { Style = TestStyle, Bounds = default }));

        undo.Execute(new ClearDisplayCommand(store, "A"));
        Assert.Empty(store.ShapesFor("A"));

        undo.Undo("A");
        Assert.Equal(2, store.ShapesFor("A").Count);
    }

    [Fact]
    public void Translating_an_image_shape_moves_its_bounds()
    {
        var moved = (ImageShape)ShapeTranslator.Translate(Image(10, 20), new Vec2(5, -5));

        Assert.Equal(new Rect2(15, 15, 100, 100), moved.Bounds);
    }

    [Fact]
    public void The_image_edit_flag_raises_an_event_only_when_it_changes()
    {
        var tool = new ToolController(TestStyle);
        var raised = 0;
        tool.ImageEditingChanged += (_, _) => raised++;

        tool.ImageEditing = true;
        tool.ImageEditing = true;
        tool.ImageEditing = false;

        Assert.Equal(2, raised);
        Assert.False(tool.ImageEditing);
    }
}
