using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drona.Core.Abstractions;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Input;
using Drona.Wpf.Composition;

namespace Drona.Wpf.Settings;

public sealed partial class ShortcutRow : ObservableObject
{
    public ShortcutRow(AppAction action) => Action = action;
    public AppAction Action { get; }
    public string Name => Action switch
    {
        AppAction.ToolArrow => "Arrow", AppAction.ToolRectangle => "Rectangle", AppAction.ToolEllipse => "Ellipse",
        AppAction.ToolPen => "Pen", AppAction.ToolText => "Text", AppAction.ToolSelect => "Eraser",
        AppAction.DeleteSelected => "Delete selected", AppAction.ClearAll => "Clear all",
        AppAction.ToggleLayout => "Switch layout", AppAction.ToggleFrozenBackground => "Freeze background",
        AppAction.RefreshBackground => "Refresh background", AppAction.ExitDrawing => "Exit drawing",
        AppAction.ToggleClickThrough => "Hide annotations", AppAction.QuickAnnotate => "Quick annotate",
        AppAction.OpenSettings => "Settings", >= AppAction.SelectColor1 and <= AppAction.SelectColor8 => $"Color {(int)Action - (int)AppAction.SelectColor1 + 1}",
        _ => Action.ToString(),
    };
    public string Scope => Action == AppAction.OpenSettings ? "Drona only" : ShortcutScopes.For(Action).ToString();
    [ObservableProperty] public partial string Combo { get; set; } = "Unassigned";
}

public sealed partial class ShortcutEditorViewModel : ObservableObject, IDisposable
{
    private readonly ShortcutMap _map;
    private readonly IHotkeyService _hotkeys;
    private readonly ShortcutBindingCoordinator _bindings;
    private ShortcutRow? _pendingRow;
    private AppAction? _duplicate;

    public ShortcutEditorViewModel(ShortcutMap map, IHotkeyService hotkeys, ShortcutBindingCoordinator bindings)
    {
        _map = map;
        _hotkeys = hotkeys;
        _bindings = bindings;
        Rows = new ObservableCollection<ShortcutRow>(Enum.GetValues<AppAction>().Where(action => action != AppAction.DeleteSelected).Select(action => new ShortcutRow(action)));
        Refresh();
        _map.Changed += OnMapChanged;
    }

    public ObservableCollection<ShortcutRow> Rows { get; }
    [ObservableProperty] public partial ShortcutRow? RecordingRow { get; set; }
    [ObservableProperty] public partial string Status { get; set; } = string.Empty;
    [ObservableProperty] public partial bool HasConflict { get; set; }

    [RelayCommand]
    public void BeginRecording(ShortcutRow row)
    {
        Cancel();
        _hotkeys.SuspendAll();
        RecordingRow = row;
        Status = $"Recording {row.Name}...";
    }

    public void Capture(KeyCombo combo)
    {
        if (RecordingRow is not { } row) { return; }
        EndRecording();
        var validation = ShortcutValidator.Validate(row.Action, combo, _map, WindowsReservedShortcuts.IsReserved);
        if (validation.Kind == ShortcutValidationKind.Reserved)
        {
            Status = $"{combo} is reserved by Windows. Choose another shortcut.";
        }
        else if (validation.Kind == ShortcutValidationKind.Duplicate)
        {
            _pendingRow = row;
            _duplicate = validation.DuplicateOf;
            HasConflict = true;
            var owner = Rows.First(candidate => candidate.Action == _duplicate);
            Status = $"{combo} is assigned to {owner.Name}. Swap the shortcuts or cancel.";
        }
        else
        {
            ShowResult(_bindings.Set(row.Action, combo));
        }
    }

    [RelayCommand]
    private void Swap()
    {
        if (_pendingRow is null || _duplicate is null) { return; }
        var result = _bindings.Swap(_pendingRow.Action, _duplicate.Value);
        Cancel();
        ShowResult(result);
    }

    [RelayCommand]
    public void Cancel()
    {
        EndRecording();
        _pendingRow = null;
        _duplicate = null;
        HasConflict = false;
        Status = string.Empty;
    }

    private void EndRecording()
    {
        if (RecordingRow is null) { return; }
        RecordingRow = null;
        _hotkeys.ResumeAll();
    }

    [RelayCommand]
    private void Clear(ShortcutRow row)
    {
        Cancel();
        ShowResult(_bindings.Set(row.Action, null));
    }

    [RelayCommand]
    private void Reset()
    {
        Cancel();
        ShowResult(_bindings.ResetDefaults());
    }

    private void ShowResult(HotkeyResult result) => Status = result == HotkeyResult.Ok
        ? string.Empty : "Windows could not register this shortcut. The previous binding was kept.";

    private void OnMapChanged(object? sender, EventArgs e) => Refresh();
    private void Refresh()
    {
        foreach (var row in Rows) { row.Combo = _map.Get(row.Action)?.ToString() ?? "Unassigned"; }
    }
    public void Dispose()
    {
        Cancel();
        _map.Changed -= OnMapChanged;
    }
}