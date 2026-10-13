using Drona.Core.Application;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.History;

public sealed class DeleteShapeCommand(DisplayCanvasStore store, string displayId, Shape shape, int index) : IHistoryCommand
{
    private readonly DisplayCanvasStore _store = store;
    private readonly string _displayId = displayId;
    private readonly Shape _shape = shape;
    private readonly int _index = index;

    public IReadOnlySet<string> DisplayIds { get; } = new HashSet<string> { displayId };

    public void Do() => _store.RemoveById(_displayId, _shape.Id);

    public void Undo() => _store.InsertAt(_displayId, _index, _shape);
}
