using System.IO;
using Drona.Core.Abstractions;
using Drona.Core.Diagnostics;

namespace Drona.Wpf.Settings;

public static class DiagnosticsReportFactory
{
    public static string Create(IAppPaths paths, IDisplayService displayService, Func<bool> settingsLoaded)
    {
        var checks = new Dictionary<DiagnosticCheck, bool> { [DiagnosticCheck.SettingsLoaded] = settingsLoaded() };
        var displays = displayService.GetDisplays();
        checks[DiagnosticCheck.DisplayEnumeration] = displays.Count > 0;
        string[] logs = [];
        try
        {
            var file = Path.Combine(paths.LogsDirectory, "drona.log");
            if (File.Exists(file)) { logs = File.ReadLines(file).TakeLast(100).ToArray(); }
            checks[DiagnosticCheck.LogReadable] = File.Exists(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            checks[DiagnosticCheck.LogReadable] = false;
        }
        using var notices = System.Windows.Application.GetResourceStream(
            new Uri("/Drona.Wpf;component/Assets/Licenses/ThirdPartyNotices.txt", UriKind.Relative))?.Stream;
        checks[DiagnosticCheck.NoticesAvailable] = notices?.Length > 0;
        return DiagnosticsExporter.Build(AppIdentity.InformationalVersion, Environment.OSVersion, displays, logs, checks);
    }
}