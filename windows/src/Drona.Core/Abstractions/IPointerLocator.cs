namespace Drona.Core.Abstractions;

public interface IPointerLocator
{
    // The stable id of the display under the pointer, or null when the position is unknown.
    string? GetDisplayIdUnderPointer();
}
