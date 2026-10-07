using System.Windows;
using System.Windows.Interop;
using OverlaySpike.Wpf.Interop;

namespace OverlaySpike.Wpf;

public partial class ToolbarWindow : Window
{
    private readonly OverlayManager _overlays;
    private readonly CaptureTester _capture;

    public ToolbarWindow(OverlayManager overlays, CaptureTester capture)
    {
        InitializeComponent();
        _overlays = overlays;
        _capture = capture;
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var exStyle = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE);
        exStyle |= (nint)(NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST);
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, exStyle);
    }

    private void OnToggleClickThrough(object sender, RoutedEventArgs e)
    {
        _overlays.ToggleClickThroughAll();
        StatusText.Text = $"Click-through: {_overlays.IsClickThrough}";
        SpikeLog.Write($"[toolbar] click-through toggled to {_overlays.IsClickThrough}");
    }

    private void OnSwitchApproach(object sender, RoutedEventArgs e)
    {
        var next = _overlays.CurrentApproach == OverlayApproach.A ? OverlayApproach.B : OverlayApproach.A;
        _overlays.Rebuild(next);
        SwitchApproachButton.Content = next == OverlayApproach.A ? "Switch to approach B" : "Switch to approach A";
        StatusText.Text = $"Active approach: {next}";
        SpikeLog.Write($"[toolbar] switched to approach {next}");
    }

    private void OnCaptureExclusion(object sender, RoutedEventArgs e)
    {
        var path = _capture.CaptureWithExclusion(_overlays.Overlays, useOpacityFallback: false);
        StatusText.Text = $"Saved: {path}";
    }

    private void OnCaptureOpacityFallback(object sender, RoutedEventArgs e)
    {
        var path = _capture.CaptureWithExclusion(_overlays.Overlays, useOpacityFallback: true);
        StatusText.Text = $"Saved: {path}";
    }

    private void OnSelfCheck(object sender, RoutedEventArgs e)
    {
        SelfCheck.LogBounds(_overlays);
        SelfCheck.LogClickThroughState(_overlays);
        StatusText.Text = "Self-check logged to spike-logs/overlay-spike.log";
    }
}
