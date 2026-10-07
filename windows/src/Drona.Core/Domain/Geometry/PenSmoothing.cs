namespace Drona.Core.Domain.Geometry;

public readonly record struct PenSegment(Vec2 Control, Vec2 End);

// moveTo Start, quadTo(Control, End) for each Segment in order, then lineTo LineTo (if not null).
public sealed record SmoothedPath(IReadOnlyList<Vec2> KeptPoints, Vec2? Start, IReadOnlyList<PenSegment> Segments, Vec2? LineTo);

// Spec 3.2: drop points closer than minDistance to the previously kept point, then build quadratic
// segments through the midpoints of consecutive kept points.
public static class PenSmoothing
{
    public const double DefaultMinDistance = 1.5;

    public static SmoothedPath Smooth(IReadOnlyList<Vec2> points, double minDistance = DefaultMinDistance)
    {
        if (points.Count == 0)
        {
            return new SmoothedPath([], null, [], null);
        }

        var kept = new List<Vec2> { points[0] };
        for (var i = 1; i < points.Count; i++)
        {
            var last = kept[^1];
            var candidate = points[i];
            var dx = candidate.X - last.X;
            var dy = candidate.Y - last.Y;
            if (Math.Sqrt((dx * dx) + (dy * dy)) >= minDistance)
            {
                kept.Add(candidate);
            }
        }

        if (kept.Count < 2)
        {
            return new SmoothedPath(kept, kept[0], [], null);
        }

        var segments = new List<PenSegment>();
        for (var i = 1; i < kept.Count - 1; i++)
        {
            segments.Add(new PenSegment(kept[i], Midpoint(kept[i], kept[i + 1])));
        }

        return new SmoothedPath(kept, kept[0], segments, kept[^1]);
    }

    private static Vec2 Midpoint(Vec2 a, Vec2 b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);
}
