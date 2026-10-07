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
