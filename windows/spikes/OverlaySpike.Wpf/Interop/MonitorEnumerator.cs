using System.Runtime.InteropServices;

namespace OverlaySpike.Wpf.Interop;

public sealed record DisplayInfo(string Id, NativeMethods.RECT Bounds, double Scale, bool IsPrimary);

internal static class MonitorEnumerator
{
    private const uint MONITORINFOF_PRIMARY = 0x1;
    private const int MDT_EFFECTIVE_DPI = 0;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate bool MonitorEnumProc(nint hMonitor, nint hdcMonitor, ref NativeMethods.RECT lprcMonitor, nint dwData);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(nint hdc, nint lprcClip, MonitorEnumProc lpfnEnum, nint dwData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(nint hMonitor, ref MONITORINFOEX lpmi);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(nint hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public NativeMethods.RECT rcMonitor;
        public NativeMethods.RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    public static IReadOnlyList<DisplayInfo> GetDisplays()
    {
        var displays = new List<DisplayInfo>();

        bool Callback(nint hMonitor, nint hdcMonitor, ref NativeMethods.RECT rect, nint dwData)
        {
            var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>(), szDevice = string.Empty };
            if (!GetMonitorInfo(hMonitor, ref info))
            {
                return true;
            }

            var scale = GetDpiForMonitor(hMonitor, MDT_EFFECTIVE_DPI, out var dpiX, out _) == 0 ? dpiX / 96.0 : 1.0;
            var isPrimary = (info.dwFlags & MONITORINFOF_PRIMARY) != 0;
            displays.Add(new DisplayInfo(info.szDevice, info.rcMonitor, scale, isPrimary));
            return true;
        }

        EnumDisplayMonitors(0, 0, Callback, 0);
        return displays.OrderByDescending(d => d.IsPrimary).ToList();
    }
}
