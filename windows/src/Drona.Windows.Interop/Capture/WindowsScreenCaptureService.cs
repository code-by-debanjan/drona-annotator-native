using Drona.Core.Abstractions;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;

namespace Drona.Windows.Interop.Capture;

public sealed class WindowsScreenCaptureService(
    IDisplayCapture primary, IDisplayCapture fallback,
    Func<DisplayInfo, CancellationToken, Task<IAsyncDisposable>> prepareWindows,
    IDiagnosticLog log) : IScreenCaptureService
{
    private readonly SemaphoreSlim _serial = new(1, 1);
    private readonly HashSet<(string Id, PixelRect Bounds, double Scale)> _fallbackOnly = [];

    public async Task<CapturedImage> CaptureAsync(DisplayInfo display, CancellationToken cancellationToken = default)
    {
        await _serial.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var scope = await prepareWindows(display, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            return await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var key = (display.Id, display.Bounds, display.Scale);
                if (_fallbackOnly.Contains(key)) { return fallback.Capture(display, cancellationToken); }
                try { return primary.Capture(display, cancellationToken); }
                catch (ScreenCaptureException exception)
                {
                    log.Warn("Capture", $"Desktop duplication failed ({exception.Failure}); using GDI fallback.");
                    if (exception.Failure is CaptureFailure.Unsupported or CaptureFailure.WrongAdapter) { _fallbackOnly.Add(key); }
                    cancellationToken.ThrowIfCancellationRequested();
                    return fallback.Capture(display, cancellationToken);
                }
            }, cancellationToken).ConfigureAwait(false);
        }
        finally { _serial.Release(); }
    }
}