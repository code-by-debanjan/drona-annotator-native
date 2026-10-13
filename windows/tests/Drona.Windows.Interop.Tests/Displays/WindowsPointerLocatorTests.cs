using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using Drona.Windows.Interop.Displays;
using Xunit;

namespace Drona.Windows.Interop.Tests.Displays;

// Roadmap Scenario 32: pointer position -> stable display id.
public class WindowsPointerLocatorTests
{
    private sealed class FakeDisplays(params DisplayInfo[] displays) : IDisplayService
    {
        public event EventHandler? DisplaysChanged { add { } remove { } }

        public IReadOnlyList<DisplayInfo> GetDisplays() => displays;
    }

    // Primary 1920x1080 at the origin, a second display to its right and a third above-left (negative coordinates).
    private static readonly FakeDisplays Layout = new(
        new DisplayInfo("primary", "Display 1", new PixelRect(0, 0, 1920, 1080), 1.5, true),
        new DisplayInfo("right", "Display 2", new PixelRect(1920, 0, 2560, 864), 1.25, false),
        new DisplayInfo("above-left", "Display 3", new PixelRect(-938, -1080, 1920, 1080), 1.0, false));

    [Theory]
    [InlineData(10, 10, "primary")]
    [InlineData(1919, 1079, "primary")]
    [InlineData(1920, 0, "right")]
    [InlineData(4479, 863, "right")]
    [InlineData(-938, -1080, "above-left")]
    [InlineData(-1, -1, "above-left")]
    public void Returns_the_id_of_the_display_containing_the_pointer(int x, int y, string expected)
    {
        var locator = new WindowsPointerLocator(Layout, () => (x, y));

        Assert.Equal(expected, locator.GetDisplayIdUnderPointer());
    }

    [Fact]
    public void Returns_null_when_the_pointer_is_outside_every_display()
    {
        var locator = new WindowsPointerLocator(Layout, () => (5000, 5000));

        Assert.Null(locator.GetDisplayIdUnderPointer());
    }

    [Fact]
    public void Returns_null_when_the_pointer_position_is_unknown()
    {
        var locator = new WindowsPointerLocator(Layout, () => null);

        Assert.Null(locator.GetDisplayIdUnderPointer());
    }

    [Fact]
    public void The_real_cursor_query_returns_a_known_display_id_or_null_without_throwing()
    {
        var locator = new WindowsPointerLocator(Layout);

        var id = locator.GetDisplayIdUnderPointer();

        Assert.True(id is null || Layout.GetDisplays().Any(display => display.Id == id));
    }
}
