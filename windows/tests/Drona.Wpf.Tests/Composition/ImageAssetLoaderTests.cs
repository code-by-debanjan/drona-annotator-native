using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drona.Core.Domain.Images;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Composition;
using Xunit;

namespace Drona.Wpf.Tests.Composition;

// Small real picture files for the Scenario 36 tests, made with the WPF encoders (no binary fixtures in the repo).
internal static class ImageFixtures
{
    public static byte[] Raster(string extension, int width, int height, Color color)
    {
        var pixels = new byte[width * height * 4];
        for (var index = 0; index < width * height; index++)
        {
            pixels[index * 4] = color.B;
            pixels[index * 4 + 1] = color.G;
            pixels[index * 4 + 2] = color.R;
            pixels[index * 4 + 3] = 255;
        }

        BitmapEncoder encoder = extension switch
        {
            ".png" or ".ico" => new PngBitmapEncoder(),
            ".jpg" => new JpegBitmapEncoder(),
            ".bmp" => new BmpBitmapEncoder(),
            ".gif" => new GifBitmapEncoder(),
            ".tif" => new TiffBitmapEncoder(),
            _ => throw new ArgumentOutOfRangeException(nameof(extension)),
        };
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        var bytes = stream.ToArray();
        return extension == ".ico" ? WrapAsIcon(bytes, width, height) : bytes;
    }

    // An .ico file may hold a PNG: 6-byte header, one 16-byte entry, then the PNG.
    private static byte[] WrapAsIcon(byte[] png, int width, int height)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)1);
        writer.Write((byte)width);
        writer.Write((byte)height);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(png.Length);
        writer.Write(22);
        writer.Write(png);
        return stream.ToArray();
    }

    public static string Svg(int width, int height, string fill) =>
        $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\"><rect width=\"{width}\" height=\"{height}\" fill=\"{fill}\"/></svg>";

    public static ImageShape Shape(ImageAsset asset, double x, double y, double width, double height) => new()
    {
        Asset = asset,
        Bounds = new(x, y, width, height),
        Style = Drona.Core.Domain.Style.Style.Create(Drona.Core.Domain.Style.Swatches.All[0], 1.0, 4, 24),
    };
}

// Roadmap Scenario 36 (WBD-1): reading and validating one picture file.
public sealed class ImageAssetLoaderTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("drona-images-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Write(string name, byte[] data)
    {
        var path = Path.Combine(_directory, name);
        File.WriteAllBytes(path, data);
        return path;
    }

    // contract: C-IMG-1
    [WpfTheory]
    [InlineData(".png")]
    [InlineData(".jpg")]
    [InlineData(".bmp")]
    [InlineData(".gif")]
    [InlineData(".tif")]
    [InlineData(".ico")]
    public async Task Every_supported_raster_format_loads_with_its_pixel_size(string extension)
    {
        var path = Write("picture" + extension, ImageFixtures.Raster(extension, 32, 16, Color.FromRgb(0x33, 0x66, 0x99)));

        var asset = await ImageAssetLoader.LoadAsync(path);

        Assert.Equal(ImageKind.Raster, asset.Kind);
        Assert.Equal(("picture" + extension, 32, 16), (asset.FileName, asset.Width, asset.Height));
        Assert.NotEmpty(asset.Data);
    }

    // contract: C-IMG-1
    [WpfFact]
    public async Task An_svg_loads_with_the_size_of_its_drawing()
    {
        var path = Write("vector.svg", System.Text.Encoding.UTF8.GetBytes(ImageFixtures.Svg(120, 60, "#336699")));

        var asset = await ImageAssetLoader.LoadAsync(path);

        Assert.Equal(ImageKind.Svg, asset.Kind);
        Assert.Equal((120, 60), (asset.Width, asset.Height));
    }

    // contract: C-IMG-1
    [WpfFact]
    public async Task A_missing_file_an_empty_file_and_an_unsupported_type_are_refused_with_a_reason()
    {
        var missing = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(Path.Combine(_directory, "none.png")));
        var empty = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(Write("empty.png", [])));
        var text = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(Write("notes.txt", [1, 2, 3])));

        Assert.Equal("the file doesn't exist", missing.Message);
        Assert.Equal("the file is empty", empty.Message);
        Assert.Equal("this type of file isn't a supported image", text.Message);
    }

    // contract: C-IMG-1
    [WpfFact]
    public async Task A_damaged_picture_is_refused()
    {
        var damaged = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(Write("broken.png", [1, 2, 3, 4, 5, 6, 7, 8])));
        var truncated = ImageFixtures.Raster(".png", 32, 16, Colors.Red).AsSpan(0, 20).ToArray();
        var cut = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(Write("cut.png", truncated)));

        Assert.Equal("the file isn't a valid image", damaged.Message);
        Assert.Equal("the file isn't a valid image", cut.Message);
    }

    // contract: C-IMG-1
    [WpfFact]
    public async Task A_file_over_25_MB_is_refused_without_being_read()
    {
        var path = Path.Combine(_directory, "huge.png");
        using (var stream = File.Create(path)) { stream.SetLength(ImageLimits.MaxFileBytes + 1); }

        var error = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(path));

        Assert.Equal("the file is larger than 25 MB", error.Message);
    }

    // contract: C-IMG-6
    [WpfFact]
    public async Task An_unsafe_svg_is_refused_before_it_is_rendered()
    {
        var script = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\"><script>alert(1)</script><rect width=\"10\" height=\"10\"/></svg>";
        var remote = "<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"10\" height=\"10\"><image xlink:href=\"http://example.invalid/a.png\" width=\"10\" height=\"10\"/></svg>";

        var first = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(Write("a.svg", System.Text.Encoding.UTF8.GetBytes(script))));
        var second = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(Write("b.svg", System.Text.Encoding.UTF8.GetBytes(remote))));

        Assert.Equal("the SVG contains scripts or embedded content that isn't supported", first.Message);
        Assert.Equal("the SVG refers to an external resource", second.Message);
    }

    [WpfFact]
    public async Task An_svg_without_drawable_content_is_refused()
    {
        var path = Write("empty.svg", System.Text.Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\"></svg>"));

        var error = await Assert.ThrowsAsync<ImageLoadException>(() => ImageAssetLoader.LoadAsync(path));

        Assert.Equal("the SVG has no drawable content", error.Message);
    }
}
