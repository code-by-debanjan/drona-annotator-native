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

        // A fully transparent (alpha=0) brush is click-through at the OS/DWM level on an
        // AllowsTransparency window, regardless of WS_EX_TRANSPARENT - alpha=1 is visually
        // invisible but keeps the window hit-testable everywhere.
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));

        Children.Add(_committedHost);
        Children.Add(_liveLayer);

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
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                UpdateDrag(e.GetPosition(this));
            }
        };
        MouseUp += (_, _) => CommitDrag();
        LostMouseCapture += (_, _) => CancelDrag();
    }

    public bool IsDragging => _inProgress is not null;

    public void BeginDrag(Point position)
    {
        if (IsInputBlocked) { return; }
        _inProgress = _tool.BeginDrag(ToVec2(position));
        _liveLayer.Show(_inProgress);
        CaptureMouse();
    }

    public void UpdateDrag(Point position)
    {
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
        _inputSubscribed = false;
    }

    private void OnStoreChanged(object? sender, EventArgs e) => _committedHost.Sync(_store.ShapesFor(_displayId));

    private void SubscribeToInputState()
    {
        if (!_inputSubscribed)
        {
            _tool.InputSuspensionChanged += OnInputSuspensionChanged;
            _inputSubscribed = true;
        }
        OnInputSuspensionChanged(this, EventArgs.Empty);
    }

    private void OnInputSuspensionChanged(object? sender, EventArgs e)
    {
        if (IsInputBlocked)
        {
            CancelDrag();
            ReleaseMouseCapture();
            foreach (var box in Children.OfType<TextEntryBox>().ToArray()) { box.Cancel(); }
        }
        IsEnabled = !IsInputBlocked;
    }

    private static Vec2 ToVec2(Point point) => new(point.X, point.Y);
}
