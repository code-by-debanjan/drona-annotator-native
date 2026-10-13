using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.History;

public sealed class MoveShapeCommand(DisplayCanvasStore store, string displayId, Guid shapeId, Vec2 delta) : IHistoryCommand
{
    private readonly DisplayCanvasStore _store = store;
    private readonly string _displayId = displayId;
    private readonly Guid _shapeId = shapeId;
    private readonly Vec2 _delta = delta;
    private Shape? _before;
    private int _index;

    public IReadOnlySet<string> DisplayIds { get; } = new HashSet<string> { displayId };

    public void Do()
    {
        var shape = _store.GetById(_displayId, _shapeId);
        if (shape is null || _delta == default)
        {
            return;
        }

        _before = shape;
        _index = _store.IndexOf(_displayId, _shapeId);
        _store.ReplaceAt(_displayId, _index, ShapeTranslator.Translate(shape, _delta));
    }

    public void Undo()
    {
        if (_before is null)
        {
            return;
        }

        _store.ReplaceAt(_displayId, _index, _before);
    }
}
