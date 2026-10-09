using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Drona.Core.Domain.Displays;

namespace Drona.Core.Diagnostics;

public enum DiagnosticCheck { DisplayEnumeration, SettingsLoaded, LogReadable, NoticesAvailable }

public static partial class DiagnosticsExporter
{
    public static void SaveLocal(string path, string report)
    {
        var fullPath = Path.GetFullPath(path);
        var location = new Uri(fullPath);
        if (location.IsUnc || new DriveInfo(Path.GetPathRoot(fullPath)!).DriveType == DriveType.Network)
        {
            throw new ArgumentException("Choose a local drive for diagnostics export.");
        }
        File.WriteAllText(fullPath, report);
    }

    private static readonly HashSet<string> Categories = ["Startup", "Settings", "Hotkeys", "Crash", "Display", "Overlay"];

    public static string Build(string version, OperatingSystem operatingSystem, IReadOnlyList<DisplayInfo> displays,
        IEnumerable<string> recentLogLines, IReadOnlyDictionary<DiagnosticCheck, bool> checks)
    {
        var report = new StringBuilder();
        report.AppendLine("Drona Annotator diagnostics");
        report.AppendLine($"Version/build: {(VersionPattern().IsMatch(version) ? version : "[redacted]")}");
        report.AppendLine($"OS: {operatingSystem.Platform} {operatingSystem.Version}");
        report.AppendLine("Display layout:");
        for (var index = 0; index < displays.Count; index++)
        {
            var display = displays[index];
            report.AppendLine(FormattableString.Invariant($"  Display {index + 1}: {display.Bounds.X},{display.Bounds.Y} {display.Bounds.Width}x{display.Bounds.Height}, scale {display.Scale}, primary {display.IsPrimary}"));
        }
        report.AppendLine("Self-check results:");
        foreach (var (check, passed) in checks.OrderBy(entry => entry.Key))
        {
            if (Enum.IsDefined(check)) { report.AppendLine($"  {check}: {(passed ? "PASS" : "FAIL")}"); }
        }
        report.AppendLine("Recent log metadata (free-form messages omitted for privacy):");
        foreach (var line in recentLogLines.TakeLast(100))
        {
            var match = LogPattern().Match(line);
            if (!match.Success || !DateTimeOffset.TryParse(match.Groups[1].Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time))
            {
                continue;
            }
            var category = Categories.Contains(match.Groups[3].Value) ? match.Groups[3].Value : "Other";
            report.AppendLine($"  {time:O} [{match.Groups[2].Value}] {category}: [message omitted]");
        }
        return report.ToString();
    }

    [GeneratedRegex(@"^\d+\.\d+\.\d+(?:\.\d+)?(?:[-+][A-Za-z0-9._-]+)?$")]
    private static partial Regex VersionPattern();
    [GeneratedRegex(@"^(\S+) \[(INFO|WARN|ERROR)\] ([^:\r\n]+):", RegexOptions.CultureInvariant)]
    private static partial Regex LogPattern();
}