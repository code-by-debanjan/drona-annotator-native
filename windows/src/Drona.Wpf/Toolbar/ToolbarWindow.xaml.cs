using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.Input;
using Drona.Core.Domain.Style;
using ToolEnum = Drona.Core.Application.Tool;

namespace Drona.Wpf.Toolbar;

// Spec 3.5/5.4.6: a separate, always-interactive window - never click-through - with a drag handle,
// 5 tool buttons, 8 swatches and the action buttons. Styling is a temporary placeholder (Roadmap
// Scenario 10's own wording) until Drona.Wpf/Themes exists (Scenario 18).
public partial class ToolbarWindow : Window
{
    private static readonly (ToolEnum Tool, string Label, AppAction Action)[] Tools =
    [
        (ToolEnum.Arrow, "\u2197", AppAction.ToolArrow),
        (ToolEnum.Rectangle, "\u25ad", AppAction.ToolRectangle),
        (ToolEnum.Ellipse, "\u25cb", AppAction.ToolEllipse),
        (ToolEnum.Pen, "\u270e", AppAction.ToolPen),
        (ToolEnum.Text, "T", AppAction.ToolText),
    ];

    private readonly IWindowController _controller;

    public ToolbarWindow(ToolbarViewModel viewModel, IWindowController controller, DisplayInfo primaryDisplay)
    {
        InitializeComponent();
        _controller = controller;
        DataContext = viewModel;

        Left = (primaryDisplay.Bounds.X / primaryDisplay.Scale) + 24;
        Top = (primaryDisplay.Bounds.Y / primaryDisplay.Scale) + 24;

        BuildContent(viewModel);
        SourceInitialized += OnSourceInitialized;
    }

    public nint Hwnd { get; private set; }

    public void BringToFront() => _controller.BringToFront(Hwnd, OverlayLayer.Toolbar);

    private void BuildContent(ToolbarViewModel viewModel)
    {
        RootPanel.Children.Add(MakeDragHandle());

        foreach (var (tool, label, action) in Tools)
        {
            var button = MakeButton(label, Shortcut(action));
            button.Command = viewModel.SelectToolCommand;
            button.CommandParameter = tool;
            AutomationProperties.SetName(button, $"Tool: {tool}");
            RootPanel.Children.Add(button);
        }

        foreach (var swatch in Swatches.All)
        {
            RootPanel.Children.Add(MakeSwatchButton(viewModel, swatch));
        }

        AddAction(viewModel.UndoCommand, "\u21b6", "Undo", AppAction.Undo);
        AddAction(viewModel.RedoCommand, "\u21b7", "Redo", AppAction.Redo);
        AddAction(viewModel.ClearAllCommand, "\U0001F5D1", "Clear all", AppAction.ClearAll);
        AddAction(viewModel.SaveScreenshotCommand, "\U0001F4BE", "Save screenshot", null);
        AddAction(viewModel.ToggleClickThroughCommand, "\U0001F441", "Toggle click-through", AppAction.ToggleClickThrough);

        var freezeBackground = MakeButton("\u2744", null);
        freezeBackground.IsEnabled = false; // Spec 3.5/Roadmap Scenario 10: wired in Scenario 25
        AutomationProperties.SetName(freezeBackground, "Freeze background (coming soon)");
        RootPanel.Children.Add(freezeBackground);

        AddAction(viewModel.OpenSettingsCommand, "\u2699", "Settings", AppAction.OpenSettings);
        AddAction(viewModel.HideToolbarCommand, "\u2014", "Hide toolbar", null);
        AddAction(viewModel.QuitCommand, "\u2715", "Quit", null);
    }

    private void AddAction(ICommand command, string label, string name, AppAction? action)
    {
        var button = MakeButton(label, action is { } a ? Shortcut(a) : null);
        button.Command = command;
        AutomationProperties.SetName(button, name);
        RootPanel.Children.Add(button);
    }

    private static UIElement MakeDragHandle()
    {
        var handle = new Border
        {
            Width = 16,
            Background = new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)),
            Margin = new Thickness(0, 0, 6, 0),
            Cursor = Cursors.SizeAll,
        };
        AutomationProperties.SetName(handle, "Drag toolbar");
        handle.MouseLeftButtonDown += OnDragHandleMouseDown;
        return handle;
    }

    private static void OnDragHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed && Window.GetWindow((DependencyObject)sender) is { } window)
        {
            window.DragMove();
        }
    }

    private static Button MakeButton(string label, string? shortcut)
    {
        var button = new Button
        {
            Content = label,
            Margin = new Thickness(2, 0, 0, 0),
            MinWidth = 28,
            MinHeight = 28,
        };
        if (shortcut is not null)
        {
            button.ToolTip = shortcut;
        }

        return button;
    }

    private static Button MakeSwatchButton(ToolbarViewModel viewModel, SwatchColor swatch)
    {
        var button = new Button
        {
            Width = 20,
            Height = 20,
            Margin = new Thickness(2, 0, 0, 0),
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(swatch.Hex)),
            Command = viewModel.SelectColorCommand,
            CommandParameter = swatch,
            ToolTip = swatch.DefaultKey is { } key ? $"{swatch.Name} ({key})" : swatch.Name,
        };
        AutomationProperties.SetName(button, $"Color: {swatch.Name}");
        return button;
    }

    private static string? Shortcut(AppAction action) =>
        DefaultShortcuts.Windows.TryGetValue(action, out var combo) ? combo?.ToString() : null;

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        Hwnd = new WindowInteropHelper(this).Handle;
        _controller.Configure(Hwnd, OverlayLayer.Toolbar);
    }
}
