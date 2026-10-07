namespace Drona.Core.Domain.Style;

// Spec 3.2: style is fixed on a shape at creation; a later slider change never touches existing shapes.
public sealed record Style(SwatchColor Color, double Opacity, double Weight, double FontSize)
{
    public static Style Create(SwatchColor color, double opacity, double weight, double fontSize) =>
        new(color,
            Math.Clamp(opacity, 0.10, 1.0),
            Math.Clamp(Math.Round(weight), 1, 20),
            Math.Clamp(Math.Round(fontSize), 14, 72));
}
