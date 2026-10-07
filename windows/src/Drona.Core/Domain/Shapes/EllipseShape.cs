using Drona.Core.Domain.Geometry;

namespace Drona.Core.Domain.Shapes;

public sealed record EllipseShape : Shape
{
    public required Rect2 Bounds { get; init; }
}
