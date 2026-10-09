using System.ComponentModel;
using System.Runtime.InteropServices;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;

namespace Drona.Windows.Interop.Capture;

public sealed class GdiCapture : IDisplayCapture
{
    public CapturedImage Capture(DisplayInfo display, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var width = display.Bounds.Width;
        var height = display.Bounds.Height;
        var stride = checked(width * 4);
        var desktop = GetDC(0);
        if (desktop == 0) { throw new Win32Exception(Marshal.GetLastWin32Error()); }
        nint memory = 0, bitmap = 0, original = 0;
        try
        {
            memory = CreateCompatibleDC(desktop);
            if (memory == 0) { throw new Win32Exception(Marshal.GetLastWin32Error()); }
            var info = new BitmapInfo
            {
                Size = (uint)Marshal.SizeOf<BitmapInfo>(), Width = width, Height = -height,
                Planes = 1, BitCount = 32,
            };
            bitmap = CreateDIBSection(desktop, ref info, 0, out var pixels, 0, 0);
            if (bitmap == 0 || pixels == 0) { throw new Win32Exception(Marshal.GetLastWin32Error()); }
            original = SelectObject(memory, bitmap);
            if (!BitBlt(memory, 0, 0, width, height, desktop, display.Bounds.X, display.Bounds.Y, 0x40CC0020))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            var bytes = new byte[checked(stride * height)];
            Marshal.Copy(pixels, bytes, 0, bytes.Length);
            for (var offset = 3; offset < bytes.Length; offset += 4) { bytes[offset] = 255; }
            cancellationToken.ThrowIfCancellationRequested();
            return new CapturedImage(bytes, width, height, stride, display.Scale);
        }
        finally
        {
            if (original != 0 && memory != 0) { SelectObject(memory, original); }
            if (bitmap != 0) { DeleteObject(bitmap); }
            if (memory != 0) { DeleteDC(memory); }
            ReleaseDC(0, desktop);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, ImageSize;
        public int XPelsPerMeter, YPelsPerMeter;
        public uint ColorsUsed, ColorsImportant;
    }
    [DllImport("user32.dll", SetLastError = true)] private static extern nint GetDC(nint hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint hwnd, nint dc);
    [DllImport("gdi32.dll", SetLastError = true)] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll", SetLastError = true)] private static extern nint CreateDIBSection(nint dc, ref BitmapInfo info, uint usage, out nint pixels, nint section, uint offset);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll", SetLastError = true)] private static extern bool BitBlt(nint destination, int x, int y, int width, int height, nint source, int sourceX, int sourceY, uint operation);
}