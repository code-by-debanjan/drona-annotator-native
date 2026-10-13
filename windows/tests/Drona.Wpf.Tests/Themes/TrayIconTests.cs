using Drona.Wpf.Tray;
using Xunit;

namespace Drona.Wpf.Tests.Themes;

public class TrayIconTests
{
    [WpfFact]
    public void The_tray_icon_is_the_logo_in_light_and_dark_with_a_transparent_background()
    {
        using var light = TrayIconRenderer.Render(true, false, false);
        using var dark = TrayIconRenderer.Render(false, false, false);
        Assert.Equal(0, light.GetPixel(0, 0).A);
        Assert.Equal(0, dark.GetPixel(0, 0).A);
        Assert.True(light.GetPixel(16, 16).A > 200);
        Assert.Equal(light.GetPixel(16, 16), dark.GetPixel(16, 16));
    }

    [WpfFact]
    public void High_contrast_uses_the_monochrome_glyph_and_the_active_state_adds_a_dot()
    {
        using var glyph = TrayIconRenderer.Render(true, true, false);
        Assert.Equal(0, glyph.GetPixel(0, 0).A);
        Assert.True(glyph.GetPixel(16, 16).A > 200);
        using var active = TrayIconRenderer.Render(true, false, true);
        Assert.True(active.GetPixel(26, 27).A > 200);
        using var icon = TrayIconRenderer.Create(true, false, true);
        Assert.Equal(32, icon.Width);
    }
}