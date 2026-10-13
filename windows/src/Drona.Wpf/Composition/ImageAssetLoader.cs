using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Domain.Images;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Rendering;

namespace Drona.Wpf.Composition;

public sealed class ImageLoadException(string message) : Exception(message);

// Spec 3.17: reads and validates one picture file. Runs off the UI thread; the reason in an ImageLoadException
// reads as the end of "Couldn't add the image: {name}: {reason}."
public static class ImageAssetLoader
{
    public static readonly IReadOnlyList<string> RasterExtensions = [".png", ".jpg", ".jpeg", ".jpe", ".jfif", ".bmp", ".gif", ".tif", ".tiff", ".ico"];

    public static async Task<ImageAsset> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        var info = new FileInfo(path);
        if (!info.Exists) { throw new ImageLoadException("the file doesn't exist"); }
        if (info.Length == 0) { throw new ImageLoadException("the file is empty"); }
        if (info.Length > ImageLimits.MaxFileBytes) { throw new ImageLoadException("the file is larger than 25 MB"); }

        var extension = info.Extension.ToLowerInvariant();
        var isSvg = extension == ".svg";
        if (!isSvg && !RasterExtensions.Contains(extension)) { throw new ImageLoadException("this type of file isn't a supported image"); }

        var data = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        return isSvg
            ? await RunSta(() => LoadSvg(info.Name, data)).ConfigureAwait(false)
            : await Task.Run(() => LoadRaster(info.Name, data), cancellationToken).ConfigureAwait(false);
    }

    private static ImageAsset LoadRaster(string name, byte[] data)
    {
        int width;
        int height;
        try
        {
            using var stream = new MemoryStream(data);
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
            width = frame.PixelWidth;
            height = frame.PixelHeight;
        }
        catch (Exception exception) when (exception is NotSupportedException or FileFormatException or ArgumentException or InvalidOperationException or IOException or InvalidCastException)
        {
            throw new ImageLoadException("the file isn't a valid image");
        }

        if (width <= 0 || height <= 0) { throw new ImageLoadException("the image has no size"); }
        if ((long)width * height > ImageLimits.MaxRasterPixels) { throw new ImageLoadException("the image is too large"); }
        return new ImageAsset(Guid.NewGuid(), name, ImageKind.Raster, data, width, height);
    }

    private static ImageAsset LoadSvg(string name, byte[] data)
    {
        if (SvgSafety.FindProblem(data) is { } problem) { throw new ImageLoadException(problem); }

        DrawingGroup drawing;
        try { drawing = ImageAssetCache.ParseSvg(data); }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new ImageLoadException("the SVG couldn't be read");
        }

        var bounds = drawing.Bounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0) { throw new ImageLoadException("the SVG has no drawable content"); }
        var asset = new ImageAsset(Guid.NewGuid(), name, ImageKind.Svg, data, (int)Math.Max(1, Math.Ceiling(bounds.Width)), (int)Math.Max(1, Math.Ceiling(bounds.Height)));
        ImageAssetCache.Store(asset.Id, drawing);
        return asset;
    }

    // The SVG renderer builds WPF objects, so it runs on its own STA thread, like the PNG compositor.
    private static Task<T> RunSta<T>(Func<T> work)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(work()); }
            catch (Exception exception) { completion.SetException(exception); }
        }) { IsBackground = true, Name = "Drona SVG loader" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
