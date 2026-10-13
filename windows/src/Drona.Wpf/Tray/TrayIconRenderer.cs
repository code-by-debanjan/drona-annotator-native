using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Drona.Wpf.Tray;

public static class TrayIconRenderer
{
    private static readonly Lazy<Bitmap?> Logo = new(LoadLogo);

    // The logo from Assets/Icons/Drona.png (synced from branding/logo.png); null falls back to the drawn glyph.
    private static Bitmap? LoadLogo()
    {
        try
        {
            using var source = System.Windows.Application.GetResourceStream(new Uri("/Drona.Wpf;component/Assets/Icons/Drona.png", UriKind.Relative))?.Stream;
            if (source is null) { return null; }
            using var memory = new MemoryStream();
            source.CopyTo(memory);
            memory.Position = 0;
            using var decoded = new Bitmap(memory);
            return new Bitmap(decoded);
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    public static Bitmap Render(bool light, bool highContrast, bool active)
    {
        var bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);
        if (!highContrast && Logo.Value is { } logo)
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(logo, 0, 0, 32, 32);
        }
        else
        {
            // High contrast keeps the monochrome glyph so it follows the system colors.
            var foreground = highContrast ? SystemColors.WindowText : light ? Color.FromArgb(28, 31, 38) : Color.FromArgb(242, 244, 248);
            using var pen = new Pen(foreground, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawLine(pen, 8, 24, 24, 8);
            graphics.DrawLine(pen, 13, 8, 24, 8);
            graphics.DrawLine(pen, 24, 8, 24, 19);
        }
        if (active)
        {
            using var brush = new SolidBrush(highContrast ? SystemColors.WindowText : light ? Color.FromArgb(6, 118, 71) : Color.FromArgb(76, 195, 138));
            graphics.FillEllipse(brush, 23, 24, 6, 6);
        }
        return bitmap;
    }

    public static Icon Create(bool light, bool highContrast, bool active)
    {
        using var bitmap = Render(light, highContrast, active);
        using var png = new MemoryStream();
        bitmap.Save(png, ImageFormat.Png);
        var data = png.ToArray();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true);
        writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)1);
        writer.Write((byte)32); writer.Write((byte)32); writer.Write((byte)0); writer.Write((byte)0);
        writer.Write((ushort)1); writer.Write((ushort)32); writer.Write(data.Length); writer.Write(22); writer.Write(data);
        stream.Position = 0;
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }
}