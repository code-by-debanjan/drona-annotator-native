using static Drona.Windows.Interop.Windowing.NativeMethods;

namespace Drona.Windows.Interop.Windowing;

// Spec 5.4.3: the taskbar and Start menu are also topmost and can climb above the overlay.
// SetWinEventHook(EVENT_SYSTEM_FOREGROUND) re-asserts z-order on every foreground change, plus a
// slow safety timer as a backstop.
public sealed class TopmostWatcher : IDisposable
{
    private readonly WinEventDelegate _callback; // kept alive in a field so the GC does not free it
    private readonly nint _hook;
    private readonly System.Timers.Timer _safetyTimer;

    public TopmostWatcher(Action reassertOrder, double safetyIntervalMilliseconds = 5000)
    {
        _callback = (_, _, _, _, _, _, _) => reassertOrder();
        _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, nint.Zero, _callback, 0, 0, WINEVENT_OUTOFCONTEXT);

        _safetyTimer = new System.Timers.Timer(safetyIntervalMilliseconds);
        _safetyTimer.Elapsed += (_, _) => reassertOrder();
        _safetyTimer.Start();
    }

    public bool IsHooked => _hook != nint.Zero;

    public void Dispose()
    {
        if (_hook != nint.Zero)
        {
            UnhookWinEvent(_hook);
        }

        _safetyTimer.Stop();
        _safetyTimer.Dispose();
    }
}
