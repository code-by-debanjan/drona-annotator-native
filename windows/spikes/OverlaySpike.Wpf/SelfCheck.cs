using OverlaySpike.Wpf.Interop;

namespace OverlaySpike.Wpf;

// Diagnostic evidence only - supplements, never replaces, the required hands-on record
// (Roadmap section 4, point 2).
internal static class SelfCheck
{
    public static void LogBounds(OverlayManager manager)
    {
        foreach (var overlay in manager.Overlays)
        {
            NativeMethods.GetWindowRect(overlay.Handle, out var actual);
            var expected = overlay.Display.Bounds;
            var matches = actual.Left == expected.Left && actual.Top == expected.Top
                       && actual.Right == expected.Right && actual.Bottom == expected.Bottom;
            SpikeLog.Write(
                $"[bounds] display={overlay.Display.Id} " +
                $"expected=({expected.Left},{expected.Top},{expected.Right},{expected.Bottom}) " +
                $"actual=({actual.Left},{actual.Top},{actual.Right},{actual.Bottom}) match={matches}");
        }
    }

    public static void LogClickThroughState(OverlayManager manager)
    {
        foreach (var overlay in manager.Overlays)
        {
            var exStyle = NativeMethods.GetWindowLongPtr(overlay.Handle, NativeMethods.GWL_EXSTYLE);
            var transparent = (exStyle.ToInt64() & NativeMethods.WS_EX_TRANSPARENT) != 0;
            SpikeLog.Write($"[clickthrough] display={overlay.Display.Id} WS_EX_TRANSPARENT={transparent}");
        }
    }

    public static void LogDotScreenCenters(OverlayManager manager)
    {
        foreach (var overlay in manager.Overlays)
        {
            var center = overlay.GetDotScreenCenter();
            SpikeLog.Write($"[dot] display={overlay.Display.Id} screenCenter=({center.X:F0},{center.Y:F0})");
        }
    }

    public static void LogHitTest(int screenX, int screenY)
    {
        var hwnd = NativeMethods.WindowFromPoint(new NativeMethods.POINT { X = screenX, Y = screenY });
        SpikeLog.Write($"[hittest] point=({screenX},{screenY}) WindowFromPoint hwnd={hwnd}");
    }
}
