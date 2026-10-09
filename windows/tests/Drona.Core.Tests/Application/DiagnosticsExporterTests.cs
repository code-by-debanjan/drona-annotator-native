using Drona.Core.Diagnostics;
using Drona.Core.Domain.Displays;
using Xunit;

namespace Drona.Core.Tests.Application;

public class DiagnosticsExporterTests
{
    [Fact]
    public void Diagnostics_save_locally_and_reject_network_paths()
    {
        var path = Path.Combine(Path.GetTempPath(), "Drona-report-" + Guid.NewGuid() + ".txt");
        try
        {
            DiagnosticsExporter.SaveLocal(path, "Safe report");
            Assert.Equal("Safe report", File.ReadAllText(path));
            Assert.Throws<ArgumentException>(() => DiagnosticsExporter.SaveLocal(@"\\server\share\report.txt", "Safe report"));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Invalid_version_and_unstructured_lines_are_not_exported()
    {
        var privateText = "private user text C:\\Documents\\secret.txt";
        var report = DiagnosticsExporter.Build(privateText, Environment.OSVersion, [], [privateText], new Dictionary<DiagnosticCheck, bool>());
        Assert.DoesNotContain(privateText, report);
        Assert.Contains("[redacted]", report);
    }

    // contract: C-DIAG-1
    [Fact]
    public void Report_contains_layout_version_checks_and_logs_without_private_content()
    {
        var directory = Path.Combine(Path.GetTempPath(), "DronaDiagnosticsTests", Guid.NewGuid().ToString());
        try
        {
            var logger = new RollingFileDiagnosticLog(directory);
            var path = @"C:\Users\Someone\Documents\private-notes.docx";
            var title = "Private document window title";
            var text = "Private typed annotation text";
            logger.Error("Crash", $"{path} {title} {text}", new Exception(path));
            logger.Info(title, text);
            var report = DiagnosticsExporter.Build("1.2.3+build42", Environment.OSVersion,
                [new DisplayInfo(path, title, new PixelRect(-1920, 0, 1920, 1080), 1.5, true)],
                File.ReadLines(Path.Combine(directory, "drona.log")),
                new Dictionary<DiagnosticCheck, bool> { [DiagnosticCheck.DisplayEnumeration] = true });
            Assert.Contains("1.2.3+build42", report);
            Assert.Contains("1920x1080", report);
            Assert.Contains("scale 1.5", report);
            Assert.Contains("DisplayEnumeration: PASS", report);
            Assert.Contains("[ERROR] Crash", report);
            Assert.DoesNotContain(path, report);
            Assert.DoesNotContain(title, report);
            Assert.DoesNotContain(text, report);
        }
        finally { Directory.Delete(directory, true); }
    }
}