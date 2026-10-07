using Drona.Core.Application;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.History;

public sealed class ClearAllCommand(DisplayCanvasStore store) : IHistoryCommand
{
    private IReadOnlyDictionary<string, IReadOnlyList<Shape>>? _snapshot;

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
