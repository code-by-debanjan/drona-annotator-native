namespace Drona.Core.Domain.Geometry;

public readonly record struct Rect2(double X, double Y, double Width, double Height)
{
    public static Rect2 FromPoints(Vec2 a, Vec2 b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
