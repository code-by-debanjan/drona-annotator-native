using System.Diagnostics;
using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Rendering;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Rendering;

public class CanvasPerformanceTests
{
    private static readonly CoreStyle TestStyle = CoreStyle.Create(Swatches.All[0], 1.0, 4, 24);

    // Roadmap Scenario 6 acceptance: "Given 2,000 mixed shapes, when the canvas redraws after Undo,
    // then it stays responsive." No exact number is given in Spec 5.8, so this is a generous,
    // regression-catching floor (documented in docs/DECISIONS.md), not a tight hardware benchmark -
    // real profiling on a laptop (roadmap step 6) still needs a human.
    [WpfFact]
    public void Undo_after_2000_mixed_shapes_resyncs_quickly()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var host = new ShapeVisualHost();
        var tool = new ToolController(TestStyle);
        var shapes = new List<Shape>();

        var kinds = new[] { Tool.Arrow, Tool.Rectangle, Tool.Ellipse, Tool.Pen };
        for (var i = 0; i < 2000; i++)
        {
            tool.CurrentTool = kinds[i % kinds.Length];
            var shape = tool.BeginDrag(new Vec2(i % 100, i % 100));
            shape = tool.UpdateDrag(shape, new Vec2((i % 100) + 10, (i % 100) + 10));
            shapes.Add(shape);
            undo.Execute(new CommitShapeCommand(store, "A", shape));
        }

        host.Sync(store.ShapesFor("A"));
        Assert.Equal(2000, host.VisualCount);

        var stopwatch = Stopwatch.StartNew();
        undo.Undo();
        host.Sync(store.ShapesFor("A"));
        stopwatch.Stop();

        Assert.Equal(1999, host.VisualCount);
        Assert.True(
            stopwatch.ElapsedMilliseconds < 200,
            $"Resync after Undo took {stopwatch.ElapsedMilliseconds} ms, expected well under 200 ms.");
    }
}
