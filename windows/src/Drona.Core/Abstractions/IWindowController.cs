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
}
