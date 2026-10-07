namespace Drona.Core.Domain.Style;

public static class Swatches
{
    public static IReadOnlyList<SwatchColor> All { get; } =
    [
        new SwatchColor("Red", "#E5484D", "#1A1300", "1"),
        new SwatchColor("Orange", "#F76B15", "#1A1300", "2"),
        new SwatchColor("Yellow", "#F5D90A", "#1A1300", "3"),
        new SwatchColor("Green", "#30A46C", "#1A1300", "4"),
        new SwatchColor("Cyan", "#00A2C7", "#1A1300", null),
        new SwatchColor("Blue", "#3E63DD", "#FFFFFF", null),
        new SwatchColor("Purple", "#8E4EC6", "#FFFFFF", null),
        new SwatchColor("White", "#FFFFFF", "#1A1300", null),
    ];
}
