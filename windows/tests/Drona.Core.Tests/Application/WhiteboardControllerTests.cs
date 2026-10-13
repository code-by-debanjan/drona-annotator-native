using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Application;

// Roadmap Scenario 34 (WBD-1): the whiteboard state machine and its separate marks and history.
public class WhiteboardControllerTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    private sealed class NoEffects : IModeEffects
    {
        public void SetOverlaysClickThrough(bool enabled) { }
        public void SetToolbarVisible(bool visible) { }
        public void SetHotkeyScopeActive(HotkeyScope scope, bool active) { }
        public void BeginFrozenBackgroundCapture() { }
        public void ReleaseFrozenBackground() { }
    }

    private sealed class Rig
    {
        public Rig(params string[] displays)
        {
            Displays = [.. displays];
            Mode = new ModeController(new NoEffects());
            Board = new WhiteboardController(Mode, () => Displays);
        }

        public List<string> Displays { get; }
        public ModeController Mode { get; }
        public WhiteboardController Board { get; }
        public DisplayCanvasStore ScreenStore { get; } = new();
        public UndoCoordinator ScreenUndo { get; } = new();
    }

    private static RectShape NewShape(Guid? id = null) => new() { Id = id ?? Guid.NewGuid(), Style = TestStyle, Bounds = default };

    // contract: C-WB-1,C-WB-2,C-WB-3,C-WB-4,C-WB-5
    [Fact]
    public void Matches_shared_whiteboard_vectors()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("whiteboard.json")));
        foreach (var sequence in document.RootElement.GetProperty("sequences").EnumerateArray())
        {
            Run(sequence);
        }
    }

    private static void Run(JsonElement sequence)
    {
        var name = sequence.GetProperty("name").GetString();
        var rig = new Rig(sequence.GetProperty("displays").EnumerateArray().Select(item => item.GetString()!).ToArray());
        var steps = sequence.GetProperty("steps").EnumerateArray().ToList();
        var after = sequence.GetProperty("after").EnumerateArray().ToList();
        Assert.Equal(steps.Count, after.Count);

        for (var i = 0; i < steps.Count; i++)
        {
            Apply(rig, steps[i]);
            Check($"{name} (step {i}: {steps[i].GetProperty("op").GetString()})", rig, after[i]);
        }
    }

    private static void Apply(Rig rig, JsonElement step)
    {
        string Display() => step.GetProperty("display").GetString()!;
        switch (step.GetProperty("op").GetString())
        {
            case "open": rig.Board.Open(Display()); break;
            case "commit":
                var shape = NewShape(Id(step.GetProperty("id").GetString()!));
                if (rig.Board.IsVisible && rig.Board.DisplayId == Display())
                {
                    rig.Board.Undo.Execute(new CommitShapeCommand(rig.Board.Store, Display(), shape));
                }
                else
                {
                    rig.ScreenUndo.Execute(new CommitShapeCommand(rig.ScreenStore, Display(), shape));
                }
                break;
            case "undo":
                if (rig.Board.IsVisible) { rig.Board.Undo.Undo(rig.Board.DisplayId); } else { rig.ScreenUndo.Undo(); }
                break;
            case "redo":
                if (rig.Board.IsVisible) { rig.Board.Undo.Redo(rig.Board.DisplayId); } else { rig.ScreenUndo.Redo(); }
                break;
            case "toggleClickThrough": rig.Mode.Handle(ModeEvent.ToggleClickThrough); break;
            case "escape": rig.Mode.Handle(ModeEvent.Escape); break;
            case "hideToolbar": rig.Mode.Handle(ModeEvent.HideToolbar); break;
            case "quickAnnotate": rig.Mode.Handle(ModeEvent.QuickAnnotate); break;
            case "removeDisplay": rig.Displays.Remove(Display()); rig.Board.DisplaysChanged(); break;
            case "addDisplay": rig.Displays.Add(Display()); rig.Board.DisplaysChanged(); break;
            case "color": rig.Board.Color = step.GetProperty("value").GetString()!; break;
            default: throw new InvalidOperationException("Unknown op.");
        }
    }

    private static void Check(string context, Rig rig, JsonElement expected)
    {
        foreach (var property in expected.EnumerateObject())
        {
            switch (property.Name)
            {
                case "board": Assert.True(property.Value.GetString() == rig.Board.DisplayId, $"{context}: board {rig.Board.DisplayId}"); break;
                case "visible": Assert.True(property.Value.GetBoolean() == rig.Board.IsVisible, $"{context}: visible {rig.Board.IsVisible}"); break;
                case "mode": Assert.True(property.Value.GetString() == rig.Mode.Current.ToString(), $"{context}: mode {rig.Mode.Current}"); break;
                case "color": Assert.True(property.Value.GetString() == rig.Board.Color, $"{context}: color {rig.Board.Color}"); break;
                case "boardShapes": CheckShapes(context + " board", rig.Board.Store, property.Value); break;
                case "screenShapes": CheckShapes(context + " screen", rig.ScreenStore, property.Value); break;
                default: throw new InvalidOperationException($"Unknown expectation {property.Name}.");
            }
        }
    }

    private static void CheckShapes(string context, DisplayCanvasStore store, JsonElement expected)
    {
        foreach (var display in expected.EnumerateObject())
        {
            var ids = display.Value.EnumerateArray().Select(item => item.GetString()!).ToList();
            var actual = store.ShapesFor(display.Name).Select(shape => ids.FirstOrDefault(candidate => Id(candidate) == shape.Id) ?? shape.Id.ToString()).ToList();
            Assert.True(ids.SequenceEqual(actual), $"{context}, display {display.Name}: expected [{string.Join(',', ids)}] but got [{string.Join(',', actual)}]");
        }
    }

    private static Guid Id(string vectorId) => new(MD5.HashData(Encoding.UTF8.GetBytes(vectorId)));

    // contract: C-WB-3
    [Fact]
    public void The_board_has_its_own_per_display_history_separate_from_the_screen()
    {
        var rig = new Rig("A", "B");
        rig.Board.Open("A");
        rig.Board.Undo.Execute(new CommitShapeCommand(rig.Board.Store, "A", NewShape()));
        rig.ScreenUndo.Execute(new CommitShapeCommand(rig.ScreenStore, "A", NewShape()));

        rig.Board.Undo.Undo("A");

        Assert.Empty(rig.Board.Store.ShapesFor("A"));
        Assert.Single(rig.ScreenStore.ShapesFor("A"));
        Assert.True(rig.ScreenUndo.CanUndo);
        Assert.True(rig.Board.Undo.PerDisplay);
    }

    // contract: C-WB-3
    [Fact]
    public void The_board_history_depth_cap_applies()
    {
        var rig = new Rig("A");
        for (var i = 0; i < UndoCoordinator.MaxDepth + 5; i++)
        {
            rig.Board.Undo.Execute(new CommitShapeCommand(rig.Board.Store, "A", NewShape()));
        }

        for (var i = 0; i < UndoCoordinator.MaxDepth + 5; i++) { rig.Board.Undo.Undo("A"); }

        Assert.Equal(5, rig.Board.Store.ShapesFor("A").Count);
    }

    // contract: C-WB-1
    [Fact]
    public void Opening_from_Background_enters_Drawing_so_the_toolbar_is_available()
    {
        var rig = new Rig("A");

        Assert.True(rig.Board.Open("A"));

        Assert.Equal(AppMode.Drawing, rig.Mode.Current);
        Assert.True(rig.Board.IsVisible);
    }

    // contract: C-WB-1
    [Fact]
    public void Opening_from_click_through_resumes_Drawing()
    {
        var rig = new Rig("A");
        rig.Mode.Handle(ModeEvent.ShowToolbar);
        rig.Mode.Handle(ModeEvent.ToggleClickThrough);
        Assert.Equal(AppMode.ClickThroughWithToolbar, rig.Mode.Current);

        rig.Board.Open("A");

        Assert.Equal(AppMode.Drawing, rig.Mode.Current);
        Assert.True(rig.Board.IsVisible);
    }

    // contract: C-WB-5
    [Fact]
    public void A_removed_display_closes_the_board_once_and_reports_it()
    {
        var rig = new Rig("A", "B");
        rig.Board.Open("B");
        var closedForRemoval = 0;
        rig.Board.ClosedForRemovedDisplay += (_, _) => closedForRemoval++;

        rig.Displays.Remove("B");
        rig.Board.DisplaysChanged();
        rig.Board.DisplaysChanged();

        Assert.False(rig.Board.IsOpen);
        Assert.Equal(1, closedForRemoval);
    }

    [Fact]
    public void Changed_is_raised_for_open_color_close_and_mode_changes()
    {
        var rig = new Rig("A");
        var raised = 0;
        rig.Board.Changed += (_, _) => raised++;

        rig.Board.Open("A");
        var afterOpen = raised;
        rig.Board.Color = "#000000";
        var afterColor = raised;
        rig.Board.Color = "#000000"; // unchanged: no event
        rig.Mode.Handle(ModeEvent.Escape);

        Assert.True(afterOpen >= 2);
        Assert.Equal(afterOpen + 1, afterColor);
        Assert.Equal(afterColor + 1, raised);
        Assert.False(rig.Board.IsOpen);
    }
}
