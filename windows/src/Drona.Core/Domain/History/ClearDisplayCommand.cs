using Drona.Core.Application;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.History;

// Scenario 32: Clear all while per-display undo is on - clears one display and is one undo step for it.
public sealed class ClearDisplayCommand(DisplayCanvasStore store, string displayId) : IHistoryCommand
{
    private IReadOnlyList<Shape> _snapshot = [];

    public IReadOnlySet<string> DisplayIds { get; } = new HashSet<string> { displayId };

    public void Do()
    {
        _snapshot = store.ShapesFor(displayId).ToList();
        store.ClearDisplay(displayId);
    }

    public void Undo() => store.RestoreDisplay(displayId, _snapshot);
}
