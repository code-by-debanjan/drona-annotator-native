using System.Collections.Concurrent;
using Drona.Core.Abstractions;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;

namespace Drona.Windows.Interop.Capture;

public sealed class WindowsScreenCaptureService(
    IDisplayCapture primary, IDisplayCapture fallback,
    Func<DisplayInfo, CancellationToken, Task<IAsyncDisposable>> prepareWindows,
    IDiagnosticLog log,
    Func<CancellationToken, Task<IAsyncDisposable>>? prepareBatchWindows = null) : IScreenCaptureService
{
    private readonly SemaphoreSlim _serial = new(1, 1);
    private readonly ConcurrentDictionary<(string Id, PixelRect Bounds, double Scale), byte> _fallbackOnly = new();

    public async Task<CapturedImage> CaptureAsync(DisplayInfo display, CancellationToken cancellationToken = default)
    {
        await _serial.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var scope = await prepareWindows(display, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            return await Task.Run(() => CaptureDisplay(display, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        finally { _serial.Release(); }
    }

    public async Task CaptureAllAsync(IReadOnlyList<DisplayInfo> displays, Action<DisplayInfo, CapturedImage?> completed,
        CancellationToken cancellationToken = default)
    {
        if (displays.Count == 0) { return; }
        await _serial.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var scope = await (prepareBatchWindows is null
                ? prepareWindows(displays[0], cancellationToken)
                : prepareBatchWindows(cancellationToken)).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            await Task.WhenAll(displays.Select(display => Task.Run(() =>
            {
                CapturedImage? image;
                try { image = CaptureDisplay(display, cancellationToken); }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                catch (Exception exception)
                {
                    log.Error("Capture", "Display capture failed; using a transparent background.", exception);
                    image = null;
                }
                cancellationToken.ThrowIfCancellationRequested();
                completed(display, image);
            }, cancellationToken))).ConfigureAwait(false);
        }
        finally { _serial.Release(); }
    }

    private CapturedImage CaptureDisplay(DisplayInfo display, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = (display.Id, display.Bounds, display.Scale);
        if (_fallbackOnly.ContainsKey(key)) { return fallback.Capture(display, cancellationToken); }
        try { return primary.Capture(display, cancellationToken); }
        catch (ScreenCaptureException exception)
        {
            log.Warn("Capture", $"Desktop duplication failed ({exception.Failure}); using GDI fallback.");
            if (exception.Failure is CaptureFailure.Unsupported or CaptureFailure.WrongAdapter) { _fallbackOnly.TryAdd(key, 0); }
            cancellationToken.ThrowIfCancellationRequested();
            return fallback.Capture(display, cancellationToken);
        }
    }
}