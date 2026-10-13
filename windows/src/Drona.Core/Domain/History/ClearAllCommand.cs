using Drona.Core.Application;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.History;

public sealed class ClearAllCommand(DisplayCanvasStore store) : IHistoryCommand
{
    private IReadOnlyDictionary<string, IReadOnlyList<Shape>>? _snapshot;

    // Every display that held marks when it ran (or holds marks now, before it runs).
    public IReadOnlySet<string> DisplayIds => (_snapshot ?? store.SnapshotAll())
        .Where(pair => pair.Value.Count > 0).Select(pair => pair.Key).ToHashSet();

    public void Do()
    {
        _snapshot = store.SnapshotAll();
        store.Clear();
    }

    public void Undo()
    {
        if (_snapshot is { } snapshot)
        {
            store.RestoreAll(snapshot);
        }
    }
}
