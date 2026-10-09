using System.IO;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Style;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Drona.Wpf.Toolbar;
using Xunit;

namespace Drona.Wpf.Tests.Toolbar;

public class ToolbarExportTests
{
    private sealed class Paths : IAppPaths
    {
        public string AppDataDirectory { get; } = Path.Combine(Path.GetTempPath(), "DronaToolbarExport", Guid.NewGuid().ToString());
        public string SettingsFilePath => Path.Combine(AppDataDirectory, "settings.json");
        public string LogsDirectory => AppDataDirectory;
        public string ExportsDirectory => Path.Combine(AppDataDirectory, "Pictures", "Drona");
    }
    private sealed class FakeCapture : IScreenCaptureService
    {
        public Task<CapturedImage> CaptureAsync(DisplayInfo display, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CapturedImage([230, 230, 230, 255], 1, 1, 4, 1));
    }

    [WpfFact]
    public async Task Toolbar_reports_success_and_failure_and_stays_usable()
    {
        var paths = new Paths();
        var toolbar = new ToolbarViewModel(new ToolController(Style.Create(Swatches.All[0], 1, 4, 24)),
            new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new ModeEffects()));
        Assert.False(toolbar.IsExportAvailable);
        Assert.False(toolbar.SaveScreenshotCommand.CanExecute(null));
        var display = new DisplayInfo("primary", "Display 1", new PixelRect(0, 0, 1, 1), 1, true);
        toolbar.ConfigureExport(new ExportService(new FakeCapture(), new WpfExportCompositor(), paths), () => display);
        try
        {
            await toolbar.SaveScreenshotCommand.ExecuteAsync(null);
            Assert.StartsWith("Saved: ", toolbar.ExportStatus);
            Assert.False(toolbar.IsExporting);
            Assert.True(toolbar.SaveScreenshotCommand.CanExecute(null));
            toolbar.SetInteractionLocked(true);
            Assert.False(toolbar.SaveScreenshotCommand.CanExecute(null));
            toolbar.SetInteractionLocked(false);
            Assert.True(toolbar.SaveScreenshotCommand.CanExecute(null));
            Directory.Delete(paths.ExportsDirectory, true);
            await File.WriteAllTextAsync(paths.ExportsDirectory, "Blocked directory");
            await toolbar.SaveScreenshotCommand.ExecuteAsync(null);
            Assert.StartsWith("Export failed: ", toolbar.ExportStatus);
            Assert.False(toolbar.IsExporting);
            Assert.True(toolbar.SelectToolCommand.CanExecute(Tool.Pen));
            Assert.True(toolbar.SaveScreenshotCommand.CanExecute(null));
        }
        finally { if (Directory.Exists(paths.AppDataDirectory)) { Directory.Delete(paths.AppDataDirectory, true); } }
    }
}