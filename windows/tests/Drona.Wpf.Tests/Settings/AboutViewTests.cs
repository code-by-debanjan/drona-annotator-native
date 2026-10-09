using System.Reflection;
using System.IO;
using Drona.Core.Abstractions;
using Drona.Core.Diagnostics;
using Drona.Core.Domain.Displays;
using Drona.Wpf.Settings;
using Xunit;

namespace Drona.Wpf.Tests.Settings;

public class AboutViewTests
{
    private sealed class TestPaths : IAppPaths
    {
        public string AppDataDirectory { get; } = Path.Combine(Path.GetTempPath(), "DronaAboutTests", Guid.NewGuid().ToString());
        public string SettingsFilePath => Path.Combine(AppDataDirectory, "settings.json");
        public string LogsDirectory => AppDataDirectory;
        public string ExportsDirectory => AppDataDirectory;
    }
    private sealed class Displays : IDisplayService
    {
        public IReadOnlyList<DisplayInfo> GetDisplays() => [new DisplayInfo("private monitor id", "private monitor name", new PixelRect(0, 0, 1920, 1080), 1.5, true)];
        public event EventHandler? DisplaysChanged { add { } remove { } }
    }

    [WpfFact]
    public void Report_factory_reads_real_logs_and_runs_current_self_checks_without_private_data()
    {
        var paths = new TestPaths();
        try
        {
            var log = new RollingFileDiagnosticLog(paths.LogsDirectory);
            log.Warn("Settings", @"Private title and typed text C:\Documents\private.docx");
            var report = DiagnosticsReportFactory.Create(paths, new Displays(), () => false);
            Assert.Contains("DisplayEnumeration: PASS", report);
            Assert.Contains("SettingsLoaded: FAIL", report);
            Assert.Contains("LogReadable: PASS", report);
            Assert.Contains("NoticesAvailable: PASS", report);
            Assert.Contains("[WARN] Settings", report);
            Assert.DoesNotContain("private", report, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("C:\\Documents", report);
        }
        finally { Directory.Delete(paths.AppDataDirectory, true); }
    }

    [WpfFact]
    public void Identity_version_icon_and_embedded_notices_match_the_shipping_app()
    {
        var model = new AboutViewModel();
        Assert.Equal("Drona Annotator", model.Name);
        Assert.Equal("Copyright \u00A9 2026 Debanjan Bhattacharya. All rights reserved.", model.Copyright);
        var version = typeof(AppIdentity).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Assert.Equal(version, AppIdentity.InformationalVersion);
        Assert.Equal(64, AppIdentity.LoadIcon().PixelWidth);
        Assert.Contains("CommunityToolkit.Mvvm/8.4.2", model.Notices);
        Assert.Contains("MIT", model.Notices);
        Assert.DoesNotContain("\u00C2\u00A9", model.Notices);
        Assert.Contains("no third-party font files", model.Notices);
    }

    [WpfFact]
    public void Export_requires_a_preview_and_passes_the_preview_text_to_the_save_action()
    {
        var generated = 0;
        var model = new AboutViewModel(() => { generated++; return "Safe diagnostics report"; });
        string? saved = null;
        model.SaveRequested += text => saved = text;
        Assert.False(model.IsPreviewVisible);
        Assert.Equal(0, generated);
        model.PreviewDiagnosticsCommand.Execute(null);
        Assert.True(model.IsPreviewVisible);
        Assert.Equal(1, generated);
        Assert.Equal("Safe diagnostics report", model.DiagnosticsPreview);
        model.SaveDiagnosticsCommand.Execute(null);
        Assert.Equal(model.DiagnosticsPreview, saved);
        model.ClosePreviewCommand.Execute(null);
        Assert.False(model.IsPreviewVisible);
    }
}