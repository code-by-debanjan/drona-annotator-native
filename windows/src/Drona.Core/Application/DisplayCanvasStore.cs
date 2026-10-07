using Drona.Core.Domain.Shapes;

namespace Drona.Core.Application;

// Spec 3.3/3.4: one list per display, created on demand, never dropped when a display disconnects
// (there is simply no "remove display" operation here - shapes persist until Undo or Clear all).
public sealed class DisplayCanvasStore
{
    private readonly Dictionary<string, List<Shape>> _byDisplay = [];

    public event EventHandler? Changed;

    public bool HasAnyShapes => _byDisplay.Values.Any(shapes => shapes.Count > 0);

    public IReadOnlyList<Shape> ShapesFor(string displayId) =>
        _byDisplay.TryGetValue(displayId, out var shapes) ? shapes : [];

    public void Add(string displayId, Shape shape)
    {
        GetOrCreate(displayId).Add(shape);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public bool RemoveById(string displayId, Guid shapeId)
    {
        var removed = GetOrCreate(displayId).RemoveAll(shape => shape.Id == shapeId) > 0;
        if (removed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return removed;
    }

    public void Clear()
    {
        _byDisplay.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyDictionary<string, IReadOnlyList<Shape>> SnapshotAll() =>
        _byDisplay.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<Shape>)pair.Value.ToList());

    public void RestoreAll(IReadOnlyDictionary<string, IReadOnlyList<Shape>> snapshot)
    {
        _byDisplay.Clear();
        foreach (var (displayId, shapes) in snapshot)
        {
            _byDisplay[displayId] = shapes.ToList();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private List<Shape> GetOrCreate(string displayId)
    {
        if (!_byDisplay.TryGetValue(displayId, out var shapes))
        {
            shapes = [];
            _byDisplay[displayId] = shapes;
        }

        return shapes;
    }
}
