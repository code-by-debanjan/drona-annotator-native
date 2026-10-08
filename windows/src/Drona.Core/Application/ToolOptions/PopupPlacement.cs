using Drona.Core.Domain.Geometry;

namespace Drona.Core.Application.ToolOptions;

public enum PopupDockSide
{
    Left,
    Right,
}

// Tool options popup spec §7.2: placement is computed once on open (the toolbar cannot move while
// the popup is open) in device pixels on the monitor containing the anchor. The caller supplies
// the anchor (tool button bounds), the toolbar's own bounds, the clamp region (this repo uses the
// monitor's full bounds rather than the precise work-area-minus-taskbar for simplicity), and the
// popup's measured size.
public static class PopupPlacement
{
    private const double Gap = 8;
    private const double Margin = 8;

    public static Rect2 ForHorizontalBar(Rect2 anchor, Rect2 bar, Rect2 clampRegion, double popupWidth, double popupHeight)
    {
        var x = anchor.X + (anchor.Width / 2) - (popupWidth / 2);
        var y = bar.Y + bar.Height + Gap;

        if (y + popupHeight > clampRegion.Y + clampRegion.Height - Margin)
        {
            y = bar.Y - Gap - popupHeight; // flip above when there's no room below
        }

        x = ClampWithin(x, popupWidth, clampRegion.X, clampRegion.Width);
        return new Rect2(x, y, popupWidth, popupHeight);
    }

    public static Rect2 ForVerticalBar(Rect2 anchor, Rect2 bar, Rect2 clampRegion, double popupWidth, double popupHeight, PopupDockSide dockSide)
    {
        var x = dockSide == PopupDockSide.Left ? bar.X + bar.Width + Gap : bar.X - Gap - popupWidth;

        var fitsLeft = bar.X + bar.Width + Gap + popupWidth <= clampRegion.X + clampRegion.Width - Margin;
        var fitsRight = bar.X - Gap - popupWidth >= clampRegion.X + Margin;
        var preferredFits = dockSide == PopupDockSide.Left ? fitsLeft : fitsRight;

        if (!preferredFits)
        {
            x = dockSide == PopupDockSide.Left ? bar.X - Gap - popupWidth : bar.X + bar.Width + Gap;
        }

        var y = anchor.Y + (anchor.Height / 2) - (popupHeight / 2);
        y = ClampWithin(y, popupHeight, clampRegion.Y, clampRegion.Height);
        return new Rect2(x, y, popupWidth, popupHeight);
    }

    private static double ClampWithin(double value, double size, double regionStart, double regionSize)
    {
        var min = regionStart + Margin;
        var max = regionStart + regionSize - Margin - size;
        return max < min ? min : Math.Clamp(value, min, max);
    }
}
