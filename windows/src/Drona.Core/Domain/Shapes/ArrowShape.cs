using Drona.Core.Domain.Geometry;

namespace Drona.Core.Domain.Shapes;

public sealed record ArrowShape : Shape
{
    public required Vec2 Start { get; init; }

    public required Vec2 End { get; init; }
}
