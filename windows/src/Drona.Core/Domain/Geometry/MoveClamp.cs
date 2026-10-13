using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.Geometry;

public static class MoveClamp
{
    public static Vec2 Clamp(Shape shape, Vec2 delta, Rect2 displayBounds, double minVisible = 24)
    {
        var bounds = shape switch
        {
            ArrowShape arrow => BoundsOf(arrow.Start, arrow.End),
            RectShape rect => rect.Bounds,
            EllipseShape ellipse => ellipse.Bounds,
            ImageShape image => image.Bounds,
            PenShape pen => BoundsOf(pen.Points),
            TextShape text => new Rect2(text.Position.X, text.Position.Y, Math.Max(40, text.Text.Length * 9.5 + 12), 24),
            _ => new Rect2(0, 0, 0, 0),
        };

        var moved = new Rect2(bounds.X + delta.X, bounds.Y + delta.Y, bounds.Width, bounds.Height);
        var minX = displayBounds.X;
        var maxX = displayBounds.X + displayBounds.Width;
        var minY = displayBounds.Y;
        var maxY = displayBounds.Y + displayBounds.Height;

        var x = Math.Clamp(delta.X, minX - bounds.X, maxX - (bounds.X + bounds.Width));
        var y = Math.Clamp(delta.Y, minY - bounds.Y, maxY - (bounds.Y + bounds.Height));

        return new Vec2(x, y);
    }

    private static Rect2 BoundsOf(Vec2 a, Vec2 b)
    {
        var minX = Math.Min(a.X, b.X);
        var minY = Math.Min(a.Y, b.Y);
        var maxX = Math.Max(a.X, b.X);
        var maxY = Math.Max(a.Y, b.Y);
        return new Rect2(minX, minY, maxX - minX, maxY - minY);
    }

    private static Rect2 BoundsOf(IReadOnlyList<Vec2> points)
    {
        if (points.Count == 0)
        {
            return new Rect2(0, 0, 0, 0);
        }

        var minX = points.Min(point => point.X);
        var minY = points.Min(point => point.Y);
        var maxX = points.Max(point => point.X);
        var maxY = points.Max(point => point.Y);
        return new Rect2(minX, minY, maxX - minX, maxY - minY);
    }
}
