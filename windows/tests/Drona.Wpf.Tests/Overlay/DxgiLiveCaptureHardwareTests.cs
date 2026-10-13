using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Windows.Interop.Capture;
using Drona.Windows.Interop.Displays;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Xunit;
using Xunit.Abstractions;

namespace Drona.Wpf.Tests.Overlay;

// Roadmap Scenario 35 spike measurements for candidate A. Needs an interactive desktop, so it only runs when
// DRONA_CAPTURE_HARDWARE_TESTS=1.
public class DxgiLiveCaptureHardwareTests(ITestOutputHelper output)
{
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(nint value);
    [DllImport("user32.dll")] private static extern nint SetThreadDpiAwarenessContext(nint value);

    static DxgiLiveCaptureHardwareTests() => SetProcessDpiAwarenessContext(new nint(-4));

    private sealed record Run(int Frames, int FramesWithWindow, double FramesPerSecond, int LargestChangedPixels, double CpuPercent, int SeedWithWindow);

    private static bool IsMagenta(byte[] pixels, int stride, int x, int y)
    {
        var offset = y * stride + x * 4;
        return pixels[offset] is > 150 and < 205 && pixels[offset + 1] < 65 && pixels[offset + 2] is > 190 and < 245;
    }

    private static async Task<Run> Measure(DisplayInfo display, Point center, TimeSpan duration)
    {
        var source = new DxgiLiveCapture();
        var frames = 0;
        var withWindow = 0;
        var seedWithWindow = -1;
        var largest = 0;
        source.FrameReady += (_, frame) =>
        {
            var seed = Interlocked.Increment(ref frames) == 1;
            var shown = IsMagenta(frame.Pixels, frame.Stride, (int)center.X - display.Bounds.X, (int)center.Y - display.Bounds.Y);
            if (seed) { seedWithWindow = shown ? 1 : 0; }
            if (shown) { Interlocked.Increment(ref withWindow); }
            largest = Math.Max(largest, frame.Changed.Width * frame.Changed.Height);
        };
        var process = Process.GetCurrentProcess();
        var cpuBefore = process.TotalProcessorTime;
        var clock = Stopwatch.StartNew();
        await source.StartAsync(display, CancellationToken.None);
        var startedAt = clock.Elapsed;
        await Task.Delay(duration);
        source.Stop();
        process.Refresh();
        var elapsed = clock.Elapsed;
        var cpu = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds / (elapsed.TotalMilliseconds * Environment.ProcessorCount) * 100;
        return new Run(frames, withWindow, (frames - 1) / (elapsed - startedAt).TotalSeconds, largest, cpu, seedWithWindow);
    }

    private sealed class Controller : IWindowController
    {
        public void Configure(nint hwnd, OverlayLayer layer) { }
        public void SetBounds(nint hwnd, DisplayInfo display) { }
        public void SetClickThrough(nint hwnd, bool enabled) { }
        public void SetActivatable(nint hwnd, bool activatable) { }
        public void BringToFront(nint hwnd, OverlayLayer layer) { }
        public IDisposable ExcludeFromCapture(nint hwnd) => throw new NotSupportedException();
        public nint GetForegroundWindow() => nint.Zero;
        public void RestoreForegroundWindow(nint hwnd) { }
    }

    private sealed class Log : IDiagnosticLog
    {
        public void Info(string category, string message) { }
        public void Warn(string category, string message) { }
        public void Error(string category, string message, Exception? exception = null) { }
    }

    [DllImport("user32.dll")] private static extern bool GetWindowDisplayAffinity(nint hwnd, out uint affinity);

    // contract: C-LIVE-2
    [WpfFact]
    public async Task Live_service_mirrors_the_screen_into_a_real_overlay_that_is_excluded_from_capture_until_drawing_ends()
    {
        if (Environment.GetEnvironmentVariable("DRONA_CAPTURE_HARDWARE_TESTS") != "1")
        {
            output.WriteLine("Live mirror measurements require DRONA_CAPTURE_HARDWARE_TESTS=1 on an interactive desktop.");
            return;
        }
        SetThreadDpiAwarenessContext(new nint(-4));
        var monitor = new Win32DisplayNativeApi().EnumerateMonitors().First(candidate => candidate.IsPrimary);
        var display = new DisplayInfo("live", "Display 1", monitor.Bounds, monitor.Scale, true);
        var tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Drona.Core.Domain.Style.Swatches.All[0], 1, 4, 24));
        var overlay = (OverlayWindow)new OverlayWindowFactory(new DisplayCanvasStore(), new UndoCoordinator(), tool, new Controller()).Create(display);
        try
        {
            overlay.Show();
            var handle = new WindowInteropHelper(overlay).Handle;
            using var service = new LiveBackgroundService(Dispatcher.CurrentDispatcher, () => [overlay], () => new DxgiLiveCapture(),
                () => [handle], new Log());

            service.Begin();
            for (var attempt = 0; attempt < 100 && !overlay.HasFrozenBackground; attempt++) { await Task.Delay(50); }

            Assert.True(overlay.HasFrozenBackground, "No live picture reached the overlay.");
            Assert.True(GetWindowDisplayAffinity(handle, out var during));
            Assert.Equal(0x11u, during);

            service.End();

            Assert.False(overlay.HasFrozenBackground);
            Assert.True(GetWindowDisplayAffinity(handle, out var after));
            Assert.Equal(0u, after);
            output.WriteLine("Overlay showed a live picture, was excluded during the feed and restored afterwards.");
        }
        finally { overlay.Close(); }
    }

    [WpfFact]
    public async Task Live_mirror_follows_the_desktop_at_no_more_than_30_fps_and_never_shows_an_excluded_window()
    {
        if (Environment.GetEnvironmentVariable("DRONA_CAPTURE_HARDWARE_TESTS") != "1")
        {
            output.WriteLine("Live mirror measurements require DRONA_CAPTURE_HARDWARE_TESTS=1 on an interactive desktop.");
            return;
        }
        SetThreadDpiAwarenessContext(new nint(-4));
        var window = new Window
        {
            Width = 120, Height = 120, Left = 100, Top = 100, WindowStyle = WindowStyle.None, AllowsTransparency = true,
            Background = new SolidColorBrush(Color.FromRgb(220, 30, 180)), ShowInTaskbar = false, Topmost = true, ShowActivated = false,
        };
        var animation = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        var tick = 0;
        animation.Tick += (_, _) => window.Left = 100 + (++tick % 2);
        try
        {
            var monitor = new Win32DisplayNativeApi().EnumerateMonitors().First(candidate => candidate.IsPrimary);
            var display = new DisplayInfo("live", "Display 1", monitor.Bounds, monitor.Scale, true);
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            CaptureExclusion.FlushCompositor();
            animation.Start();
            var center = window.PointToScreen(new Point(60, 60));

            var visible = await Measure(display, center, TimeSpan.FromSeconds(3));
            output.WriteLine($"Mirror of a visible animated window: {visible}");
            Assert.True(visible.Frames >= 10, "Too few live frames arrived.");
            Assert.InRange(visible.FramesPerSecond, 1, 31);
            Assert.Equal(1, visible.SeedWithWindow);
            Assert.True(visible.FramesWithWindow >= visible.Frames - 1);

            var affinity = CaptureExclusion.TryApply(new WindowInteropHelper(window).Handle);
            output.WriteLine($"Capture exclusion supported={affinity is not null}");
            Assert.NotNull(affinity);
            using (affinity)
            {
                CaptureExclusion.FlushCompositor();
                var excluded = await Measure(display, center, TimeSpan.FromSeconds(2));
                output.WriteLine($"Mirror with the window excluded: {excluded}");
                Assert.Equal(0, excluded.SeedWithWindow);
                Assert.Equal(0, excluded.FramesWithWindow);
            }
        }
        finally
        {
            animation.Stop();
            window.Close();
        }
    }
}
