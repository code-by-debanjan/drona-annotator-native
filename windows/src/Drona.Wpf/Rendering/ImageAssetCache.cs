using System.Collections.Concurrent;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Domain.Images;
using Drona.Core.Domain.Shapes;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

namespace Drona.Wpf.Rendering;

// Spec 3.17: one decoded copy per picture, created on first use and shared by every draw (screen and export). Items are
// frozen so the export compositor's worker thread can draw them too.
public static class ImageAssetCache
{
    private static readonly ConcurrentDictionary<Guid, Freezable> Items = new();

    // A frozen BitmapSource (raster) or DrawingGroup (SVG).
    public static Freezable Get(ImageAsset asset) => Items.GetOrAdd(asset.Id, _ => asset.Kind == ImageKind.Svg ? ParseSvg(asset.Data) : DecodeRaster(asset));

    public static void Store(Guid id, Freezable item) => Items[id] = item;

    // Must run on an STA thread. The caller has already passed SvgSafety.
    public static DrawingGroup ParseSvg(byte[] data)
    {
        var settings = new WpfDrawingSettings { IncludeRuntime = false, TextAsGeometry = true, OptimizePath = true };
        using var reader = new FileSvgReader(settings, false);
        using var stream = new MemoryStream(data);
        var drawing = reader.Read(stream) ?? throw new InvalidOperationException("The SVG could not be read.");
        drawing.Freeze();
        return drawing;
    }

    private static BitmapSource DecodeRaster(ImageAsset asset)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = new MemoryStream(asset.Data);
        if (asset.Width >= asset.Height)
        {
            if (asset.Width > ImageLimits.MaxDecodePixels) { image.DecodePixelWidth = ImageLimits.MaxDecodePixels; }
        }
        else if (asset.Height > ImageLimits.MaxDecodePixels)
        {
            image.DecodePixelHeight = ImageLimits.MaxDecodePixels;
        }

        image.EndInit();
        image.Freeze();
        return image;
    }
}
