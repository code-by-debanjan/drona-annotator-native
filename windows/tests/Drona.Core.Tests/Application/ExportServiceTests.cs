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
        var first = await service.SaveAsync(Display(), []);
        await File.WriteAllTextAsync(first.Path!, "Existing export");
        var second = await service.SaveAsync(Display(), []);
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

    private sealed class FakeClipboard : IClipboardService
    {
        public int Calls { get; private set; }
        public int ThreadId { get; private set; }
        public CapturedImage? Image { get; private set; }
        public byte[]? Png { get; private set; }
        public Exception? Failure { get; set; }
        public void SetImage(CapturedImage image, byte[] png)
        {
            Calls++;
            ThreadId = Environment.CurrentManagedThreadId;
            if (Failure is not null) { throw Failure; }
            Image = image;
            Png = png;
        }
    }

    // contract: C-EXP-3
    [Fact]
    public async Task Copy_puts_the_same_composed_image_on_the_clipboard_and_writes_no_file()
    {
        using var paths = new Paths();
        var capture = new FakeScreenCaptureService();
        var compositor = new FakeCompositor();
        var clipboard = new FakeClipboard();
        var service = new ExportService(capture, compositor, paths, new Clock(), clipboard);
        var caller = Environment.CurrentManagedThreadId;

        var result = await service.CopyAsync(Display(), []);

        Assert.True(result.Success);
        Assert.Null(result.Path);
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, clipboard.Png);
        Assert.Equal(2, clipboard.Image!.Width);
        Assert.Equal(1, compositor.Calls);
        Assert.NotEqual(caller, clipboard.ThreadId);
        Assert.False(Directory.Exists(paths.ExportsDirectory));

        var saved = await service.SaveAsync(Display(), []);
        Assert.Equal(clipboard.Png, await File.ReadAllBytesAsync(saved.Path!));
    }

    // contract: C-EXP-3
    [Fact]
    public async Task Copy_reports_a_clipboard_failure_and_still_writes_no_file()
    {
        using var paths = new Paths();
        var clipboard = new FakeClipboard { Failure = new IOException("the clipboard is in use by another app.") };
        var service = new ExportService(new FakeScreenCaptureService(), new FakeCompositor(), paths, new Clock(), clipboard);

        var result = await service.CopyAsync(Display(), []);

        Assert.False(result.Success);
        Assert.False(result.Cancelled);
        Assert.Equal("the clipboard is in use by another app.", result.Error);
        Assert.False(Directory.Exists(paths.ExportsDirectory));
    }

    [Fact]
    public async Task Copy_without_a_clipboard_service_fails_cleanly()
    {
        using var paths = new Paths();
        var service = new ExportService(new FakeScreenCaptureService(), new FakeCompositor(), paths, new Clock());

        var result = await service.CopyAsync(Display(), []);

        Assert.False(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public async Task Cancellation_during_capture_prevents_a_clipboard_write()
    {
        using var paths = new Paths();
        using var cancellation = new CancellationTokenSource();
        var capture = new FakeScreenCaptureService { OnCapture = cancellation.Cancel };
        var clipboard = new FakeClipboard();
        var service = new ExportService(capture, new FakeCompositor(), paths, new Clock(), clipboard);

        var result = await service.CopyAsync(Display(), [], cancellation.Token);

        Assert.True(result.Cancelled);
        Assert.Equal(0, clipboard.Calls);
    }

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
        var result = await service.SaveAsync(Display(), []);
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
        var result = await service.SaveAsync(Display(), []);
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
        var result = await service.SaveAsync(Display(), [], cancellation.Token);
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
        var result = await service.SaveAsync(Display(@"..\..\outside:name"), []);
        Assert.True(result.Success);
        Assert.Equal(paths.ExportsDirectory, Path.GetDirectoryName(result.Path));
        Assert.Equal("Drona_20261009_123456_outside_name.png", Path.GetFileName(result.Path));
    }

    private sealed class ThrowingCapture : IScreenCaptureService
    {
        public Task<CapturedImage> CaptureAsync(DisplayInfo display, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("A whiteboard display must not be captured.");
    }

    private sealed class RecordingCompositor : IExportCompositor
    {
        public CapturedImage? Capture { get; private set; }
        public Task<byte[]> ComposeAsync(CapturedImage capture, IReadOnlyList<Shape> shapes, CancellationToken cancellationToken = default)
        {
            Capture = capture;
            return Task.FromResult(new byte[] { 137, 80, 78, 71 });
        }
    }

    // contract: C-WB-6
    [Fact]
    public async Task A_whiteboard_display_is_exported_as_the_board_color_without_any_screen_capture()
    {
        using var paths = new Paths();
        var compositor = new RecordingCompositor();
        var clipboard = new FakeClipboard();
        var service = new ExportService(new ThrowingCapture(), compositor, paths, new Clock(), clipboard);

        var copied = await service.CopyAsync(Display(), [], boardBackground: "#1f3d2b");
        var saved = await service.SaveAsync(Display(), [], boardBackground: "#FFFFFF");

        Assert.True(copied.Success, copied.Error);
        Assert.True(saved.Success, saved.Error);
        var image = compositor.Capture!;
        Assert.Equal((2, 2, 8, 1d), (image.Width, image.Height, image.Stride, image.Scale));
        Assert.All(Enumerable.Range(0, 4), pixel => Assert.Equal(new byte[] { 255, 255, 255, 255 }, image.Bgra[(pixel * 4)..(pixel * 4 + 4)]));
        Assert.Equal(2, clipboard.Image!.Width);
        Assert.Equal(new byte[] { 0x2B, 0x3D, 0x1F, 255 }, clipboard.Image.Bgra[..4]);
    }

    // contract: C-WB-6
    [Fact]
    public async Task Without_a_board_the_screen_is_still_captured()
    {
        using var paths = new Paths();
        var capture = new FakeScreenCaptureService();
        var calls = 0;
        capture.OnCapture = () => calls++;
        var service = new ExportService(capture, new FakeCompositor(), paths, new Clock());

        await service.SaveAsync(Display(), []);

        Assert.Equal(1, calls);
    }
}