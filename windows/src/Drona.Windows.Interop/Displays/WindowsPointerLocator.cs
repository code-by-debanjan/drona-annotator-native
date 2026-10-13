using System.Runtime.InteropServices;
using Drona.Core.Abstractions;

namespace Drona.Windows.Interop.Displays;

// Scenario 32: which display is the pointer on (physical pixels, the same space as DisplayInfo.Bounds;
// the app is PerMonitorV2, so GetCursorPos is not virtualized).
public sealed class WindowsPointerLocator : IPointerLocator
{
    private readonly IDisplayService _displays;
    private readonly Func<(int X, int Y)?> _cursor;

    public WindowsPointerLocator(IDisplayService displays, Func<(int X, int Y)?>? cursor = null)
    {
        _displays = displays;
        _cursor = cursor ?? ReadCursor;
    }

    public string? GetDisplayIdUnderPointer()
    {
        if (_cursor() is not { } point)
        {
            return null;
        }

        foreach (var display in _displays.GetDisplays())
        {
            var bounds = display.Bounds;
            if (point.X >= bounds.X && point.X < bounds.X + bounds.Width
                && point.Y >= bounds.Y && point.Y < bounds.Y + bounds.Height)
            {
                return display.Id;
            }
        }

        return null;
    }

    private static (int X, int Y)? ReadCursor() => GetCursorPos(out var point) ? (point.X, point.Y) : null;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out NativePoint point);
}
