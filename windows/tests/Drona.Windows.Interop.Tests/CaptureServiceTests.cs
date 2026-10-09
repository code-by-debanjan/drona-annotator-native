using Drona.Core.Abstractions;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Windows.Interop.Capture;
using Xunit;

namespace Drona.Windows.Interop.Tests;

public class CaptureServiceTests
{
    [Fact]
    public async Task Unsupported_duplication_is_not_retried_until_display_configuration_changes()
    {
        var primary = new Backend { Failure = new ScreenCaptureException(CaptureFailure.Unsupported, "Unavailable") };
        var fallback = new Backend();
        var service = new WindowsScreenCaptureService(primary, fallback, (_, _) => Task.FromResult<IAsyncDisposable>(new Scope()), new Log());
        await service.CaptureAsync(Display());
        await service.CaptureAsync(Display());
        Assert.Equal(1, primary.Calls);
        Assert.Equal(2, fallback.Calls);
        await service.CaptureAsync(Display() with { Scale = 2 });
        Assert.Equal(2, primary.Calls);
    }

    private sealed class Backend : IDisplayCapture
    {
        public ScreenCaptureException? Failure { get; set; }
        public int Calls { get; private set; }
        public CapturedImage Capture(DisplayInfo display, CancellationToken cancellationToken)
        {
            Calls++;
            cancellationToken.ThrowIfCancellationRequested();
            if (Failure is not null) { throw Failure; }
            return new CapturedImage([1, 2, 3, 255], 1, 1, 4, display.Scale);
        }
    }
    private sealed class Scope : IAsyncDisposable
    {
        public bool Restored { get; private set; }
        public ValueTask DisposeAsync() { Restored = true; return ValueTask.CompletedTask; }
    }
    private sealed class Log : IDiagnosticLog
    {
        public int Warnings { get; private set; }
        public void Info(string category, string message) { }
        public void Warn(string category, string message) => Warnings++;
        public void Error(string category, string message, Exception? exception = null) { }
    }
    private static DisplayInfo Display() => new("test", "Display 1", new PixelRect(0, 0, 1, 1), 1.5, true);

    [Theory]
    [InlineData(CaptureFailure.AccessLost)]
    [InlineData(CaptureFailure.ProtectedContent)]
    [InlineData(CaptureFailure.WrongAdapter)]
    [InlineData(CaptureFailure.OutputBusy)]
    public async Task Duplication_failure_uses_fallback_and_always_restores_windows(CaptureFailure failure)
    {
        var primary = new Backend { Failure = new ScreenCaptureException(failure, "Unavailable") };
        var fallback = new Backend();
        var scope = new Scope();
        var log = new Log();
        var service = new WindowsScreenCaptureService(primary, fallback, (_, _) => Task.FromResult<IAsyncDisposable>(scope), log);
        var image = await service.CaptureAsync(Display());
        Assert.Equal(1.5, image.Scale);
        Assert.Equal(1, primary.Calls);
        Assert.Equal(1, fallback.Calls);
        Assert.True(scope.Restored);
        Assert.Equal(1, log.Warnings);
    }

    [Fact]
    public async Task Cancellation_after_window_preparation_restores_without_capturing()
    {
        var primary = new Backend();
        var fallback = new Backend();
        var scope = new Scope();
        using var cancellation = new CancellationTokenSource();
        var service = new WindowsScreenCaptureService(primary, fallback, (_, _) =>
        {
            cancellation.Cancel();
            return Task.FromResult<IAsyncDisposable>(scope);
        }, new Log());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.CaptureAsync(Display(), cancellation.Token));
        Assert.True(scope.Restored);
        Assert.Equal(0, primary.Calls);
        Assert.Equal(0, fallback.Calls);
    }
}