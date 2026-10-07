if (-not ([System.Management.Automation.PSTypeName]'Verify').Type) {
    Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Verify
{
    [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll")] public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("shcore.dll")] public static extern int SetProcessDpiAwareness(int value);
    [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr hWnd, int x, int y, int cx, int cy, bool repaint);
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }

    const uint KEYEVENTF_KEYUP = 0x0002;
    const byte VK_CONTROL = 0x11, VK_SHIFT = 0x10;

    public static void PressCtrlShift(byte key)
    {
        keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
        keybd_event(VK_SHIFT, 0, 0, UIntPtr.Zero);
        keybd_event(key, 0, 0, UIntPtr.Zero);
        keybd_event(key, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        keybd_event(VK_SHIFT, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

    public static string HitTest(int x, int y)
    {
        POINT p = new POINT();
        p.X = x; p.Y = y;
        var hwnd = WindowFromPoint(p);
        uint pid;
        GetWindowThreadProcessId(hwnd, out pid);
        return string.Format("hwnd={0} pid={1}", hwnd, pid);
    }
}
"@
}
[Verify]::SetProcessDpiAwareness(2) | Out-Null   # PROCESS_PER_MONITOR_DPI_AWARE - avoid coordinate virtualization

switch ($args[0]) {
    'toggle' { [Verify]::PressCtrlShift(0x41) }  # A
    'selfcheck' { [Verify]::PressCtrlShift(0x53) }  # S
    'switch' { [Verify]::PressCtrlShift(0x42) }  # B
    'capture' { [Verify]::PressCtrlShift(0x43) }  # C
    'opacity' { [Verify]::PressCtrlShift(0x4F) }  # O
    'hittest' { [Verify]::HitTest([int]$args[1], [int]$args[2]) }
    'exstyle' { '{0:X}' -f [Verify]::GetWindowLongPtr([IntPtr]([long]$args[1]), -20).ToInt64() }
    'move' { [Verify]::MoveWindow([IntPtr]([long]$args[1]), [int]$args[2], [int]$args[3], [int]$args[4], [int]$args[5], $true) }
    default { Write-Error "unknown action $($args[0])" }
}
