using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.Geometry;

public static class ShapeHitTester
{
    public static Shape? HitTest(IReadOnlyList<Shape> shapes, Vec2 point, double tolerance = 6)
    {
        for (var index = shapes.Count - 1; index >= 0; index--)
        {
            var shape = shapes[index];
            if (IsHit(shape, point, tolerance))
            {
                return shape;
            }
        }

        return null;
    }

    private static bool IsHit(Shape shape, Vec2 point, double tolerance) => shape switch
    {
        ArrowShape arrow => DistanceToArrow(point, arrow, tolerance) <= tolerance,
        RectShape rect => DistanceToRect(point, rect.Bounds, tolerance) <= tolerance,
        EllipseShape ellipse => DistanceToEllipse(point, ellipse.Bounds, tolerance) <= tolerance,
        PenShape pen => DistanceToPolyline(point, pen.Points, tolerance) <= tolerance,
        TextShape text => DistanceToTextBounds(point, text.Position, text.Text, tolerance) <= tolerance,
        ImageShape image => ImageGeometry.Contains(image.Bounds, point),
        _ => false,
    };

    private static double DistanceToArrow(Vec2 point, ArrowShape arrow, double tolerance)
    {
        var shaft = MinDistanceToSegment(point, arrow.Start, arrow.End);
        var headA = MinDistanceToSegment(point, arrow.End, ArrowHeadTip(arrow.Start, arrow.End));
        var headB = MinDistanceToSegment(point, arrow.End, ArrowHeadBase(arrow.Start, arrow.End));
        return Math.Min(Math.Min(shaft, headA), headB);
    }

    private static Vec2 ArrowHeadTip(Vec2 start, Vec2 end)
    {
        var direction = end - start;
        var length = Math.Sqrt(direction.X * direction.X + direction.Y * direction.Y);
        if (length < 0.001)
        {
            return end;
        }

        var unitX = direction.X / length;
        var unitY = direction.Y / length;
        var perpendicularX = -unitY;
        var perpendicularY = unitX;
        return new Vec2(end.X - (unitX * 14) + (perpendicularX * 6), end.Y - (unitY * 14) + (perpendicularY * 6));
    }

    private static Vec2 ArrowHeadBase(Vec2 start, Vec2 end)
    {
        var direction = end - start;
        var length = Math.Sqrt(direction.X * direction.X + direction.Y * direction.Y);
        if (length < 0.001)
        {
            return end;
        }

        var unitX = direction.X / length;
        var unitY = direction.Y / length;
        var perpendicularX = -unitY;
        var perpendicularY = unitX;
        return new Vec2(end.X - (unitX * 14) - (perpendicularX * 6), end.Y - (unitY * 14) - (perpendicularY * 6));
    }

    private static double DistanceToRect(Vec2 point, Rect2 bounds, double tolerance)
    {
        var left = bounds.X;
        var top = bounds.Y;
        var right = bounds.X + bounds.Width;
        var bottom = bounds.Y + bounds.Height;
        var segments = new[]
        {
            (new Vec2(left, top), new Vec2(right, top)),
            (new Vec2(right, top), new Vec2(right, bottom)),
            (new Vec2(right, bottom), new Vec2(left, bottom)),
            (new Vec2(left, bottom), new Vec2(left, top)),
        };

        return segments.Min(segment => MinDistanceToSegment(point, segment.Item1, segment.Item2));
    }

    private static double DistanceToEllipse(Vec2 point, Rect2 bounds, double tolerance)
    {
        var segments = new List<(Vec2 A, Vec2 B)>();
        const int steps = 64;
        for (var index = 0; index < steps; index++)
        {
            var angleA = index * (Math.PI * 2 / steps);
            var angleB = (index + 1) * (Math.PI * 2 / steps);
            var a = PointOnEllipse(bounds, angleA);
            var b = PointOnEllipse(bounds, angleB);
            segments.Add((a, b));
        }

        return segments.Min(segment => MinDistanceToSegment(point, segment.A, segment.B));
    }

    private static Vec2 PointOnEllipse(Rect2 bounds, double angle)
    {
        var centerX = bounds.X + (bounds.Width / 2.0);
        var centerY = bounds.Y + (bounds.Height / 2.0);
        var radiusX = bounds.Width / 2.0;
        var radiusY = bounds.Height / 2.0;
        return new Vec2(centerX + (radiusX * Math.Cos(angle)), centerY + (radiusY * Math.Sin(angle)));
    }

    private static double DistanceToPolyline(Vec2 point, IReadOnlyList<Vec2> points, double tolerance)
    {
        if (points.Count < 2)
        {
            return double.MaxValue;
        }

        var minimum = double.MaxValue;
        for (var index = 0; index < points.Count - 1; index++)
        {
            minimum = Math.Min(minimum, MinDistanceToSegment(point, points[index], points[index + 1]));
        }

        return minimum;
    }

    private static double DistanceToTextBounds(Vec2 point, Vec2 position, string text, double tolerance)
    {
        var width = Math.Max(40, text.Length * 9.5 + 12);
        var height = 24;
        var bounds = new Rect2(position.X, position.Y, width, height);
        if (point.X >= bounds.X - tolerance && point.X <= bounds.X + bounds.Width + tolerance
            && point.Y >= bounds.Y - tolerance && point.Y <= bounds.Y + bounds.Height + tolerance)
        {
            return 0;
        }

        return Math.Min(
            Math.Abs(point.X - (bounds.X + bounds.Width / 2.0)),
            Math.Abs(point.Y - (bounds.Y + bounds.Height / 2.0)));
    }

    private static double MinDistanceToSegment(Vec2 point, Vec2 a, Vec2 b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        if (Math.Abs(dx) < 0.0001 && Math.Abs(dy) < 0.0001)
        {
            return Math.Sqrt((point.X - a.X) * (point.X - a.X) + (point.Y - a.Y) * (point.Y - a.Y));
        }

        var t = ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / (dx * dx + dy * dy);
        t = Math.Clamp(t, 0, 1);
        var px = a.X + (t * dx);
        var py = a.Y + (t * dy);
        return Math.Sqrt((point.X - px) * (point.X - px) + (point.Y - py) * (point.Y - py));
    }
}
