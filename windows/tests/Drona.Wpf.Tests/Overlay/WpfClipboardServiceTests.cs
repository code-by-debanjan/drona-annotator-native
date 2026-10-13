using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Application.Export;
using Drona.Wpf.Overlay;
using Xunit;

namespace Drona.Wpf.Tests.Overlay;

// Roadmap Scenario 33 (CAP-4): the Windows clipboard writer.
public class WpfClipboardServiceTests
{
    private static readonly int CantOpen = unchecked((int)0x800401D0);

    private static byte[] Png(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i += 4) { pixels[i] = 10; pixels[i + 1] = 120; pixels[i + 2] = 240; pixels[i + 3] = 255; }
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static CapturedImage Image(int width, int height) => new(new byte[width * height * 4], width, height, width * 4, 1);

    // contract: C-EXP-3
    [WpfFact]
    public void Sets_the_registered_PNG_format_and_an_opaque_Bgr32_bitmap()
    {
        var png = Png(3, 2);
        DataObject? published = null;
        var service = new WpfClipboardService(data => published = data, _ => { });

        service.SetImage(Image(3, 2), png);

        Assert.NotNull(published);
        Assert.True(published!.GetDataPresent("PNG"));
        var stream = Assert.IsType<MemoryStream>(published.GetData("PNG"));
        Assert.Equal(png, stream.ToArray());
        var bitmap = Assert.IsAssignableFrom<BitmapSource>(published.GetImage());
        Assert.Equal(PixelFormats.Bgr32, bitmap.Format);
        Assert.Equal((3, 2), (bitmap.PixelWidth, bitmap.PixelHeight));
        var pixel = new byte[4];
        bitmap.CopyPixels(new Int32Rect(0, 0, 1, 1), pixel, 4, 0);
        Assert.Equal(new byte[] { 10, 120, 240 }, pixel[..3]);
    }

    [WpfFact]
    public void Rejects_a_composed_image_that_does_not_match_the_captured_size()
    {
        var published = false;
        var service = new WpfClipboardService(_ => published = true, _ => { });

        Assert.Throws<InvalidOperationException>(() => service.SetImage(Image(4, 4), Png(3, 2)));
        Assert.False(published);
    }

    // contract: C-EXP-3
    [Fact]
    public void A_locked_clipboard_is_tried_three_times_over_about_300_ms_then_reported()
    {
        var attempts = 0;
        var sleeps = new List<TimeSpan>();

        var failure = Assert.Throws<IOException>(() => WpfClipboardService.Retry(() =>
        {
            attempts++;
            throw new COMException("locked", CantOpen);
        }, sleeps.Add));

        Assert.Equal(3, attempts);
        Assert.Equal([TimeSpan.FromMilliseconds(150), TimeSpan.FromMilliseconds(150)], sleeps);
        Assert.Equal("the clipboard is in use by another app.", failure.Message);
    }

    [Fact]
    public void A_clipboard_that_frees_up_in_time_succeeds_without_an_error()
    {
        var attempts = 0;
        var sleeps = 0;

        WpfClipboardService.Retry(() =>
        {
            if (++attempts < 3) { throw new COMException("locked", CantOpen); }
        }, _ => sleeps++);

        Assert.Equal(3, attempts);
        Assert.Equal(2, sleeps);
    }

    [Fact]
    public void Other_failures_are_not_retried()
    {
        var attempts = 0;

        Assert.Throws<COMException>(() => WpfClipboardService.Retry(() =>
        {
            attempts++;
            throw new COMException("other", unchecked((int)0x80004005));
        }, _ => { }));

        Assert.Equal(1, attempts);
    }

    [WpfFact]
    public void A_persistently_locked_clipboard_surfaces_as_an_error_to_the_caller()
    {
        var attempts = 0;
        var service = new WpfClipboardService(_ =>
        {
            attempts++;
            throw new COMException("locked", CantOpen);
        }, _ => { });

        var failure = Assert.Throws<IOException>(() => service.SetImage(Image(2, 2), Png(2, 2)));

        Assert.Equal(3, attempts);
        Assert.Contains("clipboard is in use", failure.Message);
    }
}
