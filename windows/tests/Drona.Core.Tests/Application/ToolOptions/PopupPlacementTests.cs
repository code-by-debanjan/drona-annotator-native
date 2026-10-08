using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Geometry;
using Xunit;

namespace Drona.Core.Tests.Application.ToolOptions;

// Tool options popup spec §7.2. All rects are in device pixels; a single 1920x1080 monitor at
// (0,0) is used as the clamp region unless a test specifically needs edge-clamping/flipping.
public class PopupPlacementTests
{
    private static readonly Rect2 Monitor = new(0, 0, 1920, 1080);

    [Fact]
    public void Horizontal_bar_centers_the_popup_under_the_anchor_and_below_the_bar()
    {
        var bar = new Rect2(100, 100, 400, 50);
        var anchor = new Rect2(140, 100, 28, 28); // inside the bar

        var placed = PopupPlacement.ForHorizontalBar(anchor, bar, Monitor, popupWidth: 272, popupHeight: 140);

        Assert.Equal(anchor.X + (anchor.Width / 2) - (272 / 2), placed.X);
        Assert.Equal(bar.Y + bar.Height + 8, placed.Y); // 8px gap below the bar
    }

    [Fact]
    public void Horizontal_bar_flips_above_when_there_is_no_room_below()
    {
        var bar = new Rect2(100, 1000, 400, 50); // near the bottom of a 1080-tall monitor
        var anchor = new Rect2(140, 1000, 28, 28);

        var placed = PopupPlacement.ForHorizontalBar(anchor, bar, Monitor, popupWidth: 272, popupHeight: 140);

        Assert.Equal(bar.Y - 8 - 140, placed.Y);
    }

    [Fact]
    public void Horizontal_bar_clamps_so_the_popup_never_leaves_the_monitor_on_the_left()
    {
        var bar = new Rect2(0, 100, 400, 50);
        var anchor = new Rect2(0, 100, 28, 28); // first tool, hard against the left edge

        var placed = PopupPlacement.ForHorizontalBar(anchor, bar, Monitor, popupWidth: 272, popupHeight: 140);

        Assert.True(placed.X >= Monitor.X + 8);
    }

    [Fact]
    public void Horizontal_bar_clamps_so_the_popup_never_leaves_the_monitor_on_the_right()
    {
        var bar = new Rect2(1600, 100, 300, 50);
        var anchor = new Rect2(1870, 100, 28, 28); // last tool, hard against the right edge

        var placed = PopupPlacement.ForHorizontalBar(anchor, bar, Monitor, popupWidth: 272, popupHeight: 140);

        Assert.True(placed.X + 272 <= Monitor.X + Monitor.Width - 8);
    }

    [Fact]
    public void Vertical_bar_docked_left_opens_to_the_right_of_the_bar()
    {
        var bar = new Rect2(24, 100, 50, 300);
        var anchor = new Rect2(24, 140, 28, 28);

        var placed = PopupPlacement.ForVerticalBar(anchor, bar, Monitor, popupWidth: 272, popupHeight: 140, PopupDockSide.Left);

        Assert.Equal(bar.X + bar.Width + 8, placed.X);
        Assert.Equal(anchor.Y + (anchor.Height / 2) - (140 / 2), placed.Y);
    }

    [Fact]
    public void Vertical_bar_docked_right_opens_to_the_left_of_the_bar()
    {
        var bar = new Rect2(1850, 100, 50, 300);
        var anchor = new Rect2(1850, 140, 28, 28);

        var placed = PopupPlacement.ForVerticalBar(anchor, bar, Monitor, popupWidth: 272, popupHeight: 140, PopupDockSide.Right);

        Assert.Equal(bar.X - 8 - 272, placed.X);
    }

    [Fact]
    public void Vertical_bar_flips_sides_when_the_preferred_side_does_not_fit()
    {
        // Docked "left" but hard against the monitor's right edge - the right side has no room.
        var bar = new Rect2(1900, 100, 50, 300);
        var anchor = new Rect2(1900, 140, 28, 28);

        var placed = PopupPlacement.ForVerticalBar(anchor, bar, Monitor, popupWidth: 272, popupHeight: 140, PopupDockSide.Left);

        Assert.Equal(bar.X - 8 - 272, placed.X); // flipped to the left of the bar instead
    }

    [Fact]
    public void Vertical_bar_clamps_so_the_popup_never_leaves_the_monitor_vertically()
    {
        var bar = new Rect2(24, 1000, 50, 80);
        var anchor = new Rect2(24, 1000, 28, 28); // near the bottom

        var placed = PopupPlacement.ForVerticalBar(anchor, bar, Monitor, popupWidth: 272, popupHeight: 400, PopupDockSide.Left);

        Assert.True(placed.Y + 400 <= Monitor.Y + Monitor.Height - 8);
    }
}
