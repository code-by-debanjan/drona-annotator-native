using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Displays;
using Drona.Wpf.Rendering;

namespace Drona.Wpf.Overlay;

public partial class OverlayWindow : Window, IOverlayWindow, ITextInputHost, IFrozenBackgroundTarget
{
    private const int WM_DPICHANGED = 0x02E0;

    private readonly IWindowController _controller;
    private readonly AnnotationCanvas _canvas;
    private readonly FrozenBackgroundLayer _frozenBackground = new();
    private readonly CursorIndicator? _cursorIndicator;
    private readonly WhiteboardLayer _boardLayer = new();
    private readonly AnnotationCanvas? _boardCanvas;
    private readonly DispatcherTimer _clickThroughKeepAlive;
    private DisplayInfo _display;
    private bool _clickThroughEnabled;
    private bool _annotationsVisible = true;
    private bool _boardShown;
    private nint _previousForegroundWindow;

    // Takes a canvas factory (not a pre-built canvas) so the AnnotationCanvas can receive this
    // window itself as its ITextInputHost (Scenario 12/OVL-2) without a construction-order cycle.
    // boardCanvasFactory (Scenario 34) builds the second canvas that draws on the whiteboard.
    public OverlayWindow(DisplayInfo display, IWindowController controller, Func<ITextInputHost, AnnotationCanvas> canvasFactory,
        ToolController? tool = null, ShortcutMap? shortcuts = null, Func<ITextInputHost, AnnotationCanvas>? boardCanvasFactory = null)
    {
        InitializeComponent();
        _controller = controller;
        _display = display;
        _canvas = canvasFactory(this);
        RootGrid.Children.Add(_frozenBackground);
        RootGrid.Children.Add(_canvas);
        if (boardCanvasFactory is not null)
        {
            _boardCanvas = boardCanvasFactory(this);
            _boardCanvas.Visibility = Visibility.Collapsed;
            RootGrid.Children.Add(_boardLayer);
            RootGrid.Children.Add(_boardCanvas);
        }

        if (tool is not null && shortcuts is not null)
        {
            _cursorIndicator = new CursorIndicator(tool, shortcuts);
            var cursorLayer = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
            cursorLayer.Children.Add(_cursorIndicator);
            RootGrid.Children.Add(cursorLayer);
            _cursorIndicator.SetDrawingEnabled(true);
            _canvas.MouseMove += (_, e) => _cursorIndicator.MoveTo(e.GetPosition(RootGrid));
            _canvas.MouseLeave += (_, _) => _cursorIndicator.HidePointer();
            Closed += (_, _) => _cursorIndicator.Dispose();
        }

        // Scenario 2 spike finding: the HWND must be created at the TARGET monitor's own DPI
        // context (DIP = physical / scale), or WPF rescales it wrongly once moved cross-DPI.
        ApplyDipPosition();

        _clickThroughKeepAlive = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(400) };
        _clickThroughKeepAlive.Tick += (_, _) => _controller.SetClickThrough(Hwnd, true);

        SourceInitialized += OnSourceInitialized;
        Closed += (_, _) =>
        {
            _clickThroughKeepAlive.Stop();
            _frozenBackground.Source = null;
            _canvas.Detach();
            _boardCanvas?.Detach();
        };
    }

    public nint Hwnd { get; private set; }

    public DisplayInfo Display => _display;
    public bool HasFrozenBackground => _frozenBackground.Source is not null;
    public bool IsBoardShown => _boardShown && _annotationsVisible;
    public void SetFrozenBackground(System.Windows.Media.Imaging.BitmapSource? image) => _frozenBackground.Source = image;
    public void SetBackgroundPending(bool pending) => _canvas.IsBackgroundPending = pending;

    // Scenario 34: shows the opaque board and its own canvas in place of the screen marks, or restores the screen marks.
    public void SetBoard(bool shown, string colorHex)
    {
        _boardShown = shown && _boardCanvas is not null;
        _boardLayer.SetColor(colorHex);
        ApplySurfaces();
    }

    public void UpdateDisplay(DisplayInfo display)
    {
        _display = display;
        if (Hwnd != nint.Zero)
        {
            _controller.SetBounds(Hwnd, _display);
        }
    }

    // Spec 3.1: click-through in Background/ClickThroughWithToolbar, input-taking in
    // Drawing/QuickDrawing. Scenario 2 finding: WS_EX_LAYERED gets silently stripped over time, so
    // re-assert it periodically while enabled rather than trusting a single call.
    public void SetClickThrough(bool enabled)
    {
        _clickThroughEnabled = enabled;
        _cursorIndicator?.SetDrawingEnabled(!enabled);
        _controller.SetClickThrough(Hwnd, enabled);
        if (enabled)
        {
            _clickThroughKeepAlive.Start();
        }
        else
        {
            _clickThroughKeepAlive.Stop();
        }
    }

    // Toolbar "Hide annotations" (eye) toggle: hides the drawn marks themselves. The board is hidden
    // with them (content kept) and returns when drawing resumes.
    public void SetAnnotationsVisible(bool visible)
    {
        _annotationsVisible = visible;
        ApplySurfaces();
    }

    private void ApplySurfaces()
    {
        var board = _boardShown && _annotationsVisible;
        _canvas.Visibility = _annotationsVisible && !board ? Visibility.Visible : Visibility.Hidden;
        _boardLayer.Visibility = board ? Visibility.Visible : Visibility.Collapsed;
        if (_boardCanvas is not null) { _boardCanvas.Visibility = board ? Visibility.Visible : Visibility.Collapsed; }
    }

    // Spec 3.1/Roadmap Scenario 12: a click-through overlay can't normally receive keyboard focus;
    // briefly make it activatable while a text box is open, and hand focus back to whatever had it
    // before so the previous foreground app isn't left stuck behind our topmost overlay.
    public void BeginTextInput()
    {
        _previousForegroundWindow = _controller.GetForegroundWindow();
        _controller.SetActivatable(Hwnd, true);
    }

    public void EndTextInput()
    {
        _controller.SetActivatable(Hwnd, false);
        _controller.RestoreForegroundWindow(_previousForegroundWindow);
    }

    private void ApplyDipPosition()
    {
        Left = _display.Bounds.X / _display.Scale;
        Top = _display.Bounds.Y / _display.Scale;
        Width = _display.Bounds.Width / _display.Scale;
        Height = _display.Bounds.Height / _display.Scale;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        Hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(Hwnd)?.AddHook(WndProc);

        _controller.Configure(Hwnd, OverlayLayer.Overlay);
        _controller.SetBounds(Hwnd, _display);
        if (_clickThroughEnabled)
        {
            _controller.SetClickThrough(Hwnd, true);
        }
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == WM_DPICHANGED)
        {
            _controller.SetBounds(Hwnd, _display);
            handled = true;
        }

        return nint.Zero;
    }
}
