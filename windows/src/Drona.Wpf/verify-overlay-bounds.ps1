param([int]$ProcessId)

Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;

public class Verify
{
    [DllImport("user32.dll")]
    public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern long GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern int GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

    [DllImport("user32.dll")]
    public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX info);

    public static List<RECT> GetMonitorRects()
    {
        var rects = new List<RECT>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr hdc, ref RECT r, IntPtr d) =>
        {
            var info = new MONITORINFOEX { cbSize = Marshal.SizeOf(typeof(MONITORINFOEX)), szDevice = "" };
            if (GetMonitorInfo(hMonitor, ref info)) rects.Add(info.rcMonitor);
            return true;
        }, IntPtr.Zero);
        return rects;
    }

    public static List<RECT> GetProcessWindowRects(uint pid)
    {
        var rects = new List<RECT>();
        EnumWindows((IntPtr hWnd, IntPtr lParam) =>
        {
            uint windowPid;
            GetWindowThreadProcessId(hWnd, out windowPid);
            if (windowPid == pid && IsWindowVisible(hWnd))
            {
                RECT r;
                if (GetWindowRect(hWnd, out r) && (r.Right - r.Left) > 0 && (r.Bottom - r.Top) > 0)
                {
                    rects.Add(r);
                }
            }
            return true;
        }, IntPtr.Zero);
        return rects;
    }
}
"@

[Verify]::SetProcessDpiAwarenessContext([IntPtr](-4)) | Out-Null

$monitors = [Verify]::GetMonitorRects()
$windows = [Verify]::GetProcessWindowRects([uint32]$ProcessId)

Write-Host "monitors=$($monitors.Count) overlay-windows=$($windows.Count)"
foreach ($m in $monitors) {
    Write-Host "monitor: ($($m.Left),$($m.Top)) $($m.Right - $m.Left)x$($m.Bottom - $m.Top)"
}
foreach ($w in $windows) {
    $match = $monitors | Where-Object { $_.Left -eq $w.Left -and $_.Top -eq $w.Top -and $_.Right -eq $w.Right -and $_.Bottom -eq $w.Bottom }
    $status = if ($match) { "MATCH" } else { "NO MATCH" }
    Write-Host "overlay: ($($w.Left),$($w.Top)) $($w.Right - $w.Left)x$($w.Bottom - $w.Top) -> $status"
}
