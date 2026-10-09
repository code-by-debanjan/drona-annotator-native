using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Displays;
using Drona.Windows.Interop.Capture;
using Drona.Wpf.Toolbar;

namespace Drona.Wpf.Overlay;

public sealed class CaptureWindowScope : IAsyncDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly ToolbarGate _gate;
    private readonly ToolController _tool;
    private readonly bool _inputWasSuspended;
    private readonly bool _ownsGate;
    private readonly bool _suspendInput;
    private readonly Func<Window, bool>? _restoreHidden;
    private readonly List<(Window Window, double Opacity)> _transparent = [];
    private readonly List<Window> _hidden = [];
    private readonly List<IDisposable> _affinities = [];
    private bool _disposed;

    private CaptureWindowScope(Dispatcher dispatcher, ToolbarGate gate, ToolController tool,
        bool suspendInput, Func<Window, bool>? restoreHidden)
    {
        _dispatcher = dispatcher;
        _gate = gate;
        _tool = tool;
        _suspendInput = suspendInput;
        _restoreHidden = restoreHidden;
        _inputWasSuspended = tool.IsInputSuspended;
        _ownsGate = suspendInput && !gate.IsLocked;
        if (_ownsGate) { gate.Lock(); }
        if (suspendInput) { tool.IsInputSuspended = true; }
    }

    public static async Task<IAsyncDisposable> PrepareAsync(Dispatcher dispatcher, IReadOnlyList<Window> windows,
        IReadOnlyDictionary<Window, bool> markedOverlays, ToolbarGate gate, ToolController tool, CancellationToken cancellationToken,
        Func<nint, IDisposable?>? exclude = null, Action? flush = null,
        bool suspendInput = true, Func<Window, bool>? restoreHidden = null)
    {
        CaptureWindowScope? scope = null;
        try
        {
            await dispatcher.InvokeAsync(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                scope = new CaptureWindowScope(dispatcher, gate, tool, suspendInput, restoreHidden);
                foreach (var window in windows.Where(window => window.IsVisible))
                {
                    if (markedOverlays.TryGetValue(window, out var marked))
                    {
                        if (!marked) { continue; }
                        var affinity = (exclude ?? CaptureExclusion.TryApply)(new WindowInteropHelper(window).Handle);
                        if (affinity is not null) { scope._affinities.Add(affinity); }
                        else
                        {
                            scope._transparent.Add((window, window.Opacity));
                            window.Opacity = 0;
                        }
                    }
                    else
                    {
                        scope._hidden.Add(window);
                        window.Hide();
                    }
                }
            }, DispatcherPriority.Normal, cancellationToken);
            await dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render, cancellationToken);
            await Task.Run(flush ?? CaptureExclusion.FlushCompositor, cancellationToken).ConfigureAwait(false);
            return scope!;
        }
        catch
        {
            if (scope is not null) { await scope.DisposeAsync(); }
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) { return; }
        _disposed = true;
        await _dispatcher.InvokeAsync(() =>
        {
            try
            {
                foreach (var affinity in _affinities.AsEnumerable().Reverse()) { affinity.Dispose(); }
                foreach (var (window, opacity) in _transparent) { window.Opacity = opacity; }
                foreach (var window in _hidden)
                {
                    if (_restoreHidden?.Invoke(window) != false) { window.Show(); }
                }
            }
            finally
            {
                if (_suspendInput) { _tool.IsInputSuspended = _inputWasSuspended; }
                if (_ownsGate) { _gate.Unlock(); }
            }
        });
    }
}