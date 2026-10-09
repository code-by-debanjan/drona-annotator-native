using Drona.Core.Domain.Displays;
using Drona.Core.Domain.Geometry;

namespace Drona.Core.Application.Settings;

public static class ToolbarPlacement
{
    public static DisplayInfo ResolveDisplay(ToolbarSettings settings, IReadOnlyList<DisplayInfo> displays) =>
        displays.FirstOrDefault(display => display.Id == settings.DisplayId)
        ?? displays.FirstOrDefault(display => display.IsPrimary)
        ?? displays.First();

    public static Rect2 Restore(ToolbarSettings settings, DisplayInfo display, double width, double height)
    {
        var displayWidth = display.Bounds.Width / display.Scale;
        var displayHeight = display.Bounds.Height / display.Scale;
        width = Math.Min(width, displayWidth);
        height = Math.Min(height, displayHeight);
        return new Rect2(
            display.Bounds.X / display.Scale + Math.Clamp(settings.X, 0, Math.Max(0, displayWidth - width)),
            display.Bounds.Y / display.Scale + Math.Clamp(settings.Y, 0, Math.Max(0, displayHeight - height)),
            width, height);
    }
}