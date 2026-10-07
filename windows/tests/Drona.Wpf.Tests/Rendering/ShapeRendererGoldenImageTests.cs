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

    private static string GoldenImagePath(string name) => Path.Combine(AppContext.BaseDirectory, "Rendering", "GoldenImages", name);

    private static ArrowShape MakeArrow() => new()
    {
        Style = CoreStyle.Create(Swatches.All[0], 1.0, 4, 24),
        Start = new Vec2(20, 20),
        End = new Vec2(100, 70),
    };

    private static RectShape MakeRect() => new()
    {
        Style = CoreStyle.Create(Swatches.All[1], 1.0, 4, 24),
        Bounds = new Rect2(20, 20, 70, 50),
    };

    private static EllipseShape MakeEllipse() => new()
    {
        Style = CoreStyle.Create(Swatches.All[2], 1.0, 4, 24),
        Bounds = new Rect2(20, 20, 70, 50),
    };

    private static PenShape MakePen() => new()
    {
        Style = CoreStyle.Create(Swatches.All[3], 1.0, 6, 24),
        Points = [new Vec2(20, 90), new Vec2(50, 20), new Vec2(80, 60), new Vec2(100, 30)],
    };

    private static TextShape MakeText() => new()
    {
        Style = CoreStyle.Create(Swatches.All[4], 1.0, 4, 24),
        Position = new Vec2(10, 40),
        Text = "Hi",
    };

    // Roadmap Scenario 5/6 acceptance: "Given a known [shape], then its render matches the app's
    // own golden image within tolerance."
    [WpfFact]
    public void Arrow_render_matches_the_stored_golden_image() => AssertMatchesGolden(MakeArrow(), "arrow.png");

    [WpfFact]
    public void Rectangle_render_matches_the_stored_golden_image() => AssertMatchesGolden(MakeRect(), "rect.png");

    [WpfFact]
    public void Ellipse_render_matches_the_stored_golden_image() => AssertMatchesGolden(MakeEllipse(), "ellipse.png");

    [WpfFact]
    public void Pen_render_matches_the_stored_golden_image() => AssertMatchesGolden(MakePen(), "pen.png");

    [WpfFact]
    public void Text_render_matches_the_stored_golden_image() => AssertMatchesGolden(MakeText(), "text.png");

    private static void AssertMatchesGolden(Shape shape, string goldenFileName)
    {
        var rendered = Render(shape);
        var golden = new BitmapImage(new Uri(GoldenImagePath(goldenFileName)));

        AssertImagesMatch(golden, rendered);
    }

    private static RenderTargetBitmap Render(Shape shape)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            ShapeRenderer.Draw(context, shape, pixelsPerDip: 1.0);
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
