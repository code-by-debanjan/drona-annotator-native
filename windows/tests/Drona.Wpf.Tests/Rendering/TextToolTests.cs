using System.Windows;
using Drona.Core.Application;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Overlay;
using Drona.Wpf.Rendering;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Rendering;

public class TextToolTests
{
    private static readonly CoreStyle TestStyle = CoreStyle.Create(Swatches.All[0], 1.0, 4, 24);

    private static (AnnotationCanvas Canvas, DisplayCanvasStore Store) MakeCanvas()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Text };
        var canvas = new AnnotationCanvas(store, undo, tool, "A");
        return (canvas, store);
    }

    // Roadmap Scenario 6 acceptance: "the user clicks, types and presses Enter (or clicks
    // elsewhere), then the text becomes a static shape."
    [WpfFact]
    public void Committing_non_empty_text_adds_a_static_text_shape()
    {
        var (canvas, store) = MakeCanvas();

        canvas.BeginTextEntry(new Point(30, 40));
        var box = Assert.IsType<TextEntryBox>(canvas.Children[canvas.Children.Count - 1]);
        box.Text = "hello";
        box.Commit();

        var committed = Assert.Single(store.ShapesFor("A"));
        var text = Assert.IsType<TextShape>(committed);
        Assert.Equal("hello", text.Text);
        Assert.Equal(30, text.Position.X);
        Assert.Equal(40, text.Position.Y);
        Assert.DoesNotContain(box, canvas.Children.Cast<object>());
    }

    // Roadmap Scenario 6 acceptance: "empty text commits nothing."
    [WpfFact]
    public void Committing_empty_text_commits_nothing()
    {
        var (canvas, store) = MakeCanvas();

        canvas.BeginTextEntry(new Point(0, 0));
        var box = Assert.IsType<TextEntryBox>(canvas.Children[canvas.Children.Count - 1]);
        box.Commit();

        Assert.Empty(store.ShapesFor("A"));
    }

    // Roadmap Scenario 6 acceptance: "Esc cancels."
    [WpfFact]
    public void Escape_cancels_even_with_text_typed()
    {
        var (canvas, store) = MakeCanvas();

        canvas.BeginTextEntry(new Point(0, 0));
        var box = Assert.IsType<TextEntryBox>(canvas.Children[canvas.Children.Count - 1]);
        box.Text = "discarded";
        box.Cancel();

        Assert.Empty(store.ShapesFor("A"));
        Assert.DoesNotContain(box, canvas.Children.Cast<object>());
    }

    [WpfFact]
    public void Begin_and_end_text_input_notify_the_host()
    {
        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(TestStyle) { CurrentTool = Tool.Text };
        var host = new RecordingTextInputHost();
        var canvas = new AnnotationCanvas(store, undo, tool, "A", host);

        canvas.BeginTextEntry(new Point(0, 0));
        Assert.Equal(1, host.BeginCount);
        Assert.Equal(0, host.EndCount);

        var box = Assert.IsType<TextEntryBox>(canvas.Children[canvas.Children.Count - 1]);
        box.Cancel();

        Assert.Equal(1, host.EndCount);
    }

    private sealed class RecordingTextInputHost : ITextInputHost
    {
        public int BeginCount { get; private set; }

        public int EndCount { get; private set; }

        public void BeginTextInput() => BeginCount++;

        public void EndTextInput() => EndCount++;
    }
}
