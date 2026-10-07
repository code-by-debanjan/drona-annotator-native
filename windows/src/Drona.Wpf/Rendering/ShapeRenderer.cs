using System.Globalization;
using System.Windows;
using System.Windows.Media;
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
