using Drona.Core.Domain.Geometry;

namespace Drona.Core.Domain.Shapes;

public sealed record TextShape : Shape
{
    public required Vec2 Position { get; init; }

    public required string Text { get; init; }
}
