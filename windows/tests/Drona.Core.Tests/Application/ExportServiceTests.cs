using Drona.Core.Abstractions;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.Shapes;
using Xunit;

namespace Drona.Core.Tests.Application;

public class ExportServiceTests
{
    [Fact]
    public async Task A_filename_collision_preserves_the_existing_export_and_removes_temporary_files()
    {
        using var paths = new Paths();
        var service = new ExportService(new FakeScreenCaptureService(), new FakeCompositor(), paths, new Clock());
        var first = await service.ExportAsync(Display(), []);
        await File.WriteAllTextAsync(first.Path!, "Existing export");
        var second = await service.ExportAsync(Display(), []);
        Assert.False(second.Success);
        Assert.Equal("Existing export", await File.ReadAllTextAsync(first.Path!));
        Assert.Empty(Directory.GetFiles(paths.ExportsDirectory, "*.tmp"));
    }

    private sealed class Paths : IAppPaths, IDisposable
    {
        public string AppDataDirectory { get; } = Path.Combine(Path.GetTempPath(), "DronaExportTests", Guid.NewGuid().ToString());
        public string SettingsFilePath => Path.Combine(AppDataDirectory, "settings.json");
        public string LogsDirectory => AppDataDirectory;
        public string ExportsDirectory => Path.Combine(AppDataDirectory, "Pictures", "Drona");
        public void Dispose() { if (Directory.Exists(AppDataDirectory)) { Directory.Delete(AppDataDirectory, true); } }
    }
    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 10, 9, 12, 34, 56, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    private sealed class FakeScreenCaptureService : IScreenCaptureService
    {
        public int ThreadId { get; private set; }
        public Action? OnCapture { get; set; }
        public Task<CapturedImage> CaptureAsync(DisplayInfo display, CancellationToken cancellationToken = default)
        {
            ThreadId = Environment.CurrentManagedThreadId;
            OnCapture?.Invoke();
            return Task.FromResult(new CapturedImage(new byte[16], 2, 2, 8, display.Scale));
        }
    }
    private sealed class FakeCompositor : IExportCompositor
    {
        public int Calls { get; private set; }
        public int ThreadId { get; private set; }
        public Task<byte[]> ComposeAsync(CapturedImage capture, IReadOnlyList<Shape> shapes, CancellationToken cancellationToken = default)
        {
            Calls++;
            ThreadId = Environment.CurrentManagedThreadId;
            return Task.FromResult(new byte[] { 137, 80, 78, 71 });
        }
    }
    private static DisplayInfo Display(string name = "Display 1") => new("display", name, new PixelRect(0, 0, 2, 2), 1, true);

    // contract: C-EXP-1
    [Fact]
    public async Task Export_uses_the_required_filename_and_runs_capture_and_composition_off_the_caller_thread()
    {
        using var paths = new Paths();
        var capture = new FakeScreenCaptureService();
        var compositor = new FakeCompositor();
        var service = new ExportService(capture, compositor, paths, new Clock());
        var completed = new TaskCompletionSource<ExportResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        service.Completed += (_, result) => completed.TrySetResult(result);
        var caller = Environment.CurrentManagedThreadId;
        var result = await service.ExportAsync(Display(), []);
        Assert.True(result.Success);
        Assert.Equal("Drona_20261009_123456_Display_1.png", Path.GetFileName(result.Path));
        Assert.Equal(paths.ExportsDirectory, Path.GetDirectoryName(result.Path));
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, await File.ReadAllBytesAsync(result.Path!));
        Assert.NotEqual(caller, capture.ThreadId);
        Assert.NotEqual(caller, compositor.ThreadId);
        Assert.Empty(Directory.GetFiles(paths.ExportsDirectory, "*.tmp"));
        Assert.Equal(result, await completed.Task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task Unwritable_export_directory_reports_failure_without_throwing()
    {
        using var paths = new Paths();
        Directory.CreateDirectory(Path.GetDirectoryName(paths.ExportsDirectory)!);
        await File.WriteAllTextAsync(paths.ExportsDirectory, "Blocks directory creation");
        var service = new ExportService(new FakeScreenCaptureService(), new FakeCompositor(), paths, new Clock());
        var result = await service.ExportAsync(Display(), []);
        Assert.False(result.Success);
        Assert.False(result.Cancelled);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
        Assert.Equal("Blocks directory creation", await File.ReadAllTextAsync(paths.ExportsDirectory));
    }

    [Fact]
    public async Task Cancellation_during_capture_prevents_encoding_and_file_creation()
    {
        using var paths = new Paths();
        using var cancellation = new CancellationTokenSource();
        var capture = new FakeScreenCaptureService { OnCapture = cancellation.Cancel };
        var compositor = new FakeCompositor();
        var service = new ExportService(capture, compositor, paths, new Clock());
        var result = await service.ExportAsync(Display(), [], cancellation.Token);
        Assert.True(result.Cancelled);
        Assert.False(result.Success);
        Assert.Equal(0, compositor.Calls);
        Assert.False(Directory.Exists(paths.ExportsDirectory));
    }

    [Fact]
    public async Task Display_names_cannot_escape_the_export_folder()
    {
        using var paths = new Paths();
        var service = new ExportService(new FakeScreenCaptureService(), new FakeCompositor(), paths, new Clock());
        var result = await service.ExportAsync(Display(@"..\..\outside:name"), []);
        Assert.True(result.Success);
        Assert.Equal(paths.ExportsDirectory, Path.GetDirectoryName(result.Path));
        Assert.Equal("Drona_20261009_123456_outside_name.png", Path.GetFileName(result.Path));
    }
}