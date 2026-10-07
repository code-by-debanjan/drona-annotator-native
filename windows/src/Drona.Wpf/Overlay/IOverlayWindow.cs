using Drona.Core.Domain.Displays;

namespace Drona.Wpf.Overlay;

public interface IOverlayWindow
{
    nint Hwnd { get; }

    void Show();

    void Close();

    void UpdateDisplay(DisplayInfo display);
}
