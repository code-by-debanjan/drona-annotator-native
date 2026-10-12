using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drona.Core.Application;
using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Application.Settings;
using Drona.Core.Domain.History;
using SwatchColor = Drona.Core.Domain.Style.SwatchColor;
using ThemeMode = Drona.Core.Application.Settings.ThemeMode;

namespace Drona.Wpf.Toolbar;

// Spec 3.5/Roadmap Scenario 10: the toolbar's state and actions. Undo/Redo/ClearAll act on the one
// global UndoCoordinator/DisplayCanvasStore shared by every overlay (Spec 3.3/D5) - there is no
// per-display toolbar state.
public sealed partial class ToolbarViewModel : ObservableObject
{
    // Spec appendix C design tokens: motion.timersMs.collapseIdle.
    private const int CollapseIdleMilliseconds = 4000;

    private readonly ToolController _tool;
    private readonly UndoCoordinator _undo;
    private readonly DisplayCanvasStore _store;
    private readonly ModeController _mode;
    private readonly IIdleTimer _idleTimer;
    private readonly ToolStyleStore _styleStore;
    private bool _interactionLocked;
    private ExportService? _exportService;
    private Func<DisplayInfo>? _exportDisplay;

    public ToolbarViewModel(ToolController tool, UndoCoordinator undo, DisplayCanvasStore store, ModeController mode, IIdleTimer? idleTimer = null, ToolStyleStore? styleStore = null)
    {
        _tool = tool;
        _undo = undo;
        _store = store;
        _mode = mode;
        _idleTimer = idleTimer ?? new DispatcherIdleTimer(TimeSpan.FromMilliseconds(CollapseIdleMilliseconds));
        _idleTimer.Elapsed += (_, _) =>
        {
            if (!_interactionLocked) { IsCollapsed = true; }
        };
        _styleStore = styleStore ?? new ToolStyleStore();

        CurrentTool = tool.CurrentTool;
        CurrentColor = tool.CurrentStyle.Color;
        EraserMode = tool.EraserMode;
        IsClickThroughOn = mode.Current is AppMode.Background or AppMode.ClickThroughWithToolbar;
        ApplyStyle();

        _undo.Changed += (_, _) => RefreshEnableStates();
        _store.Changed += (_, _) => RefreshEnableStates();
        _mode.ModeChanged += (_, _) => OnModeChanged();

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

    [ObservableProperty]
    public partial bool ShapeSelectionEnabled { get; set; }

    [ObservableProperty]
    public partial EraserMode EraserMode { get; set; }

    partial void OnEraserModeChanged(EraserMode value) => _tool.EraserMode = value;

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

    public bool CanUndo => _undo.CanUndo;

    public bool CanRedo => _undo.CanRedo;

    public bool HasShapes => _store.HasAnyShapes;

    [RelayCommand]
    private void SelectTool(Tool tool)
    {
        _tool.CurrentTool = tool;
        CurrentTool = tool;
        ApplyStyle();
    }

    [RelayCommand]
    private void SelectColor(SwatchColor color)
    {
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
    private void Undo() => _undo.Undo();

    [RelayCommand]
    private void Redo() => _undo.Redo();

    [RelayCommand]
    private void ClearAll() => _undo.Execute(new ClearAllCommand(_store));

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

    [RelayCommand]
    private void ToggleFrozenBackground() => FrozenBackground = !FrozenBackground;

    [RelayCommand]
    private void RefreshBackground() => RefreshBackgroundRequested?.Invoke();

    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();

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
            var result = await _exportService.ExportAsync(display, _store.ShapesFor(display.Id));
            ExportStatus = result.Success ? $"Saved: {result.Path}" : result.Cancelled ? "Export cancelled." : $"Export failed: {result.Error}";
        }
        catch (Exception exception) { ExportStatus = $"Export failed: {exception.Message}"; }
        finally { IsExporting = false; }
    }

    private void RefreshEnableStates()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(HasShapes));
    }
}

