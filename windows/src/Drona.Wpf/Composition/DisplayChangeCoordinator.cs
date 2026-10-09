using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;

namespace Drona.Wpf.Composition;

public sealed class DisplayChangeCoordinator : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly IDisplayService _displays;
    private readonly Func<bool> _defer;
    private readonly Action<IReadOnlyList<DisplayInfo>> _reconcile;
    private int _queued;
    private volatile bool _disposed;

    public DisplayChangeCoordinator(Dispatcher dispatcher, IDisplayService displays, Func<bool> defer,
        Action<IReadOnlyList<DisplayInfo>> reconcile)
    {
        _dispatcher = dispatcher;
        _displays = displays;
        _defer = defer;
        _reconcile = reconcile;
        displays.DisplaysChanged += OnDisplaysChanged;
    }

    public void RequestReconcile()
    {
        if (_disposed || _dispatcher.HasShutdownStarted || Interlocked.Exchange(ref _queued, 1) != 0) { return; }
        _dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() =>
        {
            Interlocked.Exchange(ref _queued, 0);
            if (_disposed || _defer()) { return; }
            _reconcile(_displays.GetDisplays());
        }));
    }

    private void OnDisplaysChanged(object? sender, EventArgs e) => RequestReconcile();

    public void Dispose()
    {
        _disposed = true;
        _displays.DisplaysChanged -= OnDisplaysChanged;
    }
}