using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Domain.Displays;

namespace Drona.Wpf.Settings;

public sealed record BoardDisplayChoice(string Id, string Label);

public sealed record BoardColorPreset(string Name, string Hex);

// Settings > Whiteboard (Scenario 34): pick a display, open or close the board, change its color.
public sealed partial class WhiteboardSettingsViewModel : ObservableObject
{
    public static readonly IReadOnlyList<BoardColorPreset> Presets =
    [
        new("White", "#FFFFFF"),
        new("Cream", "#FFF8E7"),
        new("Chalkboard", "#1F3D2B"),
        new("Black", "#000000"),
    ];

    private readonly WhiteboardController? _board;
    private readonly IDisplayService _displays;
    private readonly Func<string> _toolbarDisplayId;
    private readonly Func<string, string?> _pickColor;
    private readonly Func<Task<bool>>? _addImages;

    public WhiteboardSettingsViewModel(WhiteboardController? board, IDisplayService displays,
        Func<string>? toolbarDisplayId = null, Func<string, string?>? pickColor = null, Func<Task<bool>>? addImages = null)
    {
        _board = board;
        _displays = displays;
        _toolbarDisplayId = toolbarDisplayId ?? (() => string.Empty);
        _pickColor = pickColor ?? NativeColorPicker.Pick;
        _addImages = addImages;
        if (_board is not null) { _board.Changed += (_, _) => OnBoardChanged(); }
        Refresh();
    }

    public bool IsAvailable => _board is not null;

    public IReadOnlyList<BoardColorPreset> ColorPresets => Presets;

    [ObservableProperty]
    public partial IReadOnlyList<BoardDisplayChoice> Displays { get; set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenBoardCommand))]
    public partial BoardDisplayChoice? SelectedDisplay { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    public bool IsBoardOpen => _board?.IsOpen == true;

    public string BoardColor => _board?.Color ?? WhiteboardController.DefaultColor;

    // Raised after the board opened or moved to a display, so the app can bring the toolbar along.
    public event Action<string>? BoardOpened;

    // Rebuilds the monitor list (primary first, as the display service orders it) and keeps a valid selection.
    public void Refresh()
    {
        var toolbarId = _toolbarDisplayId();
        var all = _displays.GetDisplays();
        Displays = all.Select(display => new BoardDisplayChoice(display.Id, Label(display, toolbarId, all.Count))).ToArray();
        SelectedDisplay = Displays.FirstOrDefault(choice => choice.Id == SelectedDisplay?.Id)
            ?? Displays.FirstOrDefault(choice => choice.Id == _board?.DisplayId)
            ?? Displays.FirstOrDefault(choice => choice.Id == toolbarId)
            ?? Displays.FirstOrDefault();
        OnBoardChanged();
    }

    private static string Label(DisplayInfo display, string toolbarId, int count)
    {
        var hints = new List<string>();
        if (display.IsPrimary) { hints.Add("Primary"); }
        if (display.Id == toolbarId && count > 1) { hints.Add("Toolbar is here"); }
        return hints.Count == 0 ? display.Name : $"{display.Name} ({string.Join(", ", hints)})";
    }

    private bool CanOpen() => IsAvailable && SelectedDisplay is not null;

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void OpenBoard()
    {
        if (_board is null || SelectedDisplay is null) { return; }
        if (!_board.Open(SelectedDisplay.Id))
        {
            Status = "That display is no longer connected. Pick another one.";
            Refresh();
            return;
        }

        Status = string.Empty;
        BoardOpened?.Invoke(SelectedDisplay.Id);
    }

    [RelayCommand]
    private void CloseBoard() => _board?.Close();

    // Raised after at least one picture was added, so the app can close Settings and let the user place it.
    public event Action? ImagesAdded;

    private bool CanAddImage() => _addImages is not null && _board is { IsVisible: true };

    [RelayCommand(CanExecute = nameof(CanAddImage))]
    private async Task AddImage()
    {
        if (_addImages is not null && await _addImages()) { ImagesAdded?.Invoke(); }
    }

    [RelayCommand]
    private void ChooseColor()
    {
        if (_board is null) { return; }
        if (_pickColor(_board.Color) is { } picked) { _board.Color = picked; }
    }

    [RelayCommand]
    private void ApplyPreset(string hex)
    {
        if (_board is not null) { _board.Color = hex; }
    }

    private void OnBoardChanged()
    {
        OnPropertyChanged(nameof(IsBoardOpen));
        OnPropertyChanged(nameof(BoardColor));
        AddImageCommand.NotifyCanExecuteChanged();
    }
}
