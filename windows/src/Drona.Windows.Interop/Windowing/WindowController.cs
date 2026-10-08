using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using static Drona.Windows.Interop.Windowing.NativeMethods;

namespace Drona.Windows.Interop.Windowing;

// Spec 5.4.3: overlay window styles, exact physical-pixel bounds, click-through toggling, and
// capture exclusion. All style changes go through GetWindowLongPtr/SetWindowLongPtr + SetWindowPos
// with SWP_FRAMECHANGED so the new extended style actually takes effect.
public sealed class WindowController : IWindowController
{
    public void Configure(nint hwnd, OverlayLayer layer)
    {
        var exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        exStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, (nint)exStyle);
        ReassertFrameChanged(hwnd);
    }

    public void SetBounds(nint hwnd, DisplayInfo display)
    {
        var bounds = display.Bounds;
        SetWindowPos(hwnd, HWND_TOPMOST, bounds.X, bounds.Y, bounds.Width, bounds.Height, SWP_NOACTIVATE);
    }

    // Scenario 2 finding: WS_EX_LAYERED can get silently stripped some time after creation, for
    // both the AllowsTransparency and DWM-glass approaches - re-assert both bits every time this is
    // called, not just once, and the caller (OverlayWindow) re-calls this periodically while on.
    // Do NOT call SetLayeredWindowAttributes(..., LWA_ALPHA) here: on an AllowsTransparency window
    // (Approach A, chosen in docs/DECISIONS.md), WPF already manages per-pixel alpha itself: forcing
    // a constant-alpha blend mode instead makes the whole window opaque, blacking out the monitor.
    public void SetClickThrough(nint hwnd, bool enabled)
    {
        var exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        if (enabled)
        {
            exStyle |= WS_EX_TRANSPARENT | WS_EX_LAYERED;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, (nint)exStyle);
        }
        else
        {
            exStyle &= ~WS_EX_TRANSPARENT;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, (nint)exStyle);
        }

        ReassertFrameChanged(hwnd);
    }

    public void SetActivatable(nint hwnd, bool activatable)
    {
        var exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        exStyle = activatable ? exStyle & ~WS_EX_NOACTIVATE : exStyle | WS_EX_NOACTIVATE;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, (nint)exStyle);
        ReassertFrameChanged(hwnd);

        if (activatable)
        {
            SetForegroundWindow(hwnd);
        }
    }

    public void BringToFront(nint hwnd, OverlayLayer layer) =>
        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

    public IDisposable ExcludeFromCapture(nint hwnd)
    {
        SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE);
        return new CaptureExclusionScope(hwnd);
    }

    public nint GetForegroundWindow() => NativeMethods.GetForegroundWindow();

    public void RestoreForegroundWindow(nint hwnd)
    {
        if (hwnd != nint.Zero)
        {
            SetForegroundWindow(hwnd);
        }
    }

    private static void ReassertFrameChanged(nint hwnd) =>
        SetWindowPos(hwnd, nint.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);

    private sealed class CaptureExclusionScope(nint hwnd) : IDisposable
    {
        public void Dispose() => SetWindowDisplayAffinity(hwnd, WDA_NONE);
    }
}
