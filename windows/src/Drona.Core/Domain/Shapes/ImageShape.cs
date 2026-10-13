using Drona.Core.Domain.Geometry;

namespace Drona.Core.Domain.Shapes;

public enum ImageKind { Raster, Svg }

// A picture file held in memory (Spec 3.17). Data is the original file; Width and Height are its natural size
// (pixels for a raster, the drawing's size in DIP for an SVG).
public sealed record ImageAsset(Guid Id, string FileName, ImageKind Kind, byte[] Data, int Width, int Height);

// A picture on a whiteboard: a board object with the board's history and z-order, never part of the screen layer.
public sealed record ImageShape : Shape
{
    public required ImageAsset Asset { get; init; }
    public required Rect2 Bounds { get; init; }
}
