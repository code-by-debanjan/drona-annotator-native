using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Drona.Windows.Interop.Capture;

public static class CaptureExclusion
{
    public static IDisposable? TryApply(nint window)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) || window == 0 || !GetWindowDisplayAffinity(window, out var previous)) { return null; }
        if (!SetWindowDisplayAffinity(window, 0x11)) { return null; }
        if (!GetWindowDisplayAffinity(window, out var applied) || applied != 0x11)
        {
            SetWindowDisplayAffinity(window, previous);
            return null;
        }
        return new Scope(window, previous);
    }

    public static void FlushCompositor()
    {
        var result = DwmFlush();
        if (result < 0) { throw new Win32Exception(result, "The desktop compositor could not synchronize capture."); }
    }

    private sealed class Scope(nint window, uint previous) : IDisposable
    {
        private bool _disposed;
        public void Dispose()
        {
            if (_disposed) { return; }
            _disposed = true;
            SetWindowDisplayAffinity(window, previous);
        }
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowDisplayAffinity(nint hwnd, out uint affinity);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowDisplayAffinity(nint hwnd, uint affinity);
    [DllImport("dwmapi.dll")] private static extern int DwmFlush();
}