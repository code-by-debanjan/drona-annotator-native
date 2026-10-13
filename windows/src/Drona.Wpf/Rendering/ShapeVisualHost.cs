using System.Windows;
using System.Windows.Media;
using Drona.Core.Domain.Shapes;

namespace Drona.Wpf.Rendering;

// Spec 5.4: one DrawingVisual per committed shape, so an Undo of one shape repaints only that
// shape's visual, never the whole canvas. Never hit-testable: the overlay must stay click-through.
public sealed class ShapeVisualHost : FrameworkElement
{
    private readonly VisualCollection _visuals;
    private readonly Dictionary<Guid, DrawingVisual> _byId = [];
    private readonly Dictionary<Guid, Shape> _shapesById = [];

    public ShapeVisualHost()
    {
        _visuals = new VisualCollection(this);
        IsHitTestVisible = false;
    }

    // Test-only render counters (Roadmap Scenario 5: "verified by a render counter in a test").
    public int AddCount { get; private set; }

    public int RemoveCount { get; private set; }

    public int VisualCount => _visuals.Count;

    protected override int VisualChildrenCount => _visuals.Count;

    protected override Visual GetVisualChild(int index) => _visuals[index];

    public void Add(Shape shape)
    {
        var visual = new DrawingVisual { Opacity = shape.Style.Opacity }; // group opacity, Spec 3.2
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var context = visual.RenderOpen())
        {
            ShapeRenderer.Draw(context, shape, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }

        _visuals.Add(visual);
        _byId[shape.Id] = visual;
        _shapesById[shape.Id] = shape;
        AddCount++;
    }

    public void Remove(Guid id)
    {
        if (_byId.Remove(id, out var visual))
        {
            _visuals.Remove(visual);
            _shapesById.Remove(id);
            RemoveCount++;
        }
    }

    // Reconciles against the current committed list by id, adding and removing only the deltas -
    // unchanged shapes are never touched (and so never re-rendered).
    public void Sync(IReadOnlyList<Shape> shapes)
    {
        var currentIds = new HashSet<Guid>(shapes.Select(shape => shape.Id));
        foreach (var staleId in _byId.Keys.Where(id => !currentIds.Contains(id)).ToList())
        {
            Remove(staleId);
        }

        foreach (var shape in shapes)
        {
            if (!_byId.ContainsKey(shape.Id))
            {
                Add(shape);
            }
            else if (!Equals(_shapesById[shape.Id], shape))
            {
                var visual = _byId[shape.Id];
                visual.Opacity = shape.Style.Opacity;
                using (var context = visual.RenderOpen())
                {
                    ShapeRenderer.Draw(context, shape, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                }
                _shapesById[shape.Id] = shape;
            }
        }
    }
}
