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
        CurrentColor = tool.CurrentStyle.Color;

        _undo.Changed += (_, _) => RefreshEnableStates();
        _store.Changed += (_, _) => RefreshEnableStates();
    }

    [ObservableProperty]
    public partial Tool CurrentTool { get; set; }

    [ObservableProperty]
    public partial SwatchColor CurrentColor { get; set; }

    public bool CanUndo => _undo.CanUndo;

    public bool CanRedo => _undo.CanRedo;

    public bool HasShapes => _store.HasAnyShapes;

    [RelayCommand]
    private void SelectTool(Tool tool)
    {
        _tool.CurrentTool = tool;
        CurrentTool = tool;
    }

    [RelayCommand]
    private void SelectColor(SwatchColor color)
    {
        var style = _tool.CurrentStyle;
        _tool.CurrentStyle = CoreStyle.Create(color, style.Opacity, style.Weight, style.FontSize);
        CurrentColor = color;
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo() => _undo.Undo();

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo() => _undo.Redo();

    [RelayCommand(CanExecute = nameof(HasShapes))]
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
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        ClearAllCommand.NotifyCanExecuteChanged();
    }
}
