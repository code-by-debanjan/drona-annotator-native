using System.Windows.Interop;
using Drona.Windows.Interop.Native;

namespace Drona.Wpf.Composition;

// Spec 5.4: a hidden message-only window (HWND_MESSAGE) for hotkeys and display-change messages.
// Reused by later scenarios (hotkeys, settings-change) rather than one window per concern.
public sealed class MessageWindow : IWindowMessageSource, IDisposable
{
    private static readonly nint HwndMessage = new(-3);

    private readonly HwndSource _source;

    public MessageWindow()
    {
        var parameters = new HwndSourceParameters("DronaMessageWindow")
        {
            ParentWindow = HwndMessage,
            Width = 0,
            Height = 0,
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public event Func<int, nint, nint, bool>? Message;

    public nint Handle => _source.Handle;

    public void Dispose() => _source.Dispose();

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        handled = Message?.Invoke(msg, wParam, lParam) ?? false;
        return nint.Zero;
    }
}
