using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Drona.Core.Application;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;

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
    private readonly ShapeVisualHost _committedHost = new();
    private readonly LiveLayer _liveLayer = new();
    private Shape? _inProgress;

    public AnnotationCanvas(DisplayCanvasStore store, UndoCoordinator undo, ToolController tool, string displayId)
    {
        _store = store;
        _undo = undo;
        _tool = tool;
        _displayId = displayId;

        Children.Add(_committedHost);
        Children.Add(_liveLayer);

        _committedHost.Sync(_store.ShapesFor(_displayId));
        _store.Changed += OnStoreChanged;

        MouseDown += (_, e) => BeginDrag(e.GetPosition(this));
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
        _inProgress = _tool.BeginDrag(ToVec2(position));
        _liveLayer.Show(_inProgress);
        CaptureMouse();
    }

    public void UpdateDrag(Point position)
    {
        if (_inProgress is null)
        {
            return;
        }

        _inProgress = _tool.UpdateDrag(_inProgress, ToVec2(position));
        _liveLayer.Show(_inProgress);
    }

    public void CommitDrag()
    {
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

    private void OnStoreChanged(object? sender, EventArgs e) => _committedHost.Sync(_store.ShapesFor(_displayId));

    private static Vec2 ToVec2(Point point) => new(point.X, point.Y);
}
