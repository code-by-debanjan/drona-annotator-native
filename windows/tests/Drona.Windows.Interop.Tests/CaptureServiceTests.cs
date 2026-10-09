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
        private int _calls;
        public int Calls => _calls;
        public Func<DisplayInfo, CancellationToken, CapturedImage>? OnCapture { get; init; }
        public CapturedImage Capture(DisplayInfo display, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            cancellationToken.ThrowIfCancellationRequested();
            if (Failure is not null) { throw Failure; }
            if (OnCapture is not null) { return OnCapture(display, cancellationToken); }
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

    [Fact]
    public async Task Batch_prepares_once_captures_displays_concurrently_and_restores_after_callbacks()
    {
        using var barrier = new Barrier(2);
        var primary = new Backend
        {
            OnCapture = (display, token) =>
            {
                Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(5), token));
                return new CapturedImage([1, 2, 3, 255], 1, 1, 4, display.Scale);
            }
        };
        var scope = new Scope();
        var preparations = 0;
        var callbacks = 0;
        var service = new WindowsScreenCaptureService(primary, new Backend(),
            (_, _) => throw new InvalidOperationException("Single-display preparation must not be used."), new Log(), _ =>
            {
                preparations++;
                return Task.FromResult<IAsyncDisposable>(scope);
            });
        await service.CaptureAllAsync([Display(), Display() with { Id = "second" }], (_, image) =>
        {
            Assert.False(scope.Restored);
            Assert.NotNull(image);
            Interlocked.Increment(ref callbacks);
        });
        Assert.Equal(1, preparations);
        Assert.Equal(2, primary.Calls);
        Assert.Equal(2, callbacks);
        Assert.True(scope.Restored);
    }

    [Fact]
    public async Task Batch_failure_on_one_display_does_not_discard_other_frames()
    {
        var primary = new Backend
        {
            OnCapture = (display, _) => display.Id == "failed"
                ? throw new UnauthorizedAccessException()
                : new CapturedImage([1, 2, 3, 255], 1, 1, 4, display.Scale)
        };
        var frames = new System.Collections.Concurrent.ConcurrentDictionary<string, bool>();
        var scope = new Scope();
        var service = new WindowsScreenCaptureService(primary, new Backend(), (_, _) => Task.FromResult<IAsyncDisposable>(scope), new Log());
        await service.CaptureAllAsync([Display(), Display() with { Id = "failed" }], (display, image) => frames[display.Id] = image is not null);
        Assert.True(frames["test"]);
        Assert.False(frames["failed"]);
        Assert.True(scope.Restored);
    }

    [Fact]
    public async Task Batch_cancellation_after_preparation_restores_without_capturing()
    {
        using var cancellation = new CancellationTokenSource();
        var primary = new Backend();
        var scope = new Scope();
        var service = new WindowsScreenCaptureService(primary, new Backend(), (_, _) =>
        {
            cancellation.Cancel();
            return Task.FromResult<IAsyncDisposable>(scope);
        }, new Log());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.CaptureAllAsync([Display()], (_, _) => { }, cancellation.Token));
        Assert.Equal(0, primary.Calls);
        Assert.True(scope.Restored);
    }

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