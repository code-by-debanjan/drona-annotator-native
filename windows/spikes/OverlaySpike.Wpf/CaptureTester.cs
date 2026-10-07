using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using OverlaySpike.Wpf.Interop;

namespace OverlaySpike.Wpf;

// Roadmap Scenario 2 step 11: screen-share capture-exclusion test, done now rather than in
// Scenario 24. GDI is enough for the spike; DXGI Desktop Duplication is the real implementation.
public sealed class CaptureTester
{
    private readonly string _outputDirectory = Path.Combine(AppContext.BaseDirectory, "spike-logs", "captures");

    public CaptureTester()
    {
        Directory.CreateDirectory(_outputDirectory);
    }

    public string CaptureWithExclusion(IReadOnlyList<ISpikeOverlayWindow> overlays, bool useOpacityFallback)
    {
        var restoreOpacity = new List<(Window Window, double Opacity)>();

        foreach (var overlay in overlays)
        {
            if (useOpacityFallback)
            {
                if (overlay is Window window)
                {
                    restoreOpacity.Add((window, window.Opacity));
                    window.Opacity = 0;
                }
            }
            else
            {
                NativeMethods.SetWindowDisplayAffinity(overlay.Handle, NativeMethods.WDA_EXCLUDEFROMCAPTURE);
            }
        }

        // Give the compositor a frame to apply the exclusion/opacity change before capturing.
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Render);
        Thread.Sleep(50);

        var primary = MonitorEnumerator.GetDisplays().First(d => d.IsPrimary);
        var bounds = primary.Bounds;
        var width = bounds.Right - bounds.Left;
        var height = bounds.Bottom - bounds.Top;

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, new System.Drawing.Size(width, height), CopyPixelOperation.SourceCopy);
        }

        foreach (var overlay in overlays)
        {
            if (useOpacityFallback)
            {
                if (overlay is Window window)
                {
                    window.Opacity = restoreOpacity.First(x => x.Window == window).Opacity;
                }
            }
            else
            {
                NativeMethods.SetWindowDisplayAffinity(overlay.Handle, NativeMethods.WDA_NONE);
            }
        }

        var fileName = $"capture_{(useOpacityFallback ? "opacity" : "affinity")}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
        var path = Path.Combine(_outputDirectory, fileName);
        bitmap.Save(path, ImageFormat.Png);
        SpikeLog.Write($"[capture] mode={(useOpacityFallback ? "opacity-0" : "WDA_EXCLUDEFROMCAPTURE")} saved={path}");
        return path;
    }
}
