using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Application;

// Spec 3.17: selection and the move or resize gesture for whiteboard pictures. Pure: the caller supplies the
// shapes and applies the returned shapes (live preview), then records one ReplaceShapeCommand on release.
public sealed class ImageEditController
{
    private ImageShape? _before;
    private Vec2 _origin;
    private ImageHandle _handle;

    public Guid SelectedId { get; private set; } = Guid.Empty;

    public bool HasSelection => SelectedId != Guid.Empty;

    public bool IsDragging => _before is not null;

    public event EventHandler? Changed;

    public void Select(Guid id)
    {
        if (SelectedId == id) { return; }
        SelectedId = id;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        _before = null;
        if (!HasSelection) { return; }
        SelectedId = Guid.Empty;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // A press on a handle of the selected picture starts a resize; else on the topmost picture starts a move (and selects
    // it); else it clears the selection. Returns true when a gesture began.
    public bool PointerDown(IReadOnlyList<Shape> shapes, Vec2 point)
    {
        _before = null;
        if (shapes.OfType<ImageShape>().FirstOrDefault(shape => shape.Id == SelectedId) is { } selected
            && ImageGeometry.HitHandle(selected.Bounds, point) is var handle and not ImageHandle.None)
        {
            Begin(selected, point, handle);
            return true;
        }

        for (var index = shapes.Count - 1; index >= 0; index--)
        {
            if (shapes[index] is ImageShape image && ImageGeometry.Contains(image.Bounds, point))
            {
                Select(image.Id);
                Begin(image, point, ImageHandle.None);
                return true;
            }
        }

        Clear();
        return false;
    }

    // The picture as it should look now (the original is never modified).
    public ImageShape? PointerMove(Vec2 point, double boardWidth, double boardHeight)
    {
        if (_before is null) { return null; }
        var bounds = _handle == ImageHandle.None
            ? ImageGeometry.ClampMove(_before.Bounds, point - _origin, boardWidth, boardHeight)
            : ImageGeometry.Resize(_before.Bounds, _handle, point);
        return _before with { Bounds = bounds };
    }

    // Ends the gesture; null when no gesture was active. The caller compares the two shapes: equal bounds mean
    // nothing changed and the original must be put back (a preview may have been applied).
    public (ImageShape Before, ImageShape After)? PointerUp(Vec2 point, double boardWidth, double boardHeight)
    {
        var before = _before;
        var after = PointerMove(point, boardWidth, boardHeight);
        _before = null;
        return before is null || after is null ? null : (before, after);
    }

    // Abandons the gesture; returns the original picture so the caller can restore it.
    public ImageShape? Cancel()
    {
        var before = _before;
        _before = null;
        return before;
    }

    private void Begin(ImageShape shape, Vec2 point, ImageHandle handle)
    {
        _before = shape;
        _origin = point;
        _handle = handle;
    }
}
