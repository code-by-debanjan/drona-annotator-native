using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Overlay;

namespace Drona.Wpf.Rendering;

// Spec 5.4: committed layer + live layer for one display's overlay. Mouse handlers are thin
// wrappers around BeginDrag/UpdateDrag/CommitDrag/CancelDrag so tests can drive a drag without
// simulating real WPF input.
public sealed class AnnotationCanvas : Grid
{
    private readonly DisplayCanvasStore _store;
    private readonly UndoCoordinator _undo;
    private readonly ToolController _tool;
    private readonly string _displayId;
    private readonly ITextInputHost? _textInputHost;
    private readonly ShapeVisualHost _committedHost = new();
    private readonly LiveLayer _liveLayer = new();
    private readonly SelectionController _selection;
    private readonly Dictionary<Guid, Shape> _pixelBefore = [];
    private readonly System.Windows.Shapes.Ellipse _eraserRing = new()
    {
        Width = 20, Height = 20, Stroke = Brushes.Black, StrokeThickness = 1,
        Fill = Brushes.Transparent, IsHitTestVisible = false, Visibility = Visibility.Collapsed,
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
    };
    private Vec2 _lastEraserPoint;
    private EraserMode _gestureMode;
    private bool _erasing;
    private Shape? _inProgress;
    private bool _inputSubscribed;
    private bool _isBackgroundPending;

    public bool IsBackgroundPending
    {
        get => _isBackgroundPending;
        set
        {
            _isBackgroundPending = value;
            OnInputSuspensionChanged(this, EventArgs.Empty);
        }
    }

    private bool IsInputBlocked => _tool.IsInputSuspended || _isBackgroundPending;

    public AnnotationCanvas(
        DisplayCanvasStore store,
        UndoCoordinator undo,
        ToolController tool,
        string displayId,
        ITextInputHost? textInputHost = null)
    {
        _store = store;
        _undo = undo;
        _tool = tool;
        _displayId = displayId;
        _textInputHost = textInputHost;
        _selection = new SelectionController(store, displayId, undo);

        // A fully transparent (alpha=0) brush is click-through at the OS/DWM level on an
        // AllowsTransparency window, regardless of WS_EX_TRANSPARENT - alpha=1 is visually
        // invisible but keeps the window hit-testable everywhere.
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));

        Children.Add(_committedHost);
        Children.Add(_liveLayer);
        Children.Add(_eraserRing);

        _committedHost.Sync(_store.ShapesFor(_displayId));
        _store.Changed += OnStoreChanged;
        SubscribeToInputState();
        Loaded += (_, _) =>
        {
            _store.Changed -= OnStoreChanged;
            _store.Changed += OnStoreChanged;
            OnStoreChanged(this, EventArgs.Empty);
            SubscribeToInputState();
        };
        Unloaded += (_, _) => Detach();

        MouseDown += (_, e) =>
        {
            if (_tool.CurrentTool == Tool.Select && e.ChangedButton != MouseButton.Left) { return; }
            if (IsInputBlocked) { e.Handled = true; return; }
            _tool.NotifyCanvasPointerDown();
            var position = e.GetPosition(this);
            if (_tool.CurrentTool == Tool.Text)
            {
                BeginTextEntry(position);
            }
            else
            {
                BeginDrag(position);
            }
        };
        MouseMove += (_, e) =>
        {
            ShowEraserRing(e.GetPosition(this));
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                UpdateDrag(e.GetPosition(this));
            }
        };
        MouseUp += (_, e) =>
        {
            var position = e.GetPosition(this);
            if (_erasing && _gestureMode == EraserMode.Pixel && ToVec2(position) != _lastEraserPoint) { UpdateDrag(position); }
            CommitDrag();
        };
        MouseLeave += (_, _) => _eraserRing.Visibility = Visibility.Collapsed;
        LostMouseCapture += (_, _) => CancelDrag();
    }

    public bool IsDragging => _inProgress is not null;

    public void BeginDrag(Point position)
    {
        if (IsInputBlocked) { return; }
        if (_tool.CurrentTool == Tool.Select)
        {
            _erasing = true;
            _gestureMode = _tool.EraserMode;
            _lastEraserPoint = ToVec2(position);
            _pixelBefore.Clear();
            EraseAt(position);
            CaptureMouse();
            return;
        }
        _inProgress = _tool.BeginDrag(ToVec2(position));
        _liveLayer.Show(_inProgress);
        CaptureMouse();
    }

    public void UpdateDrag(Point position)
    {
        if (!IsInputBlocked && _erasing)
        {
            EraseAt(position);
            return;
        }
        if (IsInputBlocked || _inProgress is null)
        {
            return;
        }

        _inProgress = _tool.UpdateDrag(_inProgress, ToVec2(position));
        _liveLayer.Show(_inProgress);
    }

    public void CommitDrag()
    {
        if (IsInputBlocked) { CancelDrag(); return; }
        if (_erasing)
        {
            _erasing = false;
            if (_pixelBefore.Count > 0)
            {
                var before = _pixelBefore.Values.ToArray();
                var after = before.Select(shape => _store.GetById(_displayId, shape.Id)!).ToArray();
                _pixelBefore.Clear();
                _undo.Execute(new ErasePixelsCommand(_store, _displayId, before, after));
            }
            ReleaseMouseCapture();
            return;
        }
        if (_inProgress is null)
        {
            return;
        }

        var shape = _inProgress;
        _inProgress = null;
        _liveLayer.Clear();
        ReleaseMouseCapture();
        _undo.Execute(new CommitShapeCommand(_store, _displayId, shape));
    }

    public void CancelDrag()
    {
        if (_erasing)
        {
            _erasing = false;
            foreach (var shape in _pixelBefore.Values)
            {
                var index = _store.IndexOf(_displayId, shape.Id);
                if (index >= 0) { _store.ReplaceAt(_displayId, index, shape); }
            }
            _pixelBefore.Clear();
            _selection.Clear();
        }
        _inProgress = null;
        _liveLayer.Clear();
    }

    public void BeginTextEntry(Point position)
    {
        if (IsInputBlocked) { return; }
        var box = new TextEntryBox(_tool.CurrentStyle)
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(position.X, position.Y, 0, 0),
        };

        box.Committed += text =>
        {
            Children.Remove(box);
            _textInputHost?.EndTextInput();
            if (!IsInputBlocked)
            {
                _undo.Execute(new CommitShapeCommand(_store, _displayId, _tool.CreateText(ToVec2(position), text)));
            }
        };
        box.Cancelled += () =>
        {
            Children.Remove(box);
            _textInputHost?.EndTextInput();
        };

        Children.Add(box);
        _textInputHost?.BeginTextInput();
    }

    internal void Detach()
    {
        _store.Changed -= OnStoreChanged;
        _tool.InputSuspensionChanged -= OnInputSuspensionChanged;
        _tool.ToolChanged -= OnToolChanged;
        _inputSubscribed = false;
    }

    private void OnStoreChanged(object? sender, EventArgs e) => _committedHost.Sync(_store.ShapesFor(_displayId));

    private void SubscribeToInputState()
    {
        if (!_inputSubscribed)
        {
            _tool.InputSuspensionChanged += OnInputSuspensionChanged;
            _tool.ToolChanged += OnToolChanged;
            _inputSubscribed = true;
        }
        OnInputSuspensionChanged(this, EventArgs.Empty);
    }

    private void OnToolChanged(object? sender, EventArgs e)
    {
        CancelDrag();
        _selection.Clear();
        _eraserRing.Visibility = Visibility.Collapsed;
        ReleaseMouseCapture();
    }

    private void EraseAt(Point position)
    {
        if (_gestureMode == EraserMode.Pixel)
        {
            var point = ToVec2(position);
            var segment = new ErasedSegment(_lastEraserPoint, point, 10);
            var geometry = ShapeRenderer.EraseGeometry(segment);
            var bounds = geometry.Bounds;
            foreach (var shape in _store.ShapesFor(_displayId).ToArray())
            {
                var ink = ShapeRenderer.RemainingInk(shape, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                if (ink.Bounds.IsEmpty || !ink.Bounds.IntersectsWith(bounds)
                    || ink.FillContainsWithDetail(geometry) == IntersectionDetail.Empty) { continue; }
                _pixelBefore.TryAdd(shape.Id, shape);
                _store.ReplaceAt(_displayId, _store.IndexOf(_displayId, shape.Id), shape with
                {
                    ErasedSegments = [.. shape.ErasedSegments, segment],
                });
            }
            _lastEraserPoint = point;
            ShowEraserRing(position);
            return;
        }
        if (_selection.PointerDown(ToVec2(position)))
        {
            _selection.DeleteSelected();
        }
    }

    private void ShowEraserRing(Point position)
    {
        _eraserRing.Visibility = !IsInputBlocked && _tool.CurrentTool == Tool.Select && _tool.EraserMode == EraserMode.Pixel
            ? Visibility.Visible : Visibility.Collapsed;
        _eraserRing.Margin = new Thickness(position.X - 10, position.Y - 10, 0, 0);
    }

    private void OnInputSuspensionChanged(object? sender, EventArgs e)
    {
        if (IsInputBlocked)
        {
            _eraserRing.Visibility = Visibility.Collapsed;
            CancelDrag();
            ReleaseMouseCapture();
            foreach (var box in Children.OfType<TextEntryBox>().ToArray()) { box.Cancel(); }
        }
        IsEnabled = !IsInputBlocked;
    }

    private static Vec2 ToVec2(Point point) => new(point.X, point.Y);
}
