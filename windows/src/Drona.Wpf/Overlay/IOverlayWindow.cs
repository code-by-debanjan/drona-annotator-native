using Drona.Core.Domain.Displays;

namespace Drona.Wpf.Overlay;

public interface IOverlayWindow
{
    nint Hwnd { get; }

    void Show();

    void Close();

    void UpdateDisplay(DisplayInfo display);

    // Roadmap Scenario 12 (OVL-2): lets ModeEffects drive click-through on every overlay without
    // downcasting to the concrete OverlayWindow type.
    void SetClickThrough(bool enabled);
}
