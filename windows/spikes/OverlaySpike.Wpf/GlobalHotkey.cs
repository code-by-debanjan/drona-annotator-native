using System.Windows.Interop;
using OverlaySpike.Wpf.Interop;

namespace OverlaySpike.Wpf;

// First draft of the real global-hotkey service built in Scenario 14 (Spec 5.4.5).
// Supports several hotkeys on one hidden message-only window, so the whole spike can be driven
// from the keyboard (reliable) rather than synthetic mouse clicks (unreliable in this environment).
internal sealed class GlobalHotkey : IDisposable
{
    private readonly HwndSource _source;
    private readonly Dictionary<int, Action> _actions = [];
    private int _nextId = 1;

    public GlobalHotkey()
    {
        var parameters = new HwndSourceParameters("OverlaySpikeMessageWindow")
        {
            ParentWindow = NativeMethods.HWND_MESSAGE,
            Width = 0,
            Height = 0,
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public void Register(uint modifiers, uint virtualKey, Action action)
    {
        var id = _nextId++;
        if (!NativeMethods.RegisterHotKey(_source.Handle, id, modifiers | NativeMethods.MOD_NOREPEAT, virtualKey))
        {
            throw new InvalidOperationException($"Could not register spike hotkey id={id}. Another app may already be using it.");
        }

        _actions[id] = action;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && _actions.TryGetValue(wParam.ToInt32(), out var action))
        {
            action();
            handled = true;
        }

        return nint.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _actions.Keys)
        {
            NativeMethods.UnregisterHotKey(_source.Handle, id);
        }

        _source.Dispose();
    }
}
