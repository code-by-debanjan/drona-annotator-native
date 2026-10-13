using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using CoreStyle = Drona.Core.Domain.Style.Style;

namespace Drona.Wpf.Rendering;

// Spec 3.2/5.4: one DrawingContext draw call per shape kind, with a fully opaque brush/pen - group
// opacity (no double-darkening on self-overlap) comes from the host Visual's Opacity, not from here.
public static class ShapeRenderer
{
    public static void Draw(DrawingContext context, Shape shape, double pixelsPerDip = 1.0)
    {
        if (shape.ErasedSegments.Count == 0)
        {
            DrawCore(context, shape, pixelsPerDip);
            return;
        }

        var drawing = new DrawingGroup();
        using (var originalContext = drawing.Open()) { DrawCore(originalContext, shape, pixelsPerDip); }
        if (drawing.Bounds.IsEmpty) { return; }
        var erased = new GeometryGroup { FillRule = FillRule.Nonzero };
        foreach (var segment in shape.ErasedSegments) { erased.Children.Add(EraseGeometry(segment)); }
        var remaining = Geometry.Combine(new RectangleGeometry(drawing.Bounds), erased, GeometryCombineMode.Exclude, null);
        context.PushClip(remaining);
        context.DrawDrawing(drawing);
        context.Pop();
    }

    internal static Geometry EraseGeometry(ErasedSegment segment)
    {
        if (segment.Start == segment.End)
        {
            return new EllipseGeometry(ToPoint(segment.Start), segment.Radius, segment.Radius);
        }
        var line = new LineGeometry(ToPoint(segment.Start), ToPoint(segment.End));
        return line.GetWidenedPathGeometry(new Pen(Brushes.Black, segment.Radius * 2)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        });
    }

    internal static Geometry RemainingInk(Shape shape, double pixelsPerDip)
    {
        var drawing = new DrawingGroup();
        using (var context = drawing.Open()) { DrawCore(context, shape, pixelsPerDip); }
        var ink = InkGeometry(drawing);
        if (shape.ErasedSegments.Count == 0) { return ink; }
        var erased = new GeometryGroup { FillRule = FillRule.Nonzero };
        foreach (var segment in shape.ErasedSegments) { erased.Children.Add(EraseGeometry(segment)); }
        return Geometry.Combine(ink, erased, GeometryCombineMode.Exclude, null);
    }

    private static Geometry InkGeometry(Drawing drawing)
    {
        if (drawing is GeometryDrawing geometryDrawing)
        {
            var fill = geometryDrawing.Brush is null ? Geometry.Empty : geometryDrawing.Geometry;
            var stroke = geometryDrawing.Pen is null ? Geometry.Empty : geometryDrawing.Geometry.GetWidenedPathGeometry(geometryDrawing.Pen);
            return Geometry.Combine(fill, stroke, GeometryCombineMode.Union, null);
        }
        if (drawing is GlyphRunDrawing glyphs) { return glyphs.GlyphRun.BuildGeometry(); }
        if (drawing is DrawingGroup group)
        {
            var geometry = new GeometryGroup { FillRule = FillRule.Nonzero };
            foreach (var child in group.Children) { geometry.Children.Add(InkGeometry(child)); }
            geometry.Transform = group.Transform;
            return geometry;
        }
        return Geometry.Empty;
    }

    private static void DrawCore(DrawingContext context, Shape shape, double pixelsPerDip)
    {
        switch (shape)
        {
            case ArrowShape arrow:
                DrawArrow(context, arrow);
                break;
            case RectShape rect:
                DrawRect(context, rect);
                break;
            case EllipseShape ellipse:
                DrawEllipse(context, ellipse);
                break;
            case PenShape pen:
                DrawPen(context, pen);
                break;
            case TextShape text:
                DrawText(context, text, pixelsPerDip);
                break;
            case ImageShape image:
                DrawImageShape(context, image);
                break;
        }
    }

    // Spec 3.17: a picture fills its bounds; an SVG is drawn as vectors, so it stays sharp at any size and export scale.
    private static void DrawImageShape(DrawingContext context, ImageShape image)
    {
        var bounds = new Rect(image.Bounds.X, image.Bounds.Y, image.Bounds.Width, image.Bounds.Height);
        if (bounds.Width <= 0 || bounds.Height <= 0) { return; }
        Freezable item;
        try { item = ImageAssetCache.Get(image.Asset); }
        catch (Exception exception) when (exception is not OutOfMemoryException) { return; }

        switch (item)
        {
            case BitmapSource bitmap:
                context.DrawImage(bitmap, bounds);
                break;
            case DrawingGroup drawing when !drawing.Bounds.IsEmpty && drawing.Bounds.Width > 0 && drawing.Bounds.Height > 0:
                var natural = drawing.Bounds;
                var scaleX = bounds.Width / natural.Width;
                var scaleY = bounds.Height / natural.Height;
                context.PushClip(new RectangleGeometry(bounds));
                context.PushTransform(new MatrixTransform(scaleX, 0, 0, scaleY, bounds.X - (natural.X * scaleX), bounds.Y - (natural.Y * scaleY)));
                context.DrawDrawing(drawing);
                context.Pop();
                context.Pop();
                break;
        }
    }

    private static void DrawArrow(DrawingContext context, ArrowShape arrow)
    {
        var brush = MakeBrush(arrow.Style);
        var pen = MakePen(arrow.Style, brush);
        var head = ArrowGeometry.Compute(arrow.Start, arrow.End, arrow.Style.Weight);

        context.DrawLine(pen, ToPoint(arrow.Start), ToPoint(head.ShaftEnd));

        var headGeometry = new StreamGeometry();
        using (var figureContext = headGeometry.Open())
        {
            figureContext.BeginFigure(ToPoint(arrow.End), isFilled: true, isClosed: true);
            figureContext.LineTo(ToPoint(head.PointA), isStroked: false, isSmoothJoin: false);
            figureContext.LineTo(ToPoint(head.PointB), isStroked: false, isSmoothJoin: false);
        }

        headGeometry.Freeze();
        context.DrawGeometry(brush, null, headGeometry);
    }

    // Spec 3.2: rectangles and ellipses are stroked only, never filled.
    private static void DrawRect(DrawingContext context, RectShape rect)
    {
        var pen = MakePen(rect.Style, MakeBrush(rect.Style));
        context.DrawRectangle(null, pen, new Rect(rect.Bounds.X, rect.Bounds.Y, rect.Bounds.Width, rect.Bounds.Height));
    }

    private static void DrawEllipse(DrawingContext context, EllipseShape ellipse)
    {
        var pen = MakePen(ellipse.Style, MakeBrush(ellipse.Style));
        var bounds = ellipse.Bounds;
        var center = new Point(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2));
        context.DrawEllipse(null, pen, center, bounds.Width / 2, bounds.Height / 2);
    }

    private static void DrawPen(DrawingContext context, PenShape penShape)
    {
        var smoothed = PenSmoothing.Smooth(penShape.Points);
        if (smoothed.Start is not { } start)
        {
            return;
        }

        var brush = MakeBrush(penShape.Style);

        if (smoothed.Segments.Count == 0 && smoothed.LineTo is null)
        {
            // A single-point stroke (a tap) still leaves a mark, sized by the pen weight.
            context.DrawEllipse(brush, null, ToPoint(start), penShape.Style.Weight / 2, penShape.Style.Weight / 2);
            return;
        }

        var geometry = new StreamGeometry();
        using (var figureContext = geometry.Open())
        {
            figureContext.BeginFigure(ToPoint(start), isFilled: false, isClosed: false);
            foreach (var segment in smoothed.Segments)
            {
                figureContext.QuadraticBezierTo(ToPoint(segment.Control), ToPoint(segment.End), isStroked: true, isSmoothJoin: true);
            }

            if (smoothed.LineTo is { } lineTo)
            {
                figureContext.LineTo(ToPoint(lineTo), isStroked: true, isSmoothJoin: true);
            }
        }

        geometry.Freeze();

        var pen = new Pen(brush, penShape.Style.Weight)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();

        context.DrawGeometry(null, pen, geometry);
    }

    // The "bundled typeface" is deferred until actual font assets are added to Drona.Wpf/Assets;
    // Segoe UI (Spec's own documented Windows fallback) is used until then.
    private static void DrawText(DrawingContext context, TextShape shape, double pixelsPerDip)
    {
        var brush = MakeBrush(shape.Style);
        var formatted = new FormattedText(
            shape.Text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI"),
            shape.Style.FontSize,
            brush,
            pixelsPerDip);

        context.DrawText(formatted, ToPoint(shape.Position));
    }

    private static SolidColorBrush MakeBrush(CoreStyle style)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(style.Color.Hex));
        brush.Freeze();
        return brush;
    }

    private static Pen MakePen(CoreStyle style, Brush brush)
    {
        var pen = new Pen(brush, style.Weight)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        pen.Freeze();
        return pen;
    }

    private static Point ToPoint(Vec2 vector) => new(vector.X, vector.Y);
}
