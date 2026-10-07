using Drona.Core.Domain.Geometry;

namespace Drona.Core.Domain.Shapes;

public sealed record PenShape : Shape
{
    public required IReadOnlyList<Vec2> Points { get; init; }
}
