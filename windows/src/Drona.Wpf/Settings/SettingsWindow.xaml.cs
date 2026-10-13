using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Drona.Core.Abstractions;
using Drona.Core.Application.Settings;
using Drona.Windows.Interop.Startup;
using Drona.Core.Domain.Displays;
using Drona.Wpf.Toolbar;

namespace Drona.Wpf.Settings;

public partial class SettingsWindow : Window
{
    private readonly IWindowController _controller;
    private readonly IDisplayService _displays;
    private readonly Window _toolbar;
    private readonly nint _previousForeground;

    public SettingsWindow(ToolbarViewModel toolbar, ShortcutEditorViewModel shortcuts, Window owner,
        IWindowController controller, IDisplayService displays, AboutViewModel? about = null, IStartupService? startup = null,
        WhiteboardSettingsViewModel? whiteboard = null)
    {
        InitializeComponent();
        Toolbar = toolbar;
        Shortcuts = shortcuts;
        About = about ?? new AboutViewModel();
        Whiteboard = whiteboard ?? new WhiteboardSettingsViewModel(null, displays);
        General = new GeneralSettingsViewModel(startup ?? StartupServiceFactory.Create());
        Icon = AppIdentity.LoadIcon();
        _controller = controller;
        _displays = displays;
        _toolbar = owner;
        _previousForeground = controller.GetForegroundWindow();
        Owner = owner;
        DataContext = this;
        ResetIcon.Content = ToolbarIcons.Undo();
        PositionOnToolbarDisplay();
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            controller.Configure(handle, OverlayLayer.Dialog);
            controller.SetActivatable(handle, true);
        };
        Loaded += (_, _) => Sections.Focus();
        Activated += (_, _) =>
        {
            General.Refresh();
            Whiteboard.Refresh();
        };
        Sections.SelectionChanged += (_, args) =>
        {
            if (ReferenceEquals(args.Source, Sections))
            {
                Shortcuts.Cancel();
                if (ReferenceEquals(Sections.SelectedItem, GeneralTab)) { General.Refresh(); }
            }
        };
        PreviewKeyDown += OnPreviewKeyDown;
        Deactivated += (_, _) => Shortcuts.Cancel();
        Closed += (_, _) =>
        {
            Shortcuts.Cancel();
            controller.RestoreForegroundWindow(_previousForeground);
        };
    }

    public ToolbarViewModel Toolbar { get; }
    public ShortcutEditorViewModel Shortcuts { get; }
    public AboutViewModel About { get; }
    public WhiteboardSettingsViewModel Whiteboard { get; }
    public GeneralSettingsViewModel General { get; }
    public void SelectAbout() => Sections.SelectedItem = AboutTab;

    public void PositionOnToolbarDisplay()
    {
        var point = _toolbar.PointToScreen(new Point(_toolbar.ActualWidth / 2, _toolbar.ActualHeight / 2));
        var displays = _displays.GetDisplays();
        var display = displays.FirstOrDefault(candidate => Contains(candidate.Bounds, point)) ?? displays.First(candidate => candidate.IsPrimary);
        var availableWidth = display.Bounds.Width / display.Scale;
        var availableHeight = display.Bounds.Height / display.Scale;
        MinWidth = Math.Min(560, availableWidth);
        MinHeight = Math.Min(420, availableHeight);
        Width = Math.Min(680, availableWidth);
        Height = Math.Min(500, availableHeight);
        Left = display.Bounds.X / display.Scale + (availableWidth - Width) / 2;
        Top = display.Bounds.Y / display.Scale + (availableHeight - Height) / 2;
    }

    private static bool Contains(PixelRect rectangle, Point point) => point.X >= rectangle.X && point.X < rectangle.X + rectangle.Width
        && point.Y >= rectangle.Y && point.Y < rectangle.Y + rectangle.Height;

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (About.IsPreviewVisible) { About.ClosePreviewCommand.Execute(null); }
            else if (Shortcuts.RecordingRow is not null || Shortcuts.HasConflict) { Shortcuts.Cancel(); }
            else { Close(); }
            e.Handled = true;
            return;
        }
        if (Shortcuts.RecordingRow is null) { return; }
        if (ShortcutRecorder.ReadCombo(e) is { } combo) { Shortcuts.Capture(combo); }
        e.Handled = true;
    }

    public void BringToFront() => _controller.BringToFront(new WindowInteropHelper(this).Handle, OverlayLayer.Dialog);
}