using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using OverlaySpike.Wpf.Interop;

namespace OverlaySpike.Wpf;

public partial class OverlayWindowB : Window, ISpikeOverlayWindow
{
    private Polyline? _activeStroke;
    private readonly DispatcherTimer _keepAliveTimer;
    private bool _clickThroughEnabled;

    public OverlayWindowB(DisplayInfo display)
    {
        InitializeComponent();
        Display = display;

        // Position near the target monitor before Show() so the HWND is created with ITS DPI
        // context, not the primary's - reduces the WM_DPICHANGED jump handled defensively below
        // (Spec 5.4.3; found live via this scenario's own bounds self-check on a real mixed-DPI setup).
        Left = display.Bounds.Left / display.Scale;
        Top = display.Bounds.Top / display.Scale;

        SourceInitialized += OnSourceInitialized;
        DrawingSurface.MouseLeftButtonDown += OnMouseDown;
        DrawingSurface.MouseMove += OnMouseMove;
        DrawingSurface.MouseLeftButtonUp += (_, _) => _activeStroke = null;

        // Found live (this scenario's own diagnostics): WindowChrome's glass extension silently
        // drops WS_EX_LAYERED again, repeatedly, well after creation - a one-shot re-assert on
        // toggle is not enough for a long-running app. Keep re-checking periodically, the same
        // safety-net pattern Spec 5.4.3 already uses for topmost maintenance.
        _keepAliveTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(400), DispatcherPriority.Background, (_, _) =>
        {
            if (_clickThroughEnabled)
            {
                ReassertClickThroughStyle();
            }
        }, Dispatcher);
    }

    public DisplayInfo Display { get; }
    public nint Handle { get; private set; }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        Handle = new WindowInteropHelper(this).Handle;
        var source = HwndSource.FromHwnd(Handle)!;
        source.AddHook(WndProc);

        var exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE);
        exStyle |= (nint)(NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE
                         | NativeMethods.WS_EX_TOPMOST | NativeMethods.WS_EX_LAYERED);
        NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, exStyle);

        // A layered window stays blank until this is called at least once (Spec 5.4.3 known gotcha).
        NativeMethods.SetLayeredWindowAttributes(Handle, 0, 255, NativeMethods.LWA_ALPHA);

        source.CompositionTarget.BackgroundColor = Colors.Transparent;

        ApplyBounds();
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_DPICHANGED)
        {
            // Re-assert our own physical-pixel bounds instead of the DPI-suggested rect Windows
            // passes in lParam - that suggested rect is what caused the original mismatch.
            ApplyBounds();
            handled = true;
        }

        return nint.Zero;
    }

    private void ApplyBounds()
    {
        var bounds = Display.Bounds;
        NativeMethods.SetWindowPos(
            Handle, NativeMethods.HWND_TOPMOST,
            bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top,
            NativeMethods.SWP_NOACTIVATE);
    }

    public Point GetDotScreenCenter() => DrawingSurface.PointToScreen(new Point(320, 220));

    public void SetClickThrough(bool enabled)
    {
        _clickThroughEnabled = enabled;
        if (enabled)
        {
            ReassertClickThroughStyle();
            _keepAliveTimer.Start();
        }
        else
        {
            _keepAliveTimer.Stop();
            var exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE);
            exStyle &= ~(nint)NativeMethods.WS_EX_TRANSPARENT;
            NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, exStyle);
            NativeMethods.SetWindowPos(
                Handle, nint.Zero, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER
                | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
        }
    }

    private void ReassertClickThroughStyle()
    {
        // Same finding as approach A (this scenario's own diagnostics): WindowChrome's glass
        // extension silently drops WS_EX_LAYERED again, repeatedly, well after creation - even
        // though it was explicitly set once in OnSourceInitialized.
        var exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE);
        var alreadyCorrect = (exStyle.ToInt64() & (NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED))
                             == (NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED);
        if (alreadyCorrect)
        {
            return;
        }

        var before = exStyle.ToInt64();
        exStyle |= (nint)(NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED);
        NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, exStyle);
        NativeMethods.SetLayeredWindowAttributes(Handle, 0, 255, NativeMethods.LWA_ALPHA);
        NativeMethods.SetWindowPos(
            Handle, nint.Zero, 0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER
            | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
        SpikeLog.Write($"[diag-B] re-asserted WS_EX_LAYERED|WS_EX_TRANSPARENT (was {before:X} without them)");
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        _activeStroke = new Polyline { Stroke = Brushes.Orange, StrokeThickness = 3 };
        _activeStroke.Points.Add(e.GetPosition(DrawingSurface));
        DrawingSurface.Children.Add(_activeStroke);
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_activeStroke is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        _activeStroke.Points.Add(e.GetPosition(DrawingSurface));
    }
}
