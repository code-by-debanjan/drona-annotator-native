namespace Drona.Core.Domain.Style;

public readonly record struct Hsv(double Hue, double Saturation, double Value)
{
    public static Hsv FromRgb(string hex)
    {
        if (!CustomColor.TryParse(hex, out var normalized))
        {
            throw new ArgumentException("Hex color value is invalid.", nameof(hex));
        }

        var rgb = ParseHex(normalized);
        var red = rgb[0] / 255d;
        var green = rgb[1] / 255d;
        var blue = rgb[2] / 255d;
        var max = Math.Max(red, Math.Max(green, blue));
        var min = Math.Min(red, Math.Min(green, blue));
        var delta = max - min;

        var hue = 0d;
        if (delta != 0)
        {
            hue = max switch
            {
                var v when v == red => ((green - blue) / delta) % 6d,
                var v when v == green => (blue - red) / delta + 2d,
                _ => (red - green) / delta + 4d,
            } * 60d;
        }

        var saturation = max == 0 ? 0 : delta / max;
        return new Hsv((hue + 360d) % 360d, saturation, max);
    }

    public string ToHex() => CustomColor.FromHsv(this);

    private static byte[] ParseHex(string hex)
    {
        var value = hex.Trim();
        if (value.StartsWith('#')) { value = value[1..]; }
        var bytes = new byte[3];
        for (var i = 0; i < 3; i++)
        {
            var offset = i * 2;
            bytes[i] = Convert.ToByte(value.Substring(offset, 2), 16);
        }

        return bytes;
    }
}

public static class CustomColor
{
    public const string DefaultHex = "#D40007";

    public static bool TryParse(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var candidate = value.Trim();
        if (candidate.StartsWith('#'))
        {
            candidate = candidate[1..];
        }

        if (candidate.Length == 3)
        {
            candidate = string.Concat(candidate.Select(character => new string(character, 2)));
        }

        if (candidate.Length != 6 || candidate.Any(character => !Uri.IsHexDigit(character)))
        {
            return false;
        }

        normalized = $"#{candidate.ToUpperInvariant()}";
        return true;
    }

    public static string? Parse(string? value) => TryParse(value, out var normalized) ? normalized : null;

    public static string FromHsv(Hsv hsv)
    {
        var hue = ((hsv.Hue % 360d) + 360d) % 360d;
        var saturation = Math.Clamp(hsv.Saturation, 0d, 1d);
        var value = Math.Clamp(hsv.Value, 0d, 1d);

        var chroma = value * saturation;
        var x = chroma * (1d - Math.Abs((hue / 60d) % 2d - 1d));
        var match = value - chroma;

        double red;
        double green;
        double blue;

        switch ((int)Math.Floor(hue / 60d) % 6)
        {
            case 0:
                red = chroma; green = x; blue = 0d; break;
            case 1:
                red = x; green = chroma; blue = 0d; break;
            case 2:
                red = 0d; green = chroma; blue = x; break;
            case 3:
                red = 0d; green = x; blue = chroma; break;
            case 4:
                red = x; green = 0d; blue = chroma; break;
            default:
                red = chroma; green = 0d; blue = x; break;
        }

        var channel = (byte)Math.Round((red + match) * 255d);
        var greenChannel = (byte)Math.Round((green + match) * 255d);
        var blueChannel = (byte)Math.Round((blue + match) * 255d);

        return $"#{channel:X2}{greenChannel:X2}{blueChannel:X2}";
    }
}

public static class CheckInk
{
    public static string For(string hex)
    {
        var normalized = CustomColor.Parse(hex) ?? CustomColor.DefaultHex;
        var darkContrast = Contrast(normalized, "#1A1300");
        var lightContrast = Contrast(normalized, "#FFFFFF");
        return darkContrast >= lightContrast ? "#1A1300" : "#FFFFFF";
    }

    private static double Contrast(string first, string second)
    {
        var a = RelativeLuminance(first);
        var b = RelativeLuminance(second);
        var lighter = Math.Max(a, b);
        var darker = Math.Min(a, b);
        return (lighter + 0.05d) / (darker + 0.05d);
    }

    private static double RelativeLuminance(string hex)
    {
        var normalized = CustomColor.Parse(hex) ?? CustomColor.DefaultHex;
        var red = Convert.ToInt32(normalized.Substring(1, 2), 16) / 255d;
        var green = Convert.ToInt32(normalized.Substring(3, 2), 16) / 255d;
        var blue = Convert.ToInt32(normalized.Substring(5, 2), 16) / 255d;

        static double Channel(double value) => value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

        return 0.2126 * Channel(red) + 0.7152 * Channel(green) + 0.0722 * Channel(blue);
    }
}
