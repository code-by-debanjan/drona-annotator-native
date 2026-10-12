using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Application;

public sealed class SelectionController(DisplayCanvasStore store, string displayId, UndoCoordinator undo)
{
    private readonly DisplayCanvasStore _store = store;
    private readonly string _displayId = displayId;
    private readonly UndoCoordinator _undo = undo;
    private Vec2 _origin;
    private Vec2 _pendingDelta;

    public event EventHandler? Changed;

    public Guid SelectedShapeId { get; private set; } = Guid.Empty;

    public bool HasSelection => SelectedShapeId != Guid.Empty;

    public bool PointerDown(Vec2 point, double tolerance = 6)
    {
        var selected = ShapeHitTester.HitTest(_store.ShapesFor(_displayId), point, tolerance);
        if (selected is null)
        {
            Clear();
            return false;
        }

        SelectedShapeId = selected.Id;
        _origin = point;
        _pendingDelta = default;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void PointerMove(Vec2 point, double tolerance = 6)
    {
        if (!HasSelection)
        {
            return;
        }

        _pendingDelta = point - _origin;
    }

    public void PointerUp(Vec2 point, double tolerance = 6)
    {
        if (!HasSelection)
        {
            return;
        }

        var delta = point - _origin;
        if (delta == default)
        {
            return;
        }

        var shape = _store.GetById(_displayId, SelectedShapeId);
        if (shape is null)
        {
            Clear();
            return;
        }

        var clamped = MoveClamp.Clamp(shape, delta, new Rect2(0, 0, 10000, 10000));
        if (clamped == default)
        {
            return;
        }

        _undo.Execute(new MoveShapeCommand(_store, _displayId, SelectedShapeId, clamped));
        _origin = point;
        _pendingDelta = default;
    }

    public void DeleteSelected()
    {
        if (!HasSelection)
        {
            return;
        }

        var shape = _store.GetById(_displayId, SelectedShapeId);
        if (shape is null)
        {
            Clear();
            return;
        }

        var index = _store.IndexOf(_displayId, SelectedShapeId);
        _undo.Execute(new DeleteShapeCommand(_store, _displayId, shape, index));
        Clear();
    }

    public void Clear()
    {
        if (!HasSelection)
        {
            return;
        }

        SelectedShapeId = Guid.Empty;
        _pendingDelta = default;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
