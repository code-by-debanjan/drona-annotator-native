using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drona.Core.Application;
using Drona.Core.Domain.History;
using CoreStyle = Drona.Core.Domain.Style.Style;
using SwatchColor = Drona.Core.Domain.Style.SwatchColor;

namespace Drona.Wpf.Toolbar;

// Spec 3.5/Roadmap Scenario 10: the toolbar's state and actions. Undo/Redo/ClearAll act on the one
// global UndoCoordinator/DisplayCanvasStore shared by every overlay (Spec 3.3/D5) - there is no
// per-display toolbar state.
public sealed partial class ToolbarViewModel : ObservableObject
{
    private readonly ToolController _tool;
    private readonly UndoCoordinator _undo;
    private readonly DisplayCanvasStore _store;
    private readonly ModeController _mode;

    public ToolbarViewModel(ToolController tool, UndoCoordinator undo, DisplayCanvasStore store, ModeController mode)
    {
        _tool = tool;
        _undo = undo;
        _store = store;
        _mode = mode;

        CurrentTool = tool.CurrentTool;

        // Snapshot BEFORE assigning any of the properties below: each assignment's OnXChanged
        // hook calls ApplyStyle(), which reassigns tool.CurrentStyle - reading the live
        // tool.CurrentStyle again partway through would pick up those in-progress, partially
        // clamped values instead of the real original style.
        var initialStyle = tool.CurrentStyle;
        CurrentColor = initialStyle.Color;
        Weight = initialStyle.Weight;
        FontSize = initialStyle.FontSize;
        OpacityPercent = initialStyle.Opacity * 100.0;
        IsClickThroughOn = mode.Current is AppMode.Background or AppMode.ClickThroughWithToolbar;

        _undo.Changed += (_, _) => RefreshEnableStates();
        _store.Changed += (_, _) => RefreshEnableStates();
        _mode.ModeChanged += (_, _) => IsClickThroughOn = _mode.Current is AppMode.Background or AppMode.ClickThroughWithToolbar;
    }

    [ObservableProperty]
    public partial Tool CurrentTool { get; set; }

    [ObservableProperty]
    public partial SwatchColor CurrentColor { get; set; }

    // Spec 3.5/Roadmap Scenario 11: Weight (1-20) and FontSize (14-72) are independent, each
    // remembered across tool changes; the toolbar's single "primary" slider edits whichever one
    // applies to the current tool (PrimarySliderValue/Minimum/Maximum/Label below).
    [ObservableProperty]
    public partial double Weight { get; set; }

    [ObservableProperty]
    public partial double FontSize { get; set; }

    // Stored as a percent (10-100) to match the slider/readout directly; converted to the 0.10-1.0
    // fraction Style.Create expects only when building the style.
    [ObservableProperty]
    public partial double OpacityPercent { get; set; }

    [ObservableProperty]
    public partial bool IsClickThroughOn { get; set; }

    public bool IsTextToolActive => CurrentTool == Tool.Text;

    public double PrimarySliderMinimum => IsTextToolActive ? 14 : 1;

    public double PrimarySliderMaximum => IsTextToolActive ? 72 : 20;

    public string PrimarySliderLabel => IsTextToolActive ? "Font size" : "Weight";

    public double PrimarySliderValue
    {
        get => IsTextToolActive ? FontSize : Weight;
        set
        {
            if (IsTextToolActive)
            {
                FontSize = value;
            }
            else
            {
                Weight = value;
            }
        }
    }

    public bool CanUndo => _undo.CanUndo;

    public bool CanRedo => _undo.CanRedo;

    public bool HasShapes => _store.HasAnyShapes;

    [RelayCommand]
    private void SelectTool(Tool tool)
    {
        _tool.CurrentTool = tool;
        CurrentTool = tool;
        OnPropertyChanged(nameof(IsTextToolActive));
        OnPropertyChanged(nameof(PrimarySliderMinimum));
        OnPropertyChanged(nameof(PrimarySliderMaximum));
        OnPropertyChanged(nameof(PrimarySliderLabel));
        OnPropertyChanged(nameof(PrimarySliderValue));
    }

    [RelayCommand]
    private void SelectColor(SwatchColor color)
    {
        CurrentColor = color;
        ApplyStyle();
    }

    partial void OnWeightChanged(double value)
    {
        ApplyStyle();
        OnPropertyChanged(nameof(PrimarySliderValue));
    }

    partial void OnFontSizeChanged(double value)
    {
        ApplyStyle();
        OnPropertyChanged(nameof(PrimarySliderValue));
    }

    partial void OnOpacityPercentChanged(double value) => ApplyStyle();

    // Spec 3.2: style is fixed on a shape at creation - this only ever updates ToolController's
    // CURRENT style for the NEXT shape; already-committed shapes keep their own Style unchanged.
    private void ApplyStyle() => _tool.CurrentStyle = CoreStyle.Create(CurrentColor, OpacityPercent / 100.0, Weight, FontSize);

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
    private void HideToolbar() => _mode.Handle(ModeEvent.HideToolbar);

    [RelayCommand]
    private void Quit() => Application.Current.Shutdown();

    [RelayCommand]
    private void OpenSettings()
    {
        // No SettingsWindow yet (Scenario 19).
    }

    [RelayCommand]
    private void SaveScreenshot()
    {
        // No export service yet (Scenario 23/24).
    }

    private void RefreshEnableStates()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(HasShapes));
    }
}

