namespace Drona.Core.Domain.Style;

public static class Swatches
{
    public static IReadOnlyList<SwatchColor> All { get; } =
    [
        new SwatchColor("Red", "#D40007", "#FFFFFF", "1"),
        new SwatchColor("Orange", "#C54B00", "#FFFFFF", "2"),
        new SwatchColor("Yellow", "#FEE000", "#1A1300", "3"),
        new SwatchColor("Green", "#2A7350", "#FFFFFF", "4"),
        new SwatchColor("Cyan", "#006880", "#FFFFFF", "5"),
        new SwatchColor("Blue", "#103AC4", "#FFFFFF", "6"),
        new SwatchColor("Purple", "#6B22AA", "#FFFFFF", "7"),
        new SwatchColor("White", "#FFFFFF", "#1A1300", "8"),
    ];
}
