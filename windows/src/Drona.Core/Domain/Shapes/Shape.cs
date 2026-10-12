namespace Drona.Core.Domain.Shapes;

public sealed record ErasedSegment(Drona.Core.Domain.Geometry.Vec2 Start, Drona.Core.Domain.Geometry.Vec2 End, double Radius);

public abstract record Shape
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public IReadOnlyList<ErasedSegment> ErasedSegments { get; init; } = [];

    // Fully qualified: "Style" as a simple name resolves to the sibling Domain.Style NAMESPACE here
    // (enclosing-namespace lookup wins over the using-imported type with the same simple name).
    public required Drona.Core.Domain.Style.Style Style { get; init; }
}
