using System.Windows;
using System.Windows.Media;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;

namespace Drona.Wpf.Rendering;

// Spec 3.2/5.4: one DrawingContext draw call per shape kind. Arrow only for Scenario 5; Scenario 6
// adds Rectangle, Ellipse, Pen and Text.
public static class ShapeRenderer
{
    public static void Draw(DrawingContext context, Shape shape)
    {
        switch (shape)
        {
            case ArrowShape arrow:
                DrawArrow(context, arrow);
                break;
        }
    }

    private static void DrawArrow(DrawingContext context, ArrowShape arrow)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(arrow.Style.Color.Hex));
        brush.Freeze();

        var pen = new Pen(brush, arrow.Style.Weight)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        pen.Freeze();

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

    private static Point ToPoint(Vec2 vector) => new(vector.X, vector.Y);
}
