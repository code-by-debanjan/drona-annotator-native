using System.Runtime.InteropServices;
using Drona.Windows.Interop.Displays;
using Xunit;

namespace Drona.Windows.Interop.Tests.Displays;

// Exercises the REAL Win32/DisplayConfig P/Invoke (not a fake) - struct layout mistakes in
// Win32DisplayNativeApi would show up here as exceptions, empty results, or garbage strings rather
// than compiling fine but silently misbehaving.
public class Win32DisplayNativeApiTests
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(nint value);

    // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2. The shipped app declares this in app.manifest;
    // without it here, GetDpiForMonitor and monitor rects come back virtualized/scaled to the
    // primary monitor's DPI for every monitor (confirmed live on this machine: scale read back as
    // 1.0/1.0/1.0 and DISPLAY1's bounds as 1280x720 instead of its real 1920x1080 @150% without
    // this call, vs. the correct 1.5/1.25/1.0 and 1920x1080 physical bounds with it).
    static Win32DisplayNativeApiTests() => SetProcessDpiAwarenessContext(new nint(-4));

    [Fact]
    public void EnumerateMonitors_returns_at_least_the_one_monitor_every_machine_has()
    {
        var monitors = new Win32DisplayNativeApi().EnumerateMonitors();

        Assert.NotEmpty(monitors);
        Assert.Contains(monitors, m => m.IsPrimary);
        foreach (var monitor in monitors)
        {
            Assert.True(monitor.Bounds.Width > 0, $"{monitor.GdiDeviceName} has non-positive width");
            Assert.True(monitor.Bounds.Height > 0, $"{monitor.GdiDeviceName} has non-positive height");
            Assert.True(monitor.Scale > 0, $"{monitor.GdiDeviceName} has non-positive scale");
            Assert.False(string.IsNullOrEmpty(monitor.GdiDeviceName));
        }
    }

    [Fact]
    public void QueryDisplayPaths_does_not_throw_and_resolves_known_monitors_when_available()
    {
        var api = new Win32DisplayNativeApi();

        var paths = api.QueryDisplayPaths();
        var monitors = api.EnumerateMonitors();

        // Not every CI image exposes display-config paths (e.g. a headless/remote session), so this
        // only asserts the call is safe, not that it is non-empty. On a real multi-monitor desktop
        // (this dev machine has 3), every monitor's GDI name resolves to a non-empty stable id.
        foreach (var path in paths)
        {
            Assert.False(string.IsNullOrEmpty(path.StableId));
        }

        if (paths.Count > 0)
        {
            Assert.True(
                monitors.Any(m => paths.Any(p => p.SourceGdiDeviceName == m.GdiDeviceName)),
                "Expected at least one monitor's GDI name to match a display-config path's source name.");
        }
    }
}
