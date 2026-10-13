using Drona.Core.Domain.History;
using Drona.Core.Domain.Style;

namespace Drona.Core.Application;

// Spec 3.15 (Scenario 34): one whiteboard at a time, on one display, with its own marks and history.
// It is opened from Settings > Whiteboard, is visible only in Drawing, hidden in click-through and
// closed on the way to Background or Quick Drawing. The marks (and the board color) outlive a close.
public sealed class WhiteboardController
{
    public const string DefaultColor = "#FFFFFF";

    private readonly ModeController _mode;
    private readonly Func<IReadOnlyCollection<string>> _connectedDisplayIds;
    private string _color = DefaultColor;

    public WhiteboardController(ModeController mode, Func<IReadOnlyCollection<string>> connectedDisplayIds)
    {
        _mode = mode;
        _connectedDisplayIds = connectedDisplayIds;
        Undo.SetPerDisplay(true); // one history per display, depth 200 each; survives close and reopen
        _mode.ModeChanged += (_, _) => OnModeChanged();
    }

    // Board marks, separate from the screen marks.
    public DisplayCanvasStore Store { get; } = new();

    public UndoCoordinator Undo { get; } = new();

    // Selection of a picture on the board (Scenario 36); cleared whenever the board is not visible.
    public ImageEditController ImageEdit { get; } = new();

    // The display the board is open on (also set while the mode is still catching up to Drawing).
    public string? DisplayId { get; private set; }

    public bool IsOpen => DisplayId is not null;

    public bool IsVisible => IsOpen && _mode.Current == AppMode.Drawing;

    public string Color
    {
        get => _color;
        set
        {
            if (!CustomColor.TryParse(value, out var normalized) || normalized == _color) { return; }
            _color = normalized;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? Changed;

    // Raised when a board closes because its display was removed.
    public event EventHandler? ClosedForRemovedDisplay;

    // Opens (or moves) the board and brings the app into Drawing so the toolbar is available.
    public bool Open(string displayId)
    {
        if (!_connectedDisplayIds().Contains(displayId)) { return false; }
        DisplayId = displayId;
        ImageEdit.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
        switch (_mode.Current)
        {
            case AppMode.Background or AppMode.QuickDrawing:
                _mode.Handle(ModeEvent.ShowToolbar);
                break;
            case AppMode.ClickThroughWithToolbar:
                _mode.Handle(ModeEvent.ToggleClickThrough);
                break;
        }

        return true;
    }

    public void Close()
    {
        if (DisplayId is null) { return; }
        DisplayId = null;
        ImageEdit.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Call after the display list changed: a board whose display is gone closes, its marks stay.
    public void DisplaysChanged()
    {
        if (DisplayId is null || _connectedDisplayIds().Contains(DisplayId)) { return; }
        Close();
        ClosedForRemovedDisplay?.Invoke(this, EventArgs.Empty);
    }

    private void OnModeChanged()
    {
        if (_mode.Current is AppMode.Background or AppMode.QuickDrawing) { Close(); }
        else
        {
            if (!IsVisible) { ImageEdit.Clear(); }
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
