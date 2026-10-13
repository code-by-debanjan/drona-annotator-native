using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Drona.Core.Application;
using Drona.Core.Domain.Shapes;

namespace Drona.Wpf.Rendering;

// Spec 3.17: the outline and four corner handles of the selected picture. Overlay-only (never in an exported image)
// and never hit-testable.
public sealed class ImageSelectionLayer : Canvas
{
    private static readonly Brush Accent = Freeze(new SolidColorBrush(Color.FromRgb(0x2F, 0x80, 0xED)));

    public ImageSelectionLayer()
    {
        IsHitTestVisible = false;
    }

    public void Show(ImageShape? shape)
    {
        Children.Clear();
        if (shape is null) { return; }
        var b = shape.Bounds;
        var outline = new System.Windows.Shapes.Rectangle { Width = b.Width, Height = b.Height, Stroke = Accent, StrokeThickness = 1.5 };
        SetLeft(outline, b.X);
        SetTop(outline, b.Y);
        Children.Add(outline);
        foreach (var (x, y) in new[] { (b.X, b.Y), (b.X + b.Width, b.Y), (b.X, b.Y + b.Height), (b.X + b.Width, b.Y + b.Height) })
        {
            var handle = new System.Windows.Shapes.Rectangle
            {
                Width = Drona.Core.Domain.Geometry.ImageGeometry.HandleSize,
                Height = Drona.Core.Domain.Geometry.ImageGeometry.HandleSize,
                Fill = Brushes.White,
                Stroke = Accent,
                StrokeThickness = 1.5,
            };
            SetLeft(handle, x - (handle.Width / 2));
            SetTop(handle, y - (handle.Height / 2));
            Children.Add(handle);
        }
    }

    private static Brush Freeze(SolidColorBrush brush)
    {
        brush.Freeze();
        return brush;
    }
}
