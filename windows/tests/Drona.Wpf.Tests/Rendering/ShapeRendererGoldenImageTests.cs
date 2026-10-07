using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Rendering;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Rendering;

public class ShapeRendererGoldenImageTests
{
    private const int Size = 120;

    private static string GoldenImagePath => Path.Combine(AppContext.BaseDirectory, "Rendering", "GoldenImages", "arrow.png");

    private static ArrowShape MakeArrow() => new()
    {
        Style = CoreStyle.Create(Swatches.All[0], 1.0, 4, 24),
        Start = new Vec2(20, 20),
        End = new Vec2(100, 70),
    };

    // Roadmap Scenario 5 acceptance: "Given a known arrow, then its render matches the app's own
    // golden image within tolerance."
    [WpfFact]
    public void Arrow_render_matches_the_stored_golden_image()
    {
        var rendered = Render(MakeArrow());
        var golden = new BitmapImage(new Uri(GoldenImagePath));

        AssertImagesMatch(golden, rendered);
    }

    private static RenderTargetBitmap Render(Shape shape)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            ShapeRenderer.Draw(context, shape);
        }

        var bitmap = new RenderTargetBitmap(Size, Size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }

    private static void AssertImagesMatch(BitmapSource expected, BitmapSource actual)
    {
        Assert.Equal(expected.PixelWidth, actual.PixelWidth);
        Assert.Equal(expected.PixelHeight, actual.PixelHeight);

        var expectedPixels = ReadPixels(expected);
        var actualPixels = ReadPixels(actual);

        long totalDifference = 0;
        for (var i = 0; i < expectedPixels.Length; i++)
        {
            totalDifference += Math.Abs(expectedPixels[i] - actualPixels[i]);
        }

        // Tolerance for anti-aliasing differences, not an exact pixel match (Roadmap Scenario 5).
        var averageDifference = (double)totalDifference / expectedPixels.Length;
        Assert.True(averageDifference < 2.0, $"Average per-channel difference {averageDifference} exceeds tolerance.");
    }

    private static byte[] ReadPixels(BitmapSource source)
    {
        var converted = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        return pixels;
    }
}
