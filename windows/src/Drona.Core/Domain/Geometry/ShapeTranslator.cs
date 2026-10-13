using Drona.Core.Domain.Shapes;

namespace Drona.Core.Domain.Geometry;

public static class ShapeTranslator
{
    public static Shape Translate(Shape shape, Vec2 delta) => shape switch
    {
        ArrowShape arrow => arrow with
        {
            Start = arrow.Start + delta,
            End = arrow.End + delta,
        },
        RectShape rect => rect with
        {
            Bounds = new Rect2(rect.Bounds.X + delta.X, rect.Bounds.Y + delta.Y, rect.Bounds.Width, rect.Bounds.Height),
        },
        EllipseShape ellipse => ellipse with
        {
            Bounds = new Rect2(ellipse.Bounds.X + delta.X, ellipse.Bounds.Y + delta.Y, ellipse.Bounds.Width, ellipse.Bounds.Height),
        },
        PenShape pen => pen with
        {
            Points = pen.Points.Select(point => point + delta).ToArray(),
        },
        TextShape text => text with
        {
            Position = text.Position + delta,
        },
        ImageShape image => image with
        {
            Bounds = new Rect2(image.Bounds.X + delta.X, image.Bounds.Y + delta.Y, image.Bounds.Width, image.Bounds.Height),
        },
        _ => shape,
    };
}
