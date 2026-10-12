using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Shapes;
using Drona.Core.Domain.Style;
using Drona.Wpf.Overlay;
using Xunit;

namespace Drona.Wpf.Tests.Rendering;

public class WpfExportCompositorTests
{
    [WpfTheory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public async Task Pixel_erasure_reveals_original_background_in_export_at_each_scale(double scale)
    {
        var pen = new PenShape
        {
            Style = Style.Create(Swatches.All[0], 1, 6, 24),
            Points = [new(20, 50), new(140, 50)],
            ErasedSegments = [new(new(80, 50), new(100, 50), 10)],
        };
        var png = await new WpfExportCompositor().ComposeAsync(Capture(scale), [pen]);
        using var stream = new MemoryStream(png);
        var bitmap = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var pixels = Pixels(bitmap);
        var row = (int)(50 * scale);
        var column = (int)(90 * scale);
        var offset = (row * bitmap.PixelWidth + column) * 4;
        var shade = (byte)(((row / 16 + column / 16) % 2 == 0) ? 230 : 250);
        Assert.Equal(shade, pixels[offset]);
        Assert.Equal(shade, pixels[offset + 1]);
        Assert.Equal(shade, pixels[offset + 2]);
        Assert.Equal(255, pixels[offset + 3]);
        var intact = (row * bitmap.PixelWidth + (int)(30 * scale)) * 4;
        Assert.Equal(212, pixels[intact + 2]);
    }

    [WpfFact]
    public async Task Compositor_applies_opacity_once_even_for_a_self_crossing_pen()
    {
        var capture = new CapturedImage(new byte[64 * 64 * 4], 64, 64, 64 * 4, 1);
        var pen = new PenShape
        {
            Style = Style.Create(Swatches.All[0], 0.5, 6, 24),
            Points = [new(8, 8), new(56, 56), new(8, 56), new(56, 8)],
        };
        var png = await new WpfExportCompositor().ComposeAsync(capture, [pen]);
        using var stream = new MemoryStream(png);
        var bitmap = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var pixels = Pixels(bitmap);
        var alpha = Enumerable.Range(0, 64 * 64).Max(index => pixels[index * 4 + 3]);
        Assert.InRange(alpha, 127, 128);
    }

    private static CapturedImage Capture(double scale)
    {
        var size = (int)(160 * scale);
        var stride = size * 4 + 8;
        var pixels = new byte[stride * size];
        for (var row = 0; row < size; row++)
        {
            for (var column = 0; column < size; column++)
            {
                var offset = row * stride + column * 4;
                var shade = (byte)(((row / 16 + column / 16) % 2 == 0) ? 230 : 250);
                pixels[offset] = pixels[offset + 1] = pixels[offset + 2] = shade;
                pixels[offset + 3] = 255;
            }
        }
        return new CapturedImage(pixels, size, size, stride, scale);
    }

    private static Shape[] Shapes() => [
        new ArrowShape { Style = Style.Create(Swatches.All[0], 0.6, 4, 24), Start = new(15, 20), End = new(120, 35) },
        new RectShape { Style = Style.Create(Swatches.All[1], 0.7, 3, 24), Bounds = new Rect2(15, 50, 55, 35) },
        new EllipseShape { Style = Style.Create(Swatches.All[2], 1, 4, 24), Bounds = new Rect2(85, 50, 50, 35) },
        new PenShape { Style = Style.Create(Swatches.All[3], 0.5, 5, 24), Points = [new(15, 105), new(50, 90), new(80, 115), new(120, 95)] },
        new TextShape { Style = Style.Create(Swatches.All[4], 0.8, 4, 20), Position = new(20, 125), Text = "Drona" },
    ];

    // contract: C-EXP-2
    [WpfTheory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public async Task Composite_matches_golden_image_at_physical_resolution(double scale)
    {
        var png = await new WpfExportCompositor().ComposeAsync(Capture(scale), Shapes());
        using var stream = new MemoryStream(png);
        var actual = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var expected = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Rendering", "GoldenImages", $"export-{(int)(scale * 100)}.png")));
        Assert.Equal((int)(160 * scale), actual.PixelWidth);
        Assert.Equal(expected.PixelWidth, actual.PixelWidth);
        Assert.Equal(expected.PixelHeight, actual.PixelHeight);
        var actualPixels = Pixels(actual);
        var expectedPixels = Pixels(expected);
        var difference = actualPixels.Zip(expectedPixels, (first, second) => Math.Abs(first - second)).Average();
        Assert.True(difference < 2, $"Average difference: {difference}");
        Assert.Equal(230, actualPixels[0]);
        Assert.Equal(255, actualPixels[3]);
    }

    [WpfFact]
    public async Task Cancelled_composition_does_not_encode_an_image()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new WpfExportCompositor().ComposeAsync(Capture(1), Shapes(), cancellation.Token));
    }

    private static byte[] Pixels(BitmapSource bitmap)
    {
        var converted = new FormatConvertedBitmap(bitmap, PixelFormats.Pbgra32, null, 0);
        var pixels = new byte[converted.PixelWidth * converted.PixelHeight * 4];
        converted.CopyPixels(pixels, converted.PixelWidth * 4, 0);
        return pixels;
    }
}