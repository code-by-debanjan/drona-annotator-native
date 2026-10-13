using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using Drona.Windows.Interop.Capture;
using Drona.Wpf.Overlay;

namespace Drona.Wpf.Composition;

// Spec 3.8a: while Drawing, shows a live copy of each display (a WriteableBitmap fed by an ILiveBackgroundSource)
// in the frozen-background layer. Every Drona window stays excluded from capture for the whole feed.
public sealed class LiveBackgroundService : IDisposable
{
    private sealed class Session(IFrozenBackgroundTarget target, DisplayInfo display, ILiveBackgroundSource source, CancellationTokenSource cancellation)
    {
        public IFrozenBackgroundTarget Target { get; } = target;
        public DisplayInfo Display { get; } = display;
        public ILiveBackgroundSource Source { get; } = source;
        public CancellationTokenSource Cancellation { get; } = cancellation;
        public WriteableBitmap? Bitmap { get; set; }
    }

    private readonly Dispatcher _dispatcher;
    private readonly Func<IReadOnlyList<IFrozenBackgroundTarget>> _targets;
    private readonly Func<ILiveBackgroundSource> _createSource;
    private readonly Func<IReadOnlyList<nint>> _windowHandles;
    private readonly Func<nint, IDisposable?> _exclude;
    private readonly IDiagnosticLog _log;
    private readonly DispatcherTimer _sweep;
    private readonly Dictionary<string, Session> _sessions = [];
    private readonly Dictionary<nint, IDisposable> _excluded = [];
    private bool _drawing;
    private bool _disposed;

    // windowHandles returns the handles of every Drona window (called on the UI thread).
    public LiveBackgroundService(Dispatcher dispatcher, Func<IReadOnlyList<IFrozenBackgroundTarget>> targets,
        Func<ILiveBackgroundSource> createSource, Func<IReadOnlyList<nint>> windowHandles, IDiagnosticLog log,
        Func<nint, IDisposable?>? exclude = null, TimeSpan? sweepInterval = null)
    {
        _dispatcher = dispatcher;
        _targets = targets;
        _createSource = createSource;
        _windowHandles = windowHandles;
        _exclude = exclude ?? CaptureExclusion.TryApply;
        _log = log;
        _sweep = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = sweepInterval ?? TimeSpan.FromSeconds(1) };
        _sweep.Tick += (_, _) => ExcludeOwnWindows();
    }

    // False after a failure, until the user turns the setting off and on again.
    public bool IsAvailable { get; private set; } = true;
    public bool IsRunning => _sessions.Count > 0;

    // Raised on the UI thread with the reason, once per failure; the owner shows M14 and falls back.
    public event Action<string>? Unavailable;

    public void ResetAvailability() => IsAvailable = true;

    public void Begin()
    {
        if (_disposed) { return; }
        _drawing = true;
        Reconcile();
    }

    public void End()
    {
        _drawing = false;
        StopAll();
    }

    // The target set changed (a whiteboard opened or closed, or the displays changed).
    public void TargetsChanged()
    {
        if (_drawing && !_disposed) { Reconcile(); }
    }

    private void Reconcile()
    {
        if (!IsAvailable) { return; }
        var wanted = _targets().ToDictionary(target => target.Display.Id);
        foreach (var id in _sessions.Keys.ToArray())
        {
            var session = _sessions[id];
            if (wanted.TryGetValue(id, out var target) && ReferenceEquals(target, session.Target)
                && target.Display.Bounds == session.Display.Bounds && target.Display.Scale == session.Display.Scale) { continue; }
            StopSession(id);
        }

        var missing = wanted.Values.Where(target => !_sessions.ContainsKey(target.Display.Id)).ToArray();
        if (missing.Length == 0) { return; }
        if (!ExcludeOwnWindows(requireOverlays: missing))
        {
            Fail("Drona's windows cannot be hidden from capture on this version of Windows.");
            return;
        }
        _sweep.Start();
        foreach (var target in missing) { StartSession(target); }
    }

    // Applies the capture exclusion to every Drona window not yet excluded and releases handles that no longer exist.
    private bool ExcludeOwnWindows(IReadOnlyList<IFrozenBackgroundTarget>? requireOverlays = null)
    {
        var current = _windowHandles().Where(handle => handle != 0).ToHashSet();
        foreach (var gone in _excluded.Keys.Where(handle => !current.Contains(handle)).ToArray())
        {
            _excluded[gone].Dispose();
            _excluded.Remove(gone);
        }

        var overlayHandles = (requireOverlays ?? []).OfType<Window>().Select(window => new WindowInteropHelper(window).Handle).ToHashSet();
        foreach (var handle in current.Where(handle => !_excluded.ContainsKey(handle)))
        {
            if (_exclude(handle) is { } scope) { _excluded[handle] = scope; }
            else if (overlayHandles.Contains(handle)) { return false; }
        }
        return true;
    }

    private void StartSession(IFrozenBackgroundTarget target)
    {
        var display = target.Display;
        var cancellation = new CancellationTokenSource();
        ILiveBackgroundSource source;
        try { source = _createSource(); }
        catch (Exception exception) { Fail("The live view could not be created.", exception); return; }
        var session = new Session(target, display, source, cancellation);
        _sessions[display.Id] = session;
        target.SetBackgroundPending(true);
        source.FrameReady += (_, frame) => OnFrame(session, frame);
        source.Failed += exception => _dispatcher.InvokeAsync(() => OnSourceFailed(session, exception));
        _ = StartAsync(session);
    }

    private async Task StartAsync(Session session)
    {
        try { await session.Source.StartAsync(session.Display, session.Cancellation.Token); }
        catch (OperationCanceledException) when (session.Cancellation.IsCancellationRequested) { }
        catch (Exception exception) { await _dispatcher.InvokeAsync(() => OnSourceFailed(session, exception)); }
    }

    // Runs on the source's thread. It waits for the UI thread so the source can reuse its pixel buffer afterwards.
    private void OnFrame(Session session, LiveFrame frame)
    {
        try { _dispatcher.InvokeAsync(() => ApplyFrame(session, frame)).Task.Wait(session.Cancellation.Token); }
        catch (OperationCanceledException) { }
    }

    private void ApplyFrame(Session session, LiveFrame frame)
    {
        if (_disposed || session.Cancellation.IsCancellationRequested || !ReferenceEquals(_sessions.GetValueOrDefault(session.Display.Id), session)) { return; }
        var scale = session.Display.Scale;
        var first = session.Bitmap is null;
        if (session.Bitmap is null || session.Bitmap.PixelWidth != frame.Width || session.Bitmap.PixelHeight != frame.Height)
        {
            session.Bitmap = new WriteableBitmap(frame.Width, frame.Height, 96 * scale, 96 * scale, PixelFormats.Bgr32, null);
            frame = frame with { Changed = new PixelRect(0, 0, frame.Width, frame.Height) };
            first = true;
        }

        var changed = frame.Changed;
        session.Bitmap.WritePixels(new Int32Rect(changed.X, changed.Y, changed.Width, changed.Height), frame.Pixels, frame.Stride, changed.X, changed.Y);
        if (!first) { return; }
        session.Target.SetFrozenBackground(session.Bitmap);
        session.Target.SetBackgroundPending(false);
        _log.Info("LiveBackground", $"First live frame shown for {session.Display.Id}.");
    }

    private void OnSourceFailed(Session session, Exception exception)
    {
        if (_disposed || !ReferenceEquals(_sessions.GetValueOrDefault(session.Display.Id), session)) { return; }
        Fail("The live view stopped.", exception);
    }

    private void Fail(string reason, Exception? exception = null)
    {
        if (exception is null) { _log.Warn("LiveBackground", reason); }
        else { _log.Error("LiveBackground", reason, exception); }
        IsAvailable = false;
        StopAll();
        Unavailable?.Invoke(reason);
    }

    private void StopSession(string displayId)
    {
        if (!_sessions.Remove(displayId, out var session)) { return; }
        session.Cancellation.Cancel();
        session.Source.Stop();
        session.Bitmap = null;
        session.Target.SetFrozenBackground(null);
        session.Target.SetBackgroundPending(false);
    }

    private void StopAll()
    {
        foreach (var id in _sessions.Keys.ToArray()) { StopSession(id); }
        _sweep.Stop();
        foreach (var scope in _excluded.Values) { scope.Dispose(); }
        _excluded.Clear();
    }

    public void Dispose()
    {
        if (_disposed) { return; }
        End();
        _disposed = true;
    }
}
