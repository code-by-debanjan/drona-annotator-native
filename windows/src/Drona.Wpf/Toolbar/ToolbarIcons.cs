using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Drona.Wpf.Toolbar;

// Toolbar UI spec 3.4: one outline icon family, 1.5px stroke, 17px glyph. Hand-drawn vector paths
// instead of an icon font, so rendering never depends on a specific font being installed, and every
// icon's Stroke binds to the host Control's Foreground so hover/selected color changes are free via
// ControlTemplate triggers (no per-icon code-behind needed).
public static class ToolbarIcons
{
    private const double Size = 17;
    private const double StrokeThickness = 1.5;

    public static FrameworkElement Grip()
    {
        var grid = new Grid();
        for (var row = 0; row < 3; row++)
        {
            for (var col = 0; col < 2; col++)
            {
                var dot = new System.Windows.Shapes.Ellipse { Width = 2.5, Height = 2.5, Margin = new Thickness(col * 6, row * 6, 0, 0) };
                dot.SetBinding(System.Windows.Shapes.Shape.FillProperty, ForegroundBinding());
                grid.Children.Add(dot);
            }
        }

        return Wrap(grid);
    }

    public static FrameworkElement Arrow() => Path("M3,14 L13,4 M7,4 L13,4 L13,10");

    public static FrameworkElement Rectangle()
    {
        var rect = new System.Windows.Shapes.Rectangle { Width = 11, Height = 9, RadiusX = 1.5, RadiusY = 1.5, StrokeThickness = StrokeThickness };
        rect.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, ForegroundBinding());
        return Wrap(rect);
    }

    public static FrameworkElement Ellipse()
    {
        var ellipse = new System.Windows.Shapes.Ellipse { Width = 13, Height = 11, StrokeThickness = StrokeThickness };
        ellipse.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, ForegroundBinding());
        return Wrap(ellipse);
    }

    public static FrameworkElement Pen() => Path("M3,14 L11,6 M9,4 L13,8 M11,6 L13,8");

    public static FrameworkElement Text() => Path("M3,4 L14,4 M8.5,4 L8.5,14");

    public static FrameworkElement Eraser() => Path("M3,10 L10,3 L17,10 L11,16 L9,16 Z M6,7 L14,13 M9,16 L18,16");

    public static FrameworkElement Undo() =>
        Path("M12,7 C9,4 4,5 3,9 C2,13 6,16 10,14 M3,9 L1.5,6.5 M3,9 L6,10.3");

    public static FrameworkElement Redo() =>
        Path("M5,7 C8,4 13,5 14,9 C15,13 11,16 7,14 M14,9 L15.5,6.5 M14,9 L11,10.3");

    public static FrameworkElement Trash() =>
        Path("M3,5 L14,5 M6,5 L6,3 L11,3 L11,5 M5,5 L5.5,15 L12.5,15 L13,5");

    public static FrameworkElement Save() =>
        Path("M3,3 L12,3 L15,6 L15,15 L3,15 Z M6,3 L6,7 L12,7 L12,3 M5,10 L13,10 L13,15 L5,15");

    // Scenario 36: a picture frame with a hill and a sun.
    public static FrameworkElement Image() =>
        Path("M3,3 L15,3 L15,15 L3,15 Z M3,12 L7,8 L10,11 L12,9 L15,12 M11,6 L11.01,6");

    // Scenario 36: four arrows, for "move and resize".
    public static FrameworkElement MoveResize() =>
        Path("M9,2 L9,16 M2,9 L16,9 M9,2 L7,4 M9,2 L11,4 M9,16 L7,14 M9,16 L11,14 M2,9 L4,7 M2,9 L4,11 M16,9 L14,7 M16,9 L14,11");

    // content_copy: two overlapping sheets.
    public static FrameworkElement Copy() =>
        Path("M6,6 L14,6 L14,15 L6,15 Z M4,12 L3,12 L3,3 L10,3 L10,6");

    // Scenario 34: the board color as a filled dot; the caller sets Fill.
    public static System.Windows.Shapes.Ellipse BoardColorSwatch()
    {
        var swatch = new System.Windows.Shapes.Ellipse { Width = 14, Height = 14, StrokeThickness = StrokeThickness };
        swatch.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, ForegroundBinding());
        return swatch;
    }

    public static FrameworkElement Eye(bool crossedOut)
    {
        var grid = new Grid();
        var eye = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M2,9 C5,4 13,4 16,9 C13,14 5,14 2,9 Z"),
            StrokeThickness = StrokeThickness,
            StrokeLineJoin = PenLineJoin.Round,
        };
        eye.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, ForegroundBinding());
        grid.Children.Add(eye);

        var pupil = new System.Windows.Shapes.Ellipse { Width = 3.2, Height = 3.2, StrokeThickness = StrokeThickness };
        pupil.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, ForegroundBinding());
        grid.Children.Add(pupil);

        if (crossedOut)
        {
            grid.Children.Add(Path("M3,3 L15,15"));
        }

        return Wrap(grid);
    }

    public static FrameworkElement Snowflake() =>
        Path(
            "M9,2 L9,16 M3,5 L15,13 M15,5 L3,13 " +
            "M9,2 L7.3,4 M9,2 L10.7,4 M9,16 L7.3,14 M9,16 L10.7,14");

    public static FrameworkElement Settings()
    {
        var grid = new Grid();
        var ring = new System.Windows.Shapes.Ellipse { Width = 9, Height = 9, StrokeThickness = StrokeThickness };
        ring.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, ForegroundBinding());
        grid.Children.Add(ring);
        grid.Children.Add(Path(
            "M9,1.5 L9,3.5 M9,14.5 L9,16.5 M1.5,9 L3.5,9 M14.5,9 L16.5,9 " +
            "M3.7,3.7 L5.1,5.1 M12.9,12.9 L14.3,14.3 M3.7,14.3 L5.1,12.9 M12.9,5.1 L14.3,3.7"));
        return Wrap(grid);
    }

    public static FrameworkElement Minimize() => Path("M4,9 L14,9");

    public static FrameworkElement Close() => Path("M4,4 L14,14 M14,4 L4,14");

    private static FrameworkElement Path(string data)
    {
        var path = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(data),
            StrokeThickness = StrokeThickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
        };
        path.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, ForegroundBinding());
        return Wrap(path);
    }

    private static FrameworkElement Wrap(UIElement content) => new Viewbox
    {
        Width = Size,
        Height = Size,
        Stretch = Stretch.Uniform,
        Child = content,
    };

    private static System.Windows.Data.Binding ForegroundBinding() => new(nameof(Control.Foreground))
    {
        RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Control), 1),
    };
}
