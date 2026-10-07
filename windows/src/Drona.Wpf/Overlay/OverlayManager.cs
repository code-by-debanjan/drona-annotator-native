using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;

namespace Drona.Wpf.Overlay;

// Roadmap Scenario 8: one overlay per connected display, reconciled whenever the display list
// changes (app start, hot-plug, or a SetBounds-only re-fit after DisplaysChanged).
public sealed class OverlayManager(IOverlayWindowFactory factory, IWindowController controller)
{
    private readonly Dictionary<string, IOverlayWindow> _windows = [];

    public IReadOnlyDictionary<string, IOverlayWindow> Windows => _windows;

    public void Reconcile(IReadOnlyList<DisplayInfo> displays)
    {
        var wanted = displays.ToDictionary(display => display.Id);
        foreach (var id in _windows.Keys.Where(id => !wanted.ContainsKey(id)).ToList())
        {
            _windows[id].Close(); // marks stay in DisplayCanvasStore
            _windows.Remove(id);
        }

        foreach (var display in displays)
        {
            if (!_windows.TryGetValue(display.Id, out var window))
            {
                window = factory.Create(display);
                _windows[display.Id] = window;
                window.Show();
            }

            controller.Configure(window.Hwnd, OverlayLayer.Overlay);
            window.UpdateDisplay(display);
        }

        BringAllToFront();
    }

    private void BringAllToFront()
    {
        foreach (var window in _windows.Values)
        {
            controller.BringToFront(window.Hwnd, OverlayLayer.Overlay);
        }
    }
}
