using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drona.Core.Application;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Application.Settings;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Shapes;
using Drona.Wpf.Composition;
using SwatchColor = Drona.Core.Domain.Style.SwatchColor;
using ThemeMode = Drona.Core.Application.Settings.ThemeMode;

namespace Drona.Wpf.Toolbar;

// Spec 3.5/Roadmap Scenario 10: the toolbar's state and actions. Undo/Redo/ClearAll act on the one
// global UndoCoordinator/DisplayCanvasStore shared by every overlay (Spec 3.3/D5); with the
// Scenario 32 setting on they act on one target display (the toolbar's own for button clicks).
public sealed partial class ToolbarViewModel : ObservableObject
{
    // Spec appendix C design tokens: motion.timersMs.collapseIdle.
    private const int CollapseIdleMilliseconds = 4000;

    // Design 9, M13 (info toast, motion.timersMs.toastInfo).
    public const string HistoryResetMessageText = "Undo history was reset because you changed this setting.";
    private const int HistoryResetMessageMilliseconds = 6000;

    private readonly ToolController _tool;
    private readonly UndoCoordinator _undo;
    private readonly DisplayCanvasStore _store;
    private readonly ModeController _mode;
    private readonly IIdleTimer _idleTimer;
    private readonly IIdleTimer _messageTimer;
    private readonly ToolStyleStore _styleStore;
    private readonly WhiteboardController? _board;
    private BoardImageService? _images;
    private Func<IReadOnlyList<string>>? _pickImageFiles;
    private bool _interactionLocked;
    private bool _loadingPerDisplayUndo;
    private Func<string>? _toolbarDisplayId;
    private ExportService? _exportService;
    private Func<DisplayInfo>? _exportDisplay;

    public ToolbarViewModel(ToolController tool, UndoCoordinator undo, DisplayCanvasStore store, ModeController mode, IIdleTimer? idleTimer = null, ToolStyleStore? styleStore = null, IIdleTimer? messageTimer = null, WhiteboardController? whiteboard = null)
    {
        _tool = tool;
        _undo = undo;
        _store = store;
        _mode = mode;
        _board = whiteboard;
        _idleTimer = idleTimer ?? new DispatcherIdleTimer(TimeSpan.FromMilliseconds(CollapseIdleMilliseconds));
        _idleTimer.Elapsed += (_, _) =>
        {
            if (!_interactionLocked) { IsCollapsed = true; }
        };
        _messageTimer = messageTimer ?? new DispatcherIdleTimer(TimeSpan.FromMilliseconds(HistoryResetMessageMilliseconds));
        _messageTimer.Elapsed += (_, _) => HistoryResetMessage = string.Empty;
        _styleStore = styleStore ?? new ToolStyleStore();

        CurrentTool = tool.CurrentTool;
        CurrentColor = tool.CurrentStyle.Color;
        EraserMode = tool.EraserMode;
        IsClickThroughOn = mode.Current is AppMode.Background or AppMode.ClickThroughWithToolbar;
        ApplyStyle();

        _undo.Changed += (_, _) => RefreshEnableStates();
        _store.Changed += (_, _) => RefreshEnableStates();
        _mode.ModeChanged += (_, _) => OnModeChanged();
        _tool.ImageEditingChanged += (_, _) => OnPropertyChanged(nameof(ImageEditing));
        if (_board is not null)
        {
            _board.Changed += (_, _) =>
            {
                if (!_board.IsVisible) { _tool.ImageEditing = false; }
                OnPropertyChanged(nameof(IsBoardVisible));
                OnPropertyChanged(nameof(BoardColor));
                AddImageCommand.NotifyCanExecuteChanged();
                RefreshEnableStates();
            };
            _board.Undo.Changed += (_, _) => RefreshEnableStates();
            _board.Store.Changed += (_, _) => RefreshEnableStates();
        }

        // Tool options popup: a slider edit in the popup for the CURRENTLY active tool must take
        // effect on the next shape immediately, without waiting for a tool switch.
        _styleStore.Changed += changedTool =>
        {
            if (changedTool == CurrentTool)
            {
                ApplyStyle();
            }
        };
    }

    public ToolStyleStore StyleStore => _styleStore;

    public bool IsExportAvailable => _exportService is not null;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveScreenshotCommand))]
    [NotifyCanExecuteChangedFor(nameof(CopyScreenshotCommand))]
    public partial bool IsExporting { get; set; }

    [ObservableProperty]
    public partial string ExportStatus { get; set; } = string.Empty;

    public void ConfigureExport(ExportService service, Func<DisplayInfo> selectDisplay)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(selectDisplay);
        _exportService = service;
        _exportDisplay = selectDisplay;
        OnPropertyChanged(nameof(IsExportAvailable));
        SaveScreenshotCommand.NotifyCanExecuteChanged();
        CopyScreenshotCommand.NotifyCanExecuteChanged();
    }

    public bool IsAnnotationInputSuspended
    {
        get => _tool.IsInputSuspended;
        set => _tool.IsInputSuspended = value;
    }

    [ObservableProperty]
    public partial Tool CurrentTool { get; set; }

    [ObservableProperty]
    public partial SwatchColor CurrentColor { get; set; }

    [ObservableProperty]
    public partial bool IsClickThroughOn { get; set; }

    // Roadmap Scenario 15 (TBR-3).
    [ObservableProperty]
    public partial ToolbarLayout Layout { get; set; }

    [ObservableProperty]
    public partial ThemeMode Theme { get; set; } = ThemeMode.Light;

    [ObservableProperty]
    public partial bool FrozenBackground { get; set; } = true;

    // Scenario 35: while on, Live wins over Freeze; the snowflake and Refresh are disabled and the Freeze value is kept.
    public const string LiveBackgroundOnText = "Live background is on";

    [ObservableProperty]
    public partial bool LiveBackground { get; set; }

    partial void OnLiveBackgroundChanged(bool value)
    {
        ToggleFrozenBackgroundCommand.NotifyCanExecuteChanged();
        RefreshBackgroundCommand.NotifyCanExecuteChanged();
    }

    private bool CanChangeBackground() => !LiveBackground;

    [ObservableProperty]
    public partial bool ShapeSelectionEnabled { get; set; }

    [ObservableProperty]
    public partial EraserMode EraserMode { get; set; }

    partial void OnEraserModeChanged(EraserMode value) => _tool.EraserMode = value;

    // Scenario 32 (CORE-4): Settings > Drawing > Undo each display separately.
    [ObservableProperty]
    public partial bool PerDisplayUndo { get; set; }

    [ObservableProperty]
    public partial string HistoryResetMessage { get; set; } = string.Empty;

    partial void OnPerDisplayUndoChanged(bool value)
    {
        _undo.SetPerDisplay(value);
        RefreshEnableStates();
        if (_loadingPerDisplayUndo) { return; }
        HistoryResetMessage = HistoryResetMessageText;
        _messageTimer.Restart();
    }

    // Applies the persisted value at startup: no history exists yet, so no M13 message.
    public void LoadPerDisplayUndo(bool value)
    {
        _loadingPerDisplayUndo = true;
        try { PerDisplayUndo = value; }
        finally { _loadingPerDisplayUndo = false; }
    }

    // The display that holds the toolbar (button clicks and the enable states use it).
    public string ToolbarDisplayId => _toolbarDisplayId?.Invoke() ?? string.Empty;

    public void ConfigureToolbarDisplay(Func<string> toolbarDisplayId)
    {
        ArgumentNullException.ThrowIfNull(toolbarDisplayId);
        _toolbarDisplayId = toolbarDisplayId;
        RefreshEnableStates();
    }

    public void NotifyToolbarDisplayChanged() => RefreshEnableStates();

    // Scenario 36: pictures on the whiteboard. The edit mode (select, move, resize) is not stored.
    public bool ImageEditing
    {
        get => _tool.ImageEditing;
        set => _tool.ImageEditing = value;
    }

    public void ConfigureImages(BoardImageService service, Func<IReadOnlyList<string>> pickFiles)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(pickFiles);
        _images = service;
        _pickImageFiles = pickFiles;
        AddImageCommand.NotifyCanExecuteChanged();
    }

    // Returns true when at least one picture was added. The status shows the result either way.
    public async Task<bool> AddImagesAsync()
    {
        if (_images is null || _pickImageFiles is null) { return false; }
        var files = _pickImageFiles();
        if (files.Count == 0) { return false; }
        var result = await _images.AddAsync(files);
        ExportStatus = result.Message;
        return result.Added > 0;
    }

    private bool CanAddImage() => _images is not null && IsBoardVisible && !_interactionLocked;

    [RelayCommand(CanExecute = nameof(CanAddImage))]
    private Task AddImage() => AddImagesAsync();

    partial void OnShapeSelectionEnabledChanged(bool value)
    {
        if (!value && CurrentTool == Tool.Select)
        {
            SelectTool(Tool.Arrow);
        }
    }

    [ObservableProperty]
    public partial bool IsDimmed { get; set; }

    [ObservableProperty]
    public partial bool IsCollapsed { get; set; }

    // Scenario 34: while a whiteboard is visible, Undo, Redo and Clear all act on the board's own
    // history and marks, whatever the per-display setting says.
    private bool BoardActive => _board is { IsVisible: true };

    public bool IsBoardVisible => BoardActive;

    public string BoardColor
    {
        get => _board?.Color ?? WhiteboardController.DefaultColor;
        set { if (_board is not null) { _board.Color = value; } }
    }

    public bool CanUndo => BoardActive ? _board!.Undo.CanUndoFor(_board.DisplayId!) : _undo.CanUndoFor(ToolbarDisplayId);

    public bool CanRedo => BoardActive ? _board!.Undo.CanRedoFor(_board.DisplayId!) : _undo.CanRedoFor(ToolbarDisplayId);

    public bool HasShapes => BoardActive ? _board!.Store.ShapesFor(_board.DisplayId!).Count > 0
        : PerDisplayUndo ? _store.ShapesFor(ToolbarDisplayId).Count > 0 : _store.HasAnyShapes;

    [RelayCommand]
    private void SelectTool(Tool tool)
    {
        _tool.ImageEditing = false;
        _tool.CurrentTool = tool;
        CurrentTool = tool;
        ApplyStyle();
    }

    [RelayCommand]
    private void SelectColor(SwatchColor color)
    {
        _tool.ImageEditing = false;
        CurrentColor = color;
        ApplyStyle();
    }

    // Spec 3.2: style is fixed on a shape at creation - this only ever updates ToolController's
    // CURRENT style for the NEXT shape; already-committed shapes keep their own Style unchanged.
    // Tool options popup FR-5: Weight/FontSize + Opacity now come from the per-tool style store.
    private void ApplyStyle() => _tool.CurrentStyle = _styleStore.ToStyle(CurrentTool, CurrentColor);

    // Toolbar UI spec 4.3: Undo/Redo stay clickable even with nothing to do (icon dims instead of
    // disabling); Undo()/Redo() are already safe no-ops in that case (Scenario 4).
    [RelayCommand]
    private void Undo() => UndoOn(ToolbarDisplayId);

    [RelayCommand]
    private void Redo() => RedoOn(ToolbarDisplayId);

    [RelayCommand]
    private void ClearAll() => ClearOn(ToolbarDisplayId);

    // Shortcut path: the caller resolves the target display (pointer first, toolbar as fallback).
    // The display is ignored while per-display undo is off.
    public void UndoOn(string displayId)
    {
        if (BoardActive) { _board!.Undo.Undo(_board.DisplayId); }
        else { _undo.Undo(displayId); }
    }

    public void RedoOn(string displayId)
    {
        if (BoardActive) { _board!.Undo.Redo(_board.DisplayId); }
        else { _undo.Redo(displayId); }
    }

    public void ClearOn(string displayId)
    {
        if (BoardActive) { _board!.Undo.Execute(new ClearDisplayCommand(_board.Store, _board.DisplayId!)); }
        else if (PerDisplayUndo) { _undo.Execute(new ClearDisplayCommand(_store, displayId)); }
        else { _undo.Execute(new ClearAllCommand(_store)); }
    }

    // Spec 3.15: a display that shows the board is exported as the board color plus its marks, with no capture.
    private (IReadOnlyList<Shape> Shapes, string? Board) ExportSurface(DisplayInfo display) =>
        BoardActive && _board!.DisplayId == display.Id
            ? (_board.Store.ShapesFor(display.Id), _board.Color)
            : (_store.ShapesFor(display.Id), null);

    [RelayCommand]
    private void ToggleClickThrough() => _mode.Handle(ModeEvent.ToggleClickThrough);

    [RelayCommand]
    private void ToggleLayout() => Layout = Layout == ToolbarLayout.Horizontal ? ToolbarLayout.Vertical : ToolbarLayout.Horizontal;

    // Roadmap Scenario 15: mouse activity over the toolbar while ClickThroughWithToolbar is active
    // keeps it expanded and restarts the idle-to-collapse countdown; a no-op in every other state.
    public void NotifyActivity()
    {
        if (_interactionLocked || _mode.Current != AppMode.ClickThroughWithToolbar)
        {
            return;
        }

        IsDimmed = false;
        IsCollapsed = false;
        _idleTimer.Restart();
    }

    public void SetInteractionLocked(bool locked)
    {
        if (_interactionLocked == locked) { return; }
        _interactionLocked = locked;
        SaveScreenshotCommand.NotifyCanExecuteChanged();
        CopyScreenshotCommand.NotifyCanExecuteChanged();
        AddImageCommand.NotifyCanExecuteChanged();
        if (locked) { _idleTimer.Stop(); }
        else if (_mode.Current == AppMode.ClickThroughWithToolbar) { _idleTimer.Restart(); }
    }

    // Dims immediately on entering ClickThroughWithToolbar (Spec 3.5); the idle timer then
    // collapses it to a dot after CollapseIdleMilliseconds of no activity.
    private void OnModeChanged()
    {
        IsClickThroughOn = _mode.Current is AppMode.Background or AppMode.ClickThroughWithToolbar;

        if (_mode.Current == AppMode.ClickThroughWithToolbar)
        {
            IsDimmed = true;
            if (!_interactionLocked) { _idleTimer.Restart(); }
        }
        else
        {
            IsDimmed = false;
            IsCollapsed = false;
            _idleTimer.Stop();
        }
    }

    [RelayCommand]
    private void HideToolbar() => _mode.Handle(ModeEvent.HideToolbar);

    [RelayCommand]
    private void Quit()
    {
        if (QuitRequested is { } quit) { quit(); }
        else { Application.Current.Shutdown(); }
    }

    public event Action? QuitRequested;

    public event Action? SettingsRequested;
    public event Action? RefreshBackgroundRequested;

    [RelayCommand(CanExecute = nameof(CanChangeBackground))]
    private void ToggleFrozenBackground()
    {
        if (LiveBackground) { return; }
        FrozenBackground = !FrozenBackground;
    }

    [RelayCommand(CanExecute = nameof(CanChangeBackground))]
    private void RefreshBackground()
    {
        if (!LiveBackground) { RefreshBackgroundRequested?.Invoke(); }
    }

    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();

    // Copy screenshot (Scenario 33) shares Save's enable rules.
    private bool CanSaveScreenshot() => IsExportAvailable && !IsExporting && !_interactionLocked;

    [RelayCommand(CanExecute = nameof(CanSaveScreenshot))]
    private async Task SaveScreenshot()
    {
        if (_exportService is null || _exportDisplay is null) { return; }
        IsExporting = true;
        ExportStatus = "Saving screenshot...";
        try
        {
            var display = _exportDisplay();
            var (shapes, board) = ExportSurface(display);
            var result = await _exportService.SaveAsync(display, shapes, boardBackground: board);
            ExportStatus = result.Success ? $"Saved: {result.Path}" : result.Cancelled ? "Export cancelled." : $"Export failed: {result.Error}";
        }
        catch (Exception exception) { ExportStatus = $"Export failed: {exception.Message}"; }
        finally { IsExporting = false; }
    }

    public const string ScreenshotCopiedMessage = "Screenshot copied to the clipboard.";

    [RelayCommand(CanExecute = nameof(CanSaveScreenshot))]
    private async Task CopyScreenshot()
    {
        if (_exportService is null || _exportDisplay is null) { return; }
        IsExporting = true;
        ExportStatus = "Copying screenshot...";
        try
        {
            var display = _exportDisplay();
            var (shapes, board) = ExportSurface(display);
            var result = await _exportService.CopyAsync(display, shapes, boardBackground: board);
            ExportStatus = result.Success ? ScreenshotCopiedMessage : result.Cancelled ? "Copy cancelled." : CopyFailedMessage(result.Error);
        }
        catch (Exception exception) { ExportStatus = CopyFailedMessage(exception.Message); }
        finally { IsExporting = false; }
    }

    // M11.
    private static string CopyFailedMessage(string? reason) => $"Couldn't copy the screenshot: {reason?.TrimEnd('.')}.";

    private void RefreshEnableStates()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(HasShapes));
    }
}

