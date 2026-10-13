namespace Drona.Core.Domain.Geometry;

public enum ImageHandle { None, TopLeft, TopRight, BottomLeft, BottomRight }

// Spec 3.17: pure placement, move and corner-resize rules for whiteboard pictures (shared vector board-images.json).
public static class ImageGeometry
{
    public const double FitFraction = 0.6;
    public const double MinSide = 24;
    public const double MaxSide = 8000;
    public const double MinVisible = 24;
    public const double HandleSize = 10;
    public const double HandleHit = 14;
    public const double CascadeOffset = 24;

    // Centered, at the natural size but at most FitFraction of the board in each direction, never enlarged.
    public static Rect2 Place(double naturalWidth, double naturalHeight, double boardWidth, double boardHeight)
    {
        var scale = Math.Min(1, Math.Min(boardWidth * FitFraction / naturalWidth, boardHeight * FitFraction / naturalHeight));
        var width = naturalWidth * scale;
        var height = naturalHeight * scale;
        return new Rect2((boardWidth - width) / 2, (boardHeight - height) / 2, width, height);
    }

    // At least MinVisible of the picture stays on the board in each direction.
    public static Rect2 ClampMove(Rect2 rect, Vec2 delta, double boardWidth, double boardHeight) => rect with
    {
        X = Math.Clamp(rect.X + delta.X, MinVisible - rect.Width, boardWidth - MinVisible),
        Y = Math.Clamp(rect.Y + delta.Y, MinVisible - rect.Height, boardHeight - MinVisible),
    };

    // The opposite corner stays fixed and the aspect ratio is kept; the scale is the larger of the two
    // ratios, so the picture follows the pointer's farther axis. A pointer past the fixed corner gives the smallest size.
    public static Rect2 Resize(Rect2 rect, ImageHandle handle, Vec2 pointer)
    {
        if (handle == ImageHandle.None || rect.Width <= 0 || rect.Height <= 0) { return rect; }
        var right = handle is ImageHandle.TopRight or ImageHandle.BottomRight;
        var bottom = handle is ImageHandle.BottomLeft or ImageHandle.BottomRight;
        var anchorX = right ? rect.X : rect.X + rect.Width;
        var anchorY = bottom ? rect.Y : rect.Y + rect.Height;
        var width = Math.Max(0, (right ? 1 : -1) * (pointer.X - anchorX));
        var height = Math.Max(0, (bottom ? 1 : -1) * (pointer.Y - anchorY));
        var scale = Math.Max(width / rect.Width, height / rect.Height);
        scale = Math.Max(scale, MinSide / Math.Min(rect.Width, rect.Height));
        scale = Math.Min(scale, MaxSide / Math.Max(rect.Width, rect.Height));
        var newWidth = rect.Width * scale;
        var newHeight = rect.Height * scale;
        return new Rect2(right ? anchorX : anchorX - newWidth, bottom ? anchorY : anchorY - newHeight, newWidth, newHeight);
    }

    public static ImageHandle HitHandle(Rect2 rect, Vec2 point)
    {
        var half = HandleHit / 2;
        bool Near(double x, double y) => Math.Abs(point.X - x) <= half && Math.Abs(point.Y - y) <= half;
        if (Near(rect.X, rect.Y)) { return ImageHandle.TopLeft; }
        if (Near(rect.X + rect.Width, rect.Y)) { return ImageHandle.TopRight; }
        if (Near(rect.X, rect.Y + rect.Height)) { return ImageHandle.BottomLeft; }
        if (Near(rect.X + rect.Width, rect.Y + rect.Height)) { return ImageHandle.BottomRight; }
        return ImageHandle.None;
    }

    public static bool Contains(Rect2 rect, Vec2 point) =>
        point.X >= rect.X && point.X <= rect.X + rect.Width && point.Y >= rect.Y && point.Y <= rect.Y + rect.Height;
}
