using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Drona.Core.Application;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Domain.History;

public class HistorySequenceTests
{
    private static readonly Style TestStyle = Style.Create(Swatches.All[0], 1.0, 4, 24);

    // contract: C-HIST-1,C-HIST-2,C-HIST-3,C-HIST-6,C-HIST-8
    [Fact]
    public void Matches_shared_history_sequence_vectors()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("history-sequences.json")));
        foreach (var sequence in document.RootElement.GetProperty("sequences").EnumerateArray())
        {
            Run(sequence);
        }
    }

    private static void Run(JsonElement sequence)
    {
        var store = new DisplayCanvasStore();
        var coordinator = new UndoCoordinator();
        var perDisplay = sequence.TryGetProperty("perDisplayUndo", out var flag) && flag.GetBoolean();
        coordinator.SetPerDisplay(perDisplay);
        var steps = sequence.GetProperty("steps").EnumerateArray().ToList();
        var afterStates = sequence.GetProperty("after").EnumerateArray().ToList();
        var name = sequence.GetProperty("name").GetString();

        Assert.Equal(steps.Count, afterStates.Count);

        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            switch (step.GetProperty("op").GetString())
            {
                case "commit":
                    var display = step.GetProperty("display").GetString()!;
                    var id = step.GetProperty("id").GetString()!;
                    var shape = new RectShape { Id = DeterministicId(id), Style = TestStyle, Bounds = default };
                    coordinator.Execute(new CommitShapeCommand(store, display, shape));
                    break;
                case "undo":
                    coordinator.Undo(Target(step));
                    break;
                case "redo":
                    coordinator.Redo(Target(step));
                    break;
                case "clear":
                    coordinator.Execute(perDisplay
                        ? new ClearDisplayCommand(store, Target(step)!)
                        : new ClearAllCommand(store));
                    break;
            }

            AssertState($"{name} (step {i})", afterStates[i], store);
        }
    }

    private static string? Target(JsonElement step) =>
        step.TryGetProperty("target", out var target) ? target.GetString() : null;

    private static void AssertState(string context, JsonElement expected, DisplayCanvasStore store)
    {
        foreach (var displayProperty in expected.EnumerateObject())
        {
            var expectedIds = displayProperty.Value.EnumerateArray().Select(e => e.GetString()!).ToList();
            var actualIds = store.ShapesFor(displayProperty.Name).Select(s => IdToString(s.Id, expectedIds)).ToList();

            Assert.True(
                expectedIds.SequenceEqual(actualIds),
                $"{context}, display {displayProperty.Name}: expected [{string.Join(',', expectedIds)}] but got [{string.Join(',', actualIds)}]");
        }
    }

    // Resolves a shape's deterministic Guid back to whichever vector id produced it, for assertion messages.
    private static string IdToString(Guid shapeId, IReadOnlyList<string> candidates) =>
        candidates.FirstOrDefault(candidate => DeterministicId(candidate) == shapeId) ?? shapeId.ToString();

    private static Guid DeterministicId(string vectorId) => new(MD5.HashData(Encoding.UTF8.GetBytes(vectorId)));
}
