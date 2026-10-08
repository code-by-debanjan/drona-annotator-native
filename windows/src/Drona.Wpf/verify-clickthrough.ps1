Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

public static class Win32 {
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("shcore.dll")] public static extern int SetProcessDpiAwareness(int value);

    public struct RECT { public int Left, Top, Right, Bottom; }

    public const int GWL_EXSTYLE = -20;
    public const long WS_EX_TRANSPARENT = 0x20;
    public const long WS_EX_LAYERED = 0x80000;

    public static List<IntPtr> FindWindowsForProcess(uint pid) {
        var found = new List<IntPtr>();
        EnumWindows((hWnd, lParam) => {
            uint windowPid;
            GetWindowThreadProcessId(hWnd, out windowPid);
            if (windowPid == pid && IsWindowVisible(hWnd)) {
                found.Add(hWnd);
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }
}
"@

[Win32]::SetProcessDpiAwareness(2) | Out-Null

$proc = Get-Process -Name "Drona.Wpf" -ErrorAction SilentlyContinue
if (-not $proc) {
    Write-Output "Drona.Wpf process not found."
    exit 1
}

$targetProcessId = $proc.Id
Write-Output "Found Drona.Wpf process, PID=$targetProcessId"

$hwnds = [Win32]::FindWindowsForProcess([uint32]$targetProcessId)
Write-Output "Found $($hwnds.Count) visible top-level window(s)."

$results = @()
foreach ($hwnd in $hwnds) {
    $rect = New-Object Win32+RECT
    [Win32]::GetWindowRect($hwnd, [ref]$rect) | Out-Null
    $w = $rect.Right - $rect.Left
    $h = $rect.Bottom - $rect.Top
    $area = $w * $h
    $exStyle = [Win32]::GetWindowLongPtr($hwnd, [Win32]::GWL_EXSTYLE).ToInt64()
    $transparent = ($exStyle -band [Win32]::WS_EX_TRANSPARENT) -ne 0
    $layered = ($exStyle -band [Win32]::WS_EX_LAYERED) -ne 0
    $results += [PSCustomObject]@{
        Hwnd = $hwnd
        X = $rect.Left; Y = $rect.Top; W = $w; H = $h; Area = $area
        Transparent = $transparent; Layered = $layered
    }
}

$results | Sort-Object Area -Descending | Format-Table -AutoSize
