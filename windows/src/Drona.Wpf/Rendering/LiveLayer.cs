using System.Windows;
using System.Windows.Media;
using Drona.Core.Domain.Shapes;

namespace Drona.Wpf.Rendering;

// Spec 5.4: a single DrawingVisual, redrawn on every pointer move while a shape is in progress.
// Never hit-testable: the overlay must stay click-through.
public sealed class LiveLayer : FrameworkElement
{
    private readonly VisualCollection _visuals;
    private readonly DrawingVisual _visual = new();

    public LiveLayer()
    {
        _visuals = new VisualCollection(this) { _visual };
        IsHitTestVisible = false;
    }

    // Test-only render counter (Roadmap Scenario 5: "verified by a render counter in a test").
    public int ShowCount { get; private set; }

    protected override int VisualChildrenCount => _visuals.Count;

    protected override Visual GetVisualChild(int index) => _visuals[index];

    public void Show(Shape shape)
    {
        Opacity = shape.Style.Opacity; // preview the real group opacity, matching the committed host
        using (var context = _visual.RenderOpen())
        {
            ShapeRenderer.Draw(context, shape, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }

        ShowCount++;
    }

    public void Clear()
    {
        using (_visual.RenderOpen())
        {
            // Opening and immediately disposing with no draw calls clears the visual's content.
        }
    }
}
