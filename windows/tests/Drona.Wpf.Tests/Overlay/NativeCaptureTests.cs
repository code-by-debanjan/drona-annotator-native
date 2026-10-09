using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Drona.Core.Domain.Displays;
using Drona.Windows.Interop.Capture;
using Drona.Windows.Interop.Displays;
using Xunit;
using Xunit.Abstractions;

namespace Drona.Wpf.Tests.Overlay;

public class NativeCaptureTests(ITestOutputHelper output)
{
    [WpfFact]
    public async Task Native_backends_and_affinity_are_verified_when_live_capture_is_requested()
    {
        if (Environment.GetEnvironmentVariable("DRONA_CAPTURE_HARDWARE_TESTS") != "1")
        {
            output.WriteLine("Live capture verification requires DRONA_CAPTURE_HARDWARE_TESTS=1 on an interactive desktop.");
            return;
        }
        var previousDpi = SetThreadDpiAwarenessContext(new nint(-4));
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
            var api = new Win32DisplayNativeApi();
            var monitor = api.EnumerateMonitors().First(candidate => candidate.IsPrimary);
            var display = new DisplayInfo("live", "Display 1", monitor.Bounds, monitor.Scale, true);
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            CaptureExclusion.FlushCompositor();
            animation.Start();
            var center = window.PointToScreen(new Point(60, 60));
            foreach (var backend in new IDisplayCapture[] { new GdiCapture(), new DxgiDesktopDuplicationCapture() })
            {
                var watch = Stopwatch.StartNew();
                try
                {
                    var image = await Task.Run(() =>
                    {
                        var oldDpi = SetThreadDpiAwarenessContext(new nint(-4));
                        try { return backend.Capture(display, CancellationToken.None); }
                        finally { SetThreadDpiAwarenessContext(oldDpi); }
                    });
                    watch.Stop();
                    image.Validate();
                    output.WriteLine($"{backend.GetType().Name}: {image.Width}x{image.Height}, scale={image.Scale}, time={watch.ElapsedMilliseconds}ms");
                    var offset = ((int)center.Y - display.Bounds.Y) * image.Stride + ((int)center.X - display.Bounds.X) * 4;
                    Assert.InRange(image.Bgra[offset], 150, 205);
                    Assert.InRange(image.Bgra[offset + 1], 0, 65);
                    Assert.InRange(image.Bgra[offset + 2], 190, 245);
                    Assert.Equal(255, image.Bgra[offset + 3]);
                    var repeated = new List<long>();
                    for (var sample = 0; sample < 3; sample++)
                    {
                        var repeatWatch = Stopwatch.StartNew();
                        await Task.Run(() =>
                        {
                            var oldDpi = SetThreadDpiAwarenessContext(new nint(-4));
                            try { return backend.Capture(display, CancellationToken.None); }
                            finally { SetThreadDpiAwarenessContext(oldDpi); }
                        });
                        repeated.Add(repeatWatch.ElapsedMilliseconds);
                    }
                    output.WriteLine($"{backend.GetType().Name} repeat timings: {string.Join(", ", repeated)}ms");
                }
                catch (ScreenCaptureException exception)
                {
                    output.WriteLine($"{backend.GetType().Name} requires fallback: {exception.Failure}; {exception.Message}");
                    Assert.False(Environment.GetEnvironmentVariable("DRONA_REQUIRE_DXGI") == "1" && backend is DxgiDesktopDuplicationCapture,
                        "DXGI verification requested, but desktop duplication fell back.");
                }
            }
            animation.Stop();
            var affinity = CaptureExclusion.TryApply(new WindowInteropHelper(window).Handle);
            output.WriteLine($"Capture affinity supported={affinity is not null}");
            if (affinity is not null)
            {
                using (affinity)
                {
                    CaptureExclusion.FlushCompositor();
                    var image = new GdiCapture().Capture(display, CancellationToken.None);
                    var offset = ((int)center.Y - display.Bounds.Y) * image.Stride + ((int)center.X - display.Bounds.X) * 4;
                    Assert.False(image.Bgra[offset] > 150 && image.Bgra[offset + 2] > 190 && image.Bgra[offset + 1] < 65,
                        "The controlled test window was still present despite capture exclusion.");
                }
            }
        }
        finally
        {
            animation.Stop();
            window.Close();
            SetThreadDpiAwarenessContext(previousDpi);
        }
    }

    [DllImport("user32.dll")] private static extern nint SetThreadDpiAwarenessContext(nint context);
}