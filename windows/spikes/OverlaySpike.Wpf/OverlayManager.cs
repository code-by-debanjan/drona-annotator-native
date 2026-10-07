using System.Windows;
using OverlaySpike.Wpf.Interop;

namespace OverlaySpike.Wpf;

public enum OverlayApproach { A, B }

// Owns one overlay window per monitor and can tear down/recreate them with the other rendering
// approach, so a human can A/B-compare without restarting the app (Roadmap Scenario 2 step 5).
public sealed class OverlayManager
{
    private readonly List<(Window Window, ISpikeOverlayWindow Overlay)> _overlays = [];

    public OverlayApproach CurrentApproach { get; private set; } = OverlayApproach.A;
    public bool IsClickThrough { get; private set; }

    public IReadOnlyList<ISpikeOverlayWindow> Overlays => _overlays.ConvertAll(x => x.Overlay);

    public void Rebuild(OverlayApproach approach)
    {
        CloseAll();
        CurrentApproach = approach;

        foreach (var display in MonitorEnumerator.GetDisplays())
        {
            Window window = approach == OverlayApproach.A ? new OverlayWindowA(display) : new OverlayWindowB(display);
            window.Show();
            _overlays.Add((window, (ISpikeOverlayWindow)window));
        }

        if (IsClickThrough)
        {
            SetClickThroughAll(true);
        }
    }

    public void SetClickThroughAll(bool enabled)
    {
        IsClickThrough = enabled;
        foreach (var (_, overlay) in _overlays)
        {
            overlay.SetClickThrough(enabled);
        }
    }

    public void ToggleClickThroughAll() => SetClickThroughAll(!IsClickThrough);

    public void CloseAll()
    {
        foreach (var (window, _) in _overlays)
        {
            window.Close();
        }

        _overlays.Clear();
    }
}
