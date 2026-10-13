using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Drona.Core.Domain.Images;

public static class ImageLimits
{
    public const long MaxFileBytes = 25L * 1024 * 1024;
    public const int MaxImagesPerBoard = 20;
    public const int MaxDecodePixels = 4096;
    public const long MaxRasterPixels = 200_000_000;
}

// Spec 3.17: an SVG is untrusted input. It is scanned before any parser sees it, so no external resource
// can be loaded and no network request can be made.
public static partial class SvgSafety
{
    // Returns null when the document is safe to hand to an SVG renderer, else a short reason (no trailing period).
    public static string? FindProblem(byte[] data)
    {
        XDocument document;
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using var stream = new MemoryStream(data);
            using var reader = XmlReader.Create(stream, settings);
            document = XDocument.Load(reader, LoadOptions.None);
        }
        catch (XmlException exception)
        {
            return exception.Message.Contains("DTD", StringComparison.OrdinalIgnoreCase) || exception.Message.Contains("DOCTYPE", StringComparison.OrdinalIgnoreCase)
                ? "the SVG contains a DOCTYPE, which isn't supported"
                : "the file is not a valid SVG";
        }

        if (!string.Equals(document.Root?.Name.LocalName, "svg", StringComparison.OrdinalIgnoreCase)) { return "the file is not an SVG image"; }
        if (document.Nodes().OfType<XProcessingInstruction>().Any()) { return "the SVG refers to an external style sheet"; }

        foreach (var element in document.Root!.DescendantsAndSelf())
        {
            var name = element.Name.LocalName;
            if (name.Equals("script", StringComparison.OrdinalIgnoreCase) || name.Equals("foreignObject", StringComparison.OrdinalIgnoreCase))
            {
                return "the SVG contains scripts or embedded content that isn't supported";
            }

            if (name.Equals("style", StringComparison.OrdinalIgnoreCase) && IsExternalReference(element.Value, isCss: true))
            {
                return "the SVG refers to an external resource";
            }

            foreach (var attribute in element.Attributes())
            {
                var attributeName = attribute.Name.LocalName;
                if (attributeName.StartsWith("on", StringComparison.OrdinalIgnoreCase)) { return "the SVG contains scripts that aren't supported"; }
                if (attributeName.Equals("href", StringComparison.OrdinalIgnoreCase) && IsExternalLink(attribute.Value)) { return "the SVG refers to an external resource"; }
                if (IsExternalReference(attribute.Value, isCss: true)) { return "the SVG refers to an external resource"; }
            }
        }

        return null;
    }

    // Allowed: an internal "#id" or an embedded image.
    private static bool IsExternalLink(string value)
    {
        var trimmed = value.Trim();
        return !(trimmed.StartsWith('#') || trimmed.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsExternalReference(string value, bool isCss) =>
        isCss && (UrlFunction().IsMatch(value) || value.Contains("@import", StringComparison.OrdinalIgnoreCase));

    // url(...) that does not start with "#" or "data:image/". Atomic groups stop the optional quote from backtracking.
    [GeneratedRegex(@"url\((?>\s*)(?>['""]?)(?>\s*)(?!#|data:image/)", RegexOptions.IgnoreCase)]
    private static partial Regex UrlFunction();
}
