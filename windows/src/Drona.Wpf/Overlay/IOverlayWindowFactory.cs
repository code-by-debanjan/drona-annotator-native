using Drona.Core.Domain.Displays;

namespace Drona.Wpf.Overlay;

public interface IOverlayWindowFactory
{
    IOverlayWindow Create(DisplayInfo display);
}
