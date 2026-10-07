using Drona.Core.Domain.Displays;

namespace Drona.Core.Abstractions;

public interface IDisplayService
{
    IReadOnlyList<DisplayInfo> GetDisplays();

    event EventHandler? DisplaysChanged;
}
