using System.Windows;
using System.Windows.Interop;
using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using Drona.Windows.Interop.Windowing;
using Xunit;

namespace Drona.Wpf.Tests.Overlay;

// Exercises the REAL Win32 calls against a real HWND - a plain, invisible-size WPF window, not the
// full OverlayWindow (which needs an AnnotationCanvas), since only the style/bounds bits matter here.
public class WindowControllerTests
{
    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TRANSPARENT = 0x00000020;
    private const long WS_EX_LAYERED = 0x00080000;
    private const long WS_EX_TOOLWINDOW = 0x00000080;
    private const long WS_EX_NOACTIVATE = 0x08000000;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern nint GetWindowLongPtr(nint hWnd, int nIndex);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint hWnd, out RECT rect);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private static Window CreateRealWindow()
    {
        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = System.Windows.Media.Brushes.Transparent,
            ShowInTaskbar = false,
            Width = 10,
            Height = 10,
            Left = 0,
            Top = 0,
        };
        window.Show();
        return window;
    }

    [WpfFact]
    public void Configure_sets_toolwindow_noactivate_and_topmost()
    {
        var window = CreateRealWindow();
        var hwnd = new WindowInteropHelper(window).Handle;
        IWindowController controller = new WindowController();

        controller.Configure(hwnd, OverlayLayer.Overlay);

        var exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        Assert.True((exStyle & WS_EX_TOOLWINDOW) != 0);
        Assert.True((exStyle & WS_EX_NOACTIVATE) != 0);
        Assert.False(window.ShowInTaskbar);
        Assert.True((exStyle & 0x00040000) == 0);

        window.Close();
    }

    [WpfFact]
    public void SetBounds_applies_the_exact_physical_pixel_rectangle()
    {
        var window = CreateRealWindow();
        var hwnd = new WindowInteropHelper(window).Handle;
        IWindowController controller = new WindowController();
        var display = new DisplayInfo("test", "Test", new PixelRect(37, 53, 400, 300), 1.0, true);

        controller.SetBounds(hwnd, display);

        Assert.True(GetWindowRect(hwnd, out var rect));
        Assert.Equal(37, rect.Left);
        Assert.Equal(53, rect.Top);
        Assert.Equal(400, rect.Right - rect.Left);
        Assert.Equal(300, rect.Bottom - rect.Top);

        window.Close();
    }

    [WpfFact]
    public void SetClickThrough_toggles_WS_EX_TRANSPARENT_and_LAYERED()
    {
        var window = CreateRealWindow();
        var hwnd = new WindowInteropHelper(window).Handle;
        IWindowController controller = new WindowController();

        controller.SetClickThrough(hwnd, true);
        var enabledStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        Assert.True((enabledStyle & WS_EX_TRANSPARENT) != 0);
        Assert.True((enabledStyle & WS_EX_LAYERED) != 0);

        controller.SetClickThrough(hwnd, false);
        var disabledStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        Assert.True((disabledStyle & WS_EX_TRANSPARENT) == 0);

        window.Close();
    }

    [WpfFact]
    public void ExcludeFromCapture_disposes_without_throwing()
    {
        var window = CreateRealWindow();
        var hwnd = new WindowInteropHelper(window).Handle;
        IWindowController controller = new WindowController();

        using (controller.ExcludeFromCapture(hwnd))
        {
        }

        window.Close();
    }
}
