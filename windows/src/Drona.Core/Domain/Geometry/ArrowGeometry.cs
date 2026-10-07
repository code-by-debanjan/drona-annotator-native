namespace Drona.Core.Domain.Geometry;

public readonly record struct ArrowHead(double HeadLength, Vec2 PointA, Vec2 PointB, Vec2 ShaftEnd);

// Spec 3.2: arrow head geometry, same numbers in both apps (shared/test-vectors/geometry.json).
public static class ArrowGeometry
{
    private const double HeadLengthPerWeight = 3.5;
    private const double HeadLengthBase = 8;
    private const double HeadHalfAngleDegrees = 28;

    public static ArrowHead Compute(Vec2 start, Vec2 end, double weight)
    {
        var headLength = (HeadLengthPerWeight * weight) + HeadLengthBase;
        var backAngle = Math.Atan2(end.Y - start.Y, end.X - start.X) + Math.PI;
        var halfAngle = HeadHalfAngleDegrees * Math.PI / 180;

        var pointA = new Vec2(
            end.X + (headLength * Math.Cos(backAngle + halfAngle)),
            end.Y + (headLength * Math.Sin(backAngle + halfAngle)));
        var pointB = new Vec2(
            end.X + (headLength * Math.Cos(backAngle - halfAngle)),
            end.Y + (headLength * Math.Sin(backAngle - halfAngle)));
        var shaftEnd = new Vec2((pointA.X + pointB.X) / 2, (pointA.Y + pointB.Y) / 2);

        return new ArrowHead(headLength, pointA, pointB, shaftEnd);
    }
}
