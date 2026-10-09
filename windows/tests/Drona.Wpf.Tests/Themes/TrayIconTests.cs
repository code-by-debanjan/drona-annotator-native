using Drona.Wpf.Tray;
using Xunit;

namespace Drona.Wpf.Tests.Themes;

public class TrayIconTests
{
    [Fact]
    public void Icons_have_transparent_background_and_legible_opposite_foregrounds()
    {
        using var light = TrayIconRenderer.Render(true, false, false);
        using var dark = TrayIconRenderer.Render(false, false, false);
        Assert.Equal(0, light.GetPixel(0, 0).A);
        Assert.Equal(0, dark.GetPixel(0, 0).A);
        var lightInk = light.GetPixel(16, 16);
        var darkInk = dark.GetPixel(16, 16);
        Assert.True(lightInk.A > 200);
        Assert.True(darkInk.A > 200);
        Assert.True(lightInk.R < 64);
        Assert.True(darkInk.R > 200);
        using var active = TrayIconRenderer.Render(true, false, true);
        Assert.True(active.GetPixel(26, 27).A > 200);
        using var icon = TrayIconRenderer.Create(true, false, true);
        Assert.Equal(32, icon.Width);
    }
}