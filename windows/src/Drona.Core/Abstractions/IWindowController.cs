using Drona.Core.Domain.Displays;

namespace Drona.Core.Abstractions;

public interface IWindowController
{
    void Configure(nint hwnd, OverlayLayer layer);

    void SetBounds(nint hwnd, DisplayInfo display);

    void SetClickThrough(nint hwnd, bool enabled);

    void SetActivatable(nint hwnd, bool activatable);

    void BringToFront(nint hwnd, OverlayLayer layer);

    IDisposable ExcludeFromCapture(nint hwnd);

    // Spec 3.1/Roadmap Scenario 12: captures/restores whichever window had focus before a text
    // edit made an overlay temporarily activatable.
    nint GetForegroundWindow();

    void RestoreForegroundWindow(nint hwnd);
}
