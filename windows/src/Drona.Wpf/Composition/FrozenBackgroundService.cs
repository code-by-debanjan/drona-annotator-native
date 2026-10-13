using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Wpf.Overlay;

namespace Drona.Wpf.Composition;

public sealed class FrozenBackgroundService(
    Dispatcher dispatcher,
    Func<IReadOnlyList<IFrozenBackgroundTarget>> targets,
    Func<IReadOnlyList<DisplayInfo>, Action<DisplayInfo, CapturedImage?>, CancellationToken, Task> capture,
    IDiagnosticLog log) : IDisposable
{
    private CancellationTokenSource? _cancellation;
    private Dictionary<string, (IFrozenBackgroundTarget Target, DisplayInfo Display)> _captureTargets = [];
    private bool _drawing;
    private bool _enabled = true;
    private bool _disposed;

    public Task CaptureTask { get; private set; } = Task.CompletedTask;
    public bool IsCapturing => _cancellation is not null;
    public event Action? FrameReady;
    public event Action? CaptureFinished;

    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value || _disposed) { return; }
            _enabled = value;
            if (!value) { Clear(); }
            else if (_drawing) { StartCapture(); }
        }
    }

    public void BeginDrawing()
    {
        if (_disposed) { return; }
        if (_drawing) { ReconcileDisplays(); return; }
        _drawing = true;
        if (_enabled) { StartCapture(); }
    }

    public void EndDrawing()
    {
        _drawing = false;
        Clear();
    }

    public void Refresh()
    {
        if (_drawing && _enabled && !_disposed) { StartCapture(); }
    }

    // The target set changed (a whiteboard opened or closed on a display): recapture only if it differs.
    public void TargetsChanged()
    {
        if (_drawing && !_disposed) { ReconcileDisplays(); }
    }

    private void ReconcileDisplays()
    {
        if (!_enabled) { return; }
        var current = targets();
        if (current.Count == _captureTargets.Count && current.All(target =>
            _captureTargets.TryGetValue(target.Display.Id, out var previous)
            && ReferenceEquals(previous.Target, target)
            && previous.Display.Bounds == target.Display.Bounds
            && previous.Display.Scale == target.Display.Scale)) { return; }
        StartCapture();
    }

    private void Clear()
    {
        _cancellation?.Cancel();
        _cancellation = null;
        _captureTargets.Clear();
        foreach (var target in targets())
        {
            target.SetFrozenBackground(null);
            target.SetBackgroundPending(false);
        }
    }

    private void StartCapture()
    {
        _cancellation?.Cancel();
        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        var snapshot = targets().ToDictionary(target => target.Display.Id, target => (Target: target, Display: target.Display));
        _captureTargets = snapshot;
        foreach (var entry in snapshot.Values) { entry.Target.SetBackgroundPending(true); }
        CaptureTask = CaptureAsync(snapshot, cancellation);
    }

    private async Task CaptureAsync(Dictionary<string, (IFrozenBackgroundTarget Target, DisplayInfo Display)> snapshot, CancellationTokenSource cancellation)
    {
        var token = cancellation.Token;
        var frameReady = false;
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await capture(snapshot.Values.Select(entry => entry.Display).ToArray(), (display, image) =>
            {
                var bitmap = image is null ? null : FrozenBackgroundLayer.CreateBitmap(image);
                dispatcher.Invoke(() =>
                {
                    if (token.IsCancellationRequested || _disposed || !_drawing || !_enabled) { return; }
                    var target = snapshot[display.Id].Target;
                    if (!targets().Contains(target) || target.Display.Bounds != display.Bounds || target.Display.Scale != display.Scale) { return; }
                    target.SetFrozenBackground(bitmap);
                    target.SetBackgroundPending(false);
                    if (bitmap is not null) { frameReady = true; }
                });
            }, token);
            if (frameReady && !token.IsCancellationRequested && !_disposed && _drawing && _enabled) { FrameReady?.Invoke(); }
            log.Info("FrozenBackground", $"Capture completed in {elapsed.ElapsedMilliseconds} ms.");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception exception)
        {
            log.Error("FrozenBackground", "Capture failed; drawing remains available.", exception);
            if (!token.IsCancellationRequested)
            {
                foreach (var target in snapshot.Values.Select(entry => entry.Target).Where(target => targets().Contains(target))) { target.SetFrozenBackground(null); }
            }
        }
        finally
        {
            if (ReferenceEquals(_cancellation, cancellation))
            {
                _cancellation = null;
                foreach (var target in snapshot.Values.Select(entry => entry.Target).Where(target => targets().Contains(target))) { target.SetBackgroundPending(false); }
                CaptureFinished?.Invoke();
            }
            cancellation.Dispose();
        }
    }

    public void Dispose()
    {
        if (_disposed) { return; }
        _disposed = true;
        EndDrawing();
    }
}