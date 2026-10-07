using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Drona.Wpf.Rendering;
using Xunit;

namespace Drona.Wpf.Tests.Rendering;

public class PenGroupOpacityTests
{
    // Roadmap Scenario 6 acceptance: "Given a semi-transparent pen stroke that crosses itself, then
    // the crossing is not darker than the rest of the stroke." Compares the self-crossing stroke's
    // peak pixel alpha against a single, non-overlapping leg of the same stroke at the same style -
    // if the crossing double-blended, its alpha would exceed the single-pass reference.
    [WpfFact]
    public void Self_crossing_stroke_is_no_more_opaque_than_a_single_pass()
    {
        var style = new SwatchColor("Test", "#FF0000", "#000000", null);
        var halfOpaque = Style.Create(style, 0.5, 10, 24);

        var crossingPoints = new List<Vec2> { new(10, 10), new(90, 90), new(90, 10), new(10, 90) };
        var singleLegPoints = new List<Vec2> { new(10, 10), new(90, 90) };

        var crossingMaxAlpha = MaxAlpha(RenderPen(crossingPoints, halfOpaque));
        var singleLegMaxAlpha = MaxAlpha(RenderPen(singleLegPoints, halfOpaque));

        Assert.True(
            crossingMaxAlpha <= singleLegMaxAlpha + 2,
            $"Self-crossing max alpha {crossingMaxAlpha} exceeds the single-pass max alpha {singleLegMaxAlpha}, " +
            "indicating double-darkening at the crossing.");
    }

    private static RenderTargetBitmap RenderPen(IReadOnlyList<Vec2> points, Style style)
    {
        var shape = new PenShape { Style = style, Points = points };
        var visual = new DrawingVisual { Opacity = style.Opacity };
        using (var context = visual.RenderOpen())
        {
            ShapeRenderer.Draw(context, shape, pixelsPerDip: 1.0);
        }

        var bitmap = new RenderTargetBitmap(100, 100, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }

    private static byte MaxAlpha(BitmapSource bitmap)
    {
        var stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);

        byte max = 0;
        for (var i = 3; i < pixels.Length; i += 4)
        {
            max = Math.Max(max, pixels[i]);
        }

        return max;
    }
}
