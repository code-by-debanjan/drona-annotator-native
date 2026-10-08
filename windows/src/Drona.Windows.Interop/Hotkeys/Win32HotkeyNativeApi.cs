using System.Runtime.InteropServices;

namespace Drona.Windows.Interop.Hotkeys;

internal static class NativeMethods
{
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterHotKey(nint hWnd, int id);
}

public sealed class Win32HotkeyNativeApi : IHotkeyNativeApi
{
    public int? RegisterHotKey(nint hwnd, int id, uint fsModifiers, uint vk) =>
        NativeMethods.RegisterHotKey(hwnd, id, fsModifiers, vk) ? null : Marshal.GetLastWin32Error();

    public void UnregisterHotKey(nint hwnd, int id) => NativeMethods.UnregisterHotKey(hwnd, id);
}
