using System.IO;
using System.Windows;

namespace OverlaySpike.Wpf;

public partial class App : Application
{
    private OverlayManager? _overlays;
    private ToolbarWindow? _toolbar;
    private GlobalHotkey? _hotkey;
    private MemoryLogger? _memoryLogger;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            SpikeLog.Write($"[FATAL] {args.Exception}");
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            SpikeLog.Write($"[FATAL non-UI] {args.ExceptionObject}");
        };
        SpikeLog.Write("Spike starting.");

        foreach (var display in Interop.MonitorEnumerator.GetDisplays())
        {
            SpikeLog.Write($"[monitor] id={display.Id} bounds=({display.Bounds.Left},{display.Bounds.Top},{display.Bounds.Right},{display.Bounds.Bottom}) scale={display.Scale} primary={display.IsPrimary}");
        }

        _overlays = new OverlayManager();
        _overlays.Rebuild(OverlayApproach.A);

        var capture = new CaptureTester();
        _toolbar = new ToolbarWindow(_overlays, capture);
        _toolbar.Show();

        // Ctrl+Shift+<letter> hotkeys drive the whole spike from the keyboard (reliable), as an
        // alternative to the toolbar's buttons (mouse clicks are not accepted as verification proof,
        // Roadmap section 4 point 2). A is the real Spec 3.6 click-through toggle default.
        const uint ctrlShift = Interop.NativeMethods.MOD_CONTROL | Interop.NativeMethods.MOD_SHIFT;
        _hotkey = new GlobalHotkey();
        _hotkey.Register(ctrlShift, 0x41 /* A */, () => Dispatcher.Invoke(() =>
        {
            _overlays.ToggleClickThroughAll();
            SpikeLog.Write($"[hotkey] click-through toggled to {_overlays.IsClickThrough}");
        }));
        _hotkey.Register(ctrlShift, 0x53 /* S */, () => Dispatcher.Invoke(() =>
        {
            SelfCheck.LogBounds(_overlays);
            SelfCheck.LogClickThroughState(_overlays);
            SelfCheck.LogDotScreenCenters(_overlays);
        }));
        _hotkey.Register(ctrlShift, 0x42 /* B */, () => Dispatcher.Invoke(() =>
        {
            var next = _overlays.CurrentApproach == OverlayApproach.A ? OverlayApproach.B : OverlayApproach.A;
            _overlays.Rebuild(next);
            SpikeLog.Write($"[hotkey] switched to approach {next}");
        }));
        _hotkey.Register(ctrlShift, 0x43 /* C */, () => Dispatcher.Invoke(() =>
            capture.CaptureWithExclusion(_overlays.Overlays, useOpacityFallback: false)));
        _hotkey.Register(ctrlShift, 0x4F /* O */, () => Dispatcher.Invoke(() =>
            capture.CaptureWithExclusion(_overlays.Overlays, useOpacityFallback: true)));

        _memoryLogger = new MemoryLogger(Path.Combine(AppContext.BaseDirectory, "spike-logs", "memory.csv"));

        SelfCheck.LogBounds(_overlays);

        Exit += (_, _) =>
        {
            _hotkey?.Dispose();
            _memoryLogger?.Dispose();
            _overlays?.CloseAll();
        };
    }
}
