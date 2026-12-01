using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Application.Settings;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Wpf.Toolbar;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Toolbar;

public class ToolbarWindowTests
{
    private sealed class FakeDisplayService : IDisplayService
    {
        public IReadOnlyList<DisplayInfo> Displays { get; set; }

        public FakeDisplayService(DisplayInfo display) => Displays = [display];

        public IReadOnlyList<DisplayInfo> GetDisplays() => Displays;

        public event EventHandler? DisplaysChanged { add { } remove { } }
    }

    private static ToolbarWindow MakeWindow(IWindowController controller, DisplayInfo display) =>
        new(MakeViewModel(), controller, display, new ToolbarGate(), new ToolOptionsController(new ToolbarGate()), new ToolStyleStore(), new FakeDisplayService(display));
    private sealed class RecordingWindowController : IWindowController
    {
        public List<(nint Hwnd, OverlayLayer Layer)> Configured { get; } = [];

        public List<(nint Hwnd, bool Enabled)> ClickThroughCalls { get; } = [];
        public List<(nint Hwnd, bool Activatable)> ActivatableCalls { get; } = [];

        public List<(nint Hwnd, OverlayLayer Layer)> BroughtToFront { get; } = [];

        public void Configure(nint hwnd, OverlayLayer layer) => Configured.Add((hwnd, layer));

        public void SetBounds(nint hwnd, DisplayInfo display)
        {
        }

        public void SetClickThrough(nint hwnd, bool enabled) => ClickThroughCalls.Add((hwnd, enabled));

        public void SetActivatable(nint hwnd, bool activatable)
        {
            ActivatableCalls.Add((hwnd, activatable));
        }

        public void BringToFront(nint hwnd, OverlayLayer layer) => BroughtToFront.Add((hwnd, layer));

        public IDisposable ExcludeFromCapture(nint hwnd) => throw new NotSupportedException();

        public nint GetForegroundWindow() => nint.Zero;

        public void RestoreForegroundWindow(nint hwnd)
        {
        }
    }

    private static ToolbarViewModel MakeViewModel() =>
        new(new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24)), new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new NoopModeEffects()));

    [WpfFact]
    public void Eraser_context_menu_has_two_modes_with_an_exclusive_leading_check()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var model = MakeViewModel();
        model.ShapeSelectionEnabled = true;
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), display, gate,
            new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display));
        try
        {
            window.Show();
            var eraser = FindButtons(window).Single(button => AutomationProperties.GetName(button) == "Tool: Eraser");
            var items = eraser.ContextMenu!.Items.Cast<MenuItem>().ToArray();
            Assert.Equal(new[] { "Erase by Shape", "Erase by Pixel" }, items.Select(item => item.Header));
            Assert.All(items, item => Assert.True(item.IsCheckable));
            Assert.True(items[0].IsChecked);
            Assert.False(items[1].IsChecked);
            items[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.Equal(EraserMode.Pixel, model.EraserMode);
            Assert.False(items[0].IsChecked);
            Assert.True(items[1].IsChecked);
            items[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.True(items[1].IsChecked);
            items[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.Equal(EraserMode.Shape, model.EraserMode);
            Assert.True(items[0].IsChecked);
            Assert.False(items[1].IsChecked);
        }
        finally { window.Close(); }
    }

    [WpfTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Select_tool_visibility_tracks_setting_without_restarting(bool initiallyEnabled)
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var model = MakeViewModel();
        model.ShapeSelectionEnabled = initiallyEnabled;
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), display, gate,
            new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display));
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var tools = FindButtons(window).OfType<RadioButton>()
                .Where(button => AutomationProperties.GetName(button).StartsWith("Tool: ")).ToList();
            var select = tools.Single(button => AutomationProperties.GetName(button) == "Tool: Eraser");
            Assert.Equal(initiallyEnabled ? Visibility.Visible : Visibility.Collapsed, select.Visibility);

            model.ShapeSelectionEnabled = true;
            Assert.True(select.IsVisible);
            Assert.Equal("Tool: Text", AutomationProperties.GetName(tools[tools.IndexOf(select) - 1]));
            select.IsChecked = true;
            Assert.Equal(Tool.Select, model.CurrentTool);

            model.ShapeSelectionEnabled = false;
            Assert.Equal(Visibility.Collapsed, select.Visibility);
            Assert.Equal(Tool.Arrow, model.CurrentTool);
            Assert.False(select.IsChecked);

            model.ShapeSelectionEnabled = true;
            Assert.True(select.IsVisible);
            Assert.Single(FindButtons(window), button => AutomationProperties.GetName(button) == "Tool: Eraser");
        }
        finally { window.Close(); }
    }

    private static string TooltipTitle(Button button) =>
        ((TextBlock)((StackPanel)((StackPanel)button.ToolTip).Children[0]).Children[0]).Text;

    // Roadmap Scenario 32: while the setting is On the Clear all tooltip reads "Clear this display".
    [WpfFact]
    public async Task Clear_all_tooltip_and_name_follow_the_per_display_setting()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var model = MakeViewModel();
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), display, gate,
            new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display));
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var clear = FindButtons(window).OfType<Button>().Single(button => button.Command == model.ClearAllCommand);
            Assert.Equal("Clear all", TooltipTitle(clear));
            Assert.Equal("Clear all", AutomationProperties.GetName(clear));

            model.PerDisplayUndo = true;
            Assert.Equal("Clear this display", TooltipTitle(clear));
            Assert.Equal("Clear this display", AutomationProperties.GetName(clear));

            model.PerDisplayUndo = false;
            Assert.Equal("Clear all", TooltipTitle(clear));
            Assert.Equal("Clear all", AutomationProperties.GetName(clear));
        }
        finally { window.Close(); }
    }

    // Roadmap Scenario 32: the toolbar's own display is the target of its buttons.
    [WpfFact]
    public void The_view_model_learns_the_display_that_holds_the_toolbar()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var model = MakeViewModel();
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), display, gate,
            new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display));
        try
        {
            Assert.Equal("primary", model.ToolbarDisplayId);
        }
        finally { window.Close(); }
    }

    // Roadmap Scenario 34: the board color button exists only while a whiteboard is visible.
    [WpfFact]
    public async Task The_board_color_button_and_the_clear_tooltip_follow_the_whiteboard()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var mode = new ModeController(new NoopModeEffects());
        var board = new WhiteboardController(mode, () => ["primary"]);
        var model = new ToolbarViewModel(new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24)), new UndoCoordinator(),
            new DisplayCanvasStore(), mode, whiteboard: board);
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), display, gate,
            new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display));
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var colorButton = FindButtons(window).OfType<Button>().Single(button => AutomationProperties.GetName(button) == "Board color");
            var clear = FindButtons(window).OfType<Button>().Single(button => button.Command == model.ClearAllCommand);
            Assert.Equal(Visibility.Collapsed, colorButton.Visibility);
            Assert.Equal("Clear all", TooltipTitle(clear));

            board.Open("primary");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.Equal(Visibility.Visible, colorButton.Visibility);
            Assert.Equal("Clear whiteboard", TooltipTitle(clear));
            Assert.Equal("Clear whiteboard", AutomationProperties.GetName(clear));

            board.Color = "#112233";
            var fill = (System.Windows.Media.SolidColorBrush)((System.Windows.Shapes.Ellipse)colorButton.Content).Fill;
            Assert.Equal(System.Windows.Media.Color.FromRgb(0x11, 0x22, 0x33), fill.Color);

            mode.Handle(ModeEvent.Escape);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.Equal(Visibility.Collapsed, colorButton.Visibility);
            Assert.Equal("Clear all", TooltipTitle(clear));
        }
        finally { window.Close(); }
    }

    // Roadmap Scenario 35 / C-LIVE-4: the snowflake and Refresh are disabled while Live background is on; the Freeze value is kept.
    // contract: C-LIVE-4
    [Fact]
    public void Live_background_disables_the_freeze_toggle_and_refresh_but_keeps_the_freeze_value()
    {
        var model = MakeViewModel();
        var refreshes = 0;
        model.RefreshBackgroundRequested += () => refreshes++;
        Assert.True(model.ToggleFrozenBackgroundCommand.CanExecute(null));
        Assert.True(model.RefreshBackgroundCommand.CanExecute(null));

        model.LiveBackground = true;
        model.ToggleFrozenBackgroundCommand.Execute(null);
        model.RefreshBackgroundCommand.Execute(null);

        Assert.False(model.ToggleFrozenBackgroundCommand.CanExecute(null));
        Assert.False(model.RefreshBackgroundCommand.CanExecute(null));
        Assert.True(model.FrozenBackground);
        Assert.Equal(0, refreshes);

        model.LiveBackground = false;
        model.ToggleFrozenBackgroundCommand.Execute(null);
        model.RefreshBackgroundCommand.Execute(null);

        Assert.False(model.FrozenBackground);
        Assert.Equal(1, refreshes);
    }

    // contract: C-LIVE-4
    [WpfFact]
    public async Task The_snowflake_is_disabled_with_the_live_background_tooltip_while_live_background_is_on()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var model = MakeViewModel();
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), display, gate, new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display));
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var snowflake = FindButtons(window).OfType<ToggleButton>().Single(button => AutomationProperties.GetName(button) == "Freeze background");
            Assert.True(snowflake.IsEnabled);

            model.LiveBackground = true;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.False(snowflake.IsEnabled);
            var texts = ((StackPanel)snowflake.ToolTip).Children.OfType<StackPanel>().SelectMany(row => row.Children.OfType<TextBlock>()).Select(text => text.Text);
            Assert.Contains("Live background is on", texts);
            Assert.True(ToolTipService.GetShowOnDisabled(snowflake));

            model.LiveBackground = false;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.True(snowflake.IsEnabled);
        }
        finally { window.Close(); }
    }

    // Roadmap Scenario 36: Add image and Move and resize images exist only while a whiteboard is visible.
    [WpfFact]
    public async Task The_image_buttons_follow_the_whiteboard_add_pictures_and_toggle_edit_mode()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var mode = new ModeController(new NoopModeEffects());
        var board = new WhiteboardController(mode, () => ["primary"]);
        var tool = new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24));
        var model = new ToolbarViewModel(tool, new UndoCoordinator(), new DisplayCanvasStore(), mode, whiteboard: board);
        model.ConfigureImages(
            new Drona.Wpf.Composition.BoardImageService(board, tool, new FakeDisplayService(display),
                path => Task.FromResult(new Drona.Core.Domain.Shapes.ImageAsset(Guid.NewGuid(), "logo.png", Drona.Core.Domain.Shapes.ImageKind.Raster, [1], 100, 50))),
            () => ["logo.png"]);
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), display, gate,
            new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display));
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var add = FindButtons(window).OfType<Button>().Single(button => AutomationProperties.GetName(button) == "Add image");
            var edit = FindButtons(window).OfType<ToggleButton>().Single(button => AutomationProperties.GetName(button) == "Move and resize images");
            Assert.Equal(Visibility.Collapsed, add.Visibility);
            Assert.Equal(Visibility.Collapsed, edit.Visibility);
            Assert.False(model.AddImageCommand.CanExecute(null));

            board.Open("primary");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.Equal(Visibility.Visible, add.Visibility);
            Assert.Equal(Visibility.Visible, edit.Visibility);
            Assert.True(add.Command.CanExecute(null));
            Assert.False(edit.IsChecked);

            await model.AddImageCommand.ExecuteAsync(null);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.Equal("Added logo.png.", model.ExportStatus);
            Assert.True(tool.ImageEditing);
            Assert.True(edit.IsChecked);

            model.SelectToolCommand.Execute(Tool.Pen);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.False(tool.ImageEditing);
            Assert.False(edit.IsChecked);

            mode.Handle(ModeEvent.Escape);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(Visibility.Collapsed, add.Visibility);
            Assert.Equal(Visibility.Collapsed, edit.Visibility);
        }
        finally { window.Close(); }
    }

    // Roadmap Scenario 34: the toolbar follows the whiteboard to its display.
    [WpfFact]
    public async Task The_toolbar_can_be_moved_to_the_whiteboards_display()
    {
        var primary = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var second = new DisplayInfo("second", "Second", new PixelRect(1920, 0, 1920, 1080), 1, false);
        var displays = new FakeDisplayService(primary) { Displays = [primary, second] };
        var model = MakeViewModel();
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), primary, gate,
            new ToolOptionsController(gate), model.StyleStore, displays);
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal("primary", model.ToolbarDisplayId);

            window.MoveToDisplay(second);

            Assert.Equal("second", model.ToolbarDisplayId);
        }
        finally { window.Close(); }
    }

    [WpfFact]
    public async Task Explicit_keyboard_entry_focuses_controls_and_close_has_a_focus_indicator()
    {
        var controller = new RecordingWindowController();
        var window = MakeWindow(controller, new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true));
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            window.FocusControls();
            Assert.Contains((window.Hwnd, true), controller.ActivatableCalls);
            Assert.True(window.IsKeyboardFocusWithin);
            Assert.Equal(System.Windows.Input.KeyboardNavigationMode.Cycle, System.Windows.Input.KeyboardNavigation.GetTabNavigation(window));
            var close = FindButtons(window).OfType<Button>().Single(button => AutomationProperties.GetName(button) == "Close");
            Assert.True(close.Focus());
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var ring = Assert.IsType<Border>(close.Template.FindName("FocusRing", close));
            Assert.Equal(Visibility.Visible, ring.Visibility);
            Assert.True(close.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next)));
            Assert.True(window.IsKeyboardFocusWithin);
            window.Hide();
            Assert.Contains((window.Hwnd, false), controller.ActivatableCalls);
        }
        finally { window.Close(); }
    }

    [WpfTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Hotplug_or_offscreen_toolbar_relocates_inside_primary_without_showing_hidden_ui(bool unplug)
    {
        var primary = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 640, 480), 1, true);
        var secondary = new DisplayInfo("secondary", "Secondary", new PixelRect(1920, 0, 1920, 1080), 1, false);
        var displays = new FakeDisplayService(secondary) { Displays = [primary, secondary] };
        var model = MakeViewModel();
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), secondary, gate,
            new ToolOptionsController(gate), model.StyleStore, displays);
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            window.Hide();
            if (unplug) { displays.Displays = [primary]; }
            else { window.Left = 9000; window.Top = -9000; }
            window.EnsureVisible();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.InRange(window.Left, 0, 640 - window.ActualWidth);
            Assert.InRange(window.Top, 0, 480 - window.ActualHeight);
            Assert.False(window.IsVisible);
            Assert.Equal(640, window.MaxWidth);
            Assert.Equal(480, window.MaxHeight);
        }
        finally { window.Close(); }
    }

    [WpfFact]
    public async Task Changing_layout_keeps_the_toolbar_inside_a_short_display()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 320, 240), 1, true);
        var model = MakeViewModel();
        var gate = new ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), display, gate,
            new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display));
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            model.Layout = ToolbarLayout.Vertical;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.InRange(window.Left, 0, 320 - window.ActualWidth);
            Assert.InRange(window.Top, 0, 240 - window.ActualHeight);
        }
        finally
        {
            window.Close();
        }
    }

    [WpfFact]
    public async Task Saved_vertical_toolbar_is_restored_fully_inside_the_display()
    {
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 320, 240), 1, true);
        var saved = new ToolbarSettings { Layout = ToolbarLayout.Vertical, DisplayId = "removed", X = 9000, Y = -50 };
        var selectedDisplay = ToolbarPlacement.ResolveDisplay(saved, [display]);
        var model = MakeViewModel();
        model.Layout = saved.Layout;
        var gate = new Drona.Core.Application.ToolOptions.ToolbarGate();
        var window = new ToolbarWindow(model, new RecordingWindowController(), selectedDisplay, gate,
            new ToolOptionsController(gate), model.StyleStore, new FakeDisplayService(display), saved);
        try
        {
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.InRange(window.Left, 0, 320 - window.ActualWidth);
            Assert.InRange(window.Top, 0, 240 - window.ActualHeight);
            Assert.True(window.ActualHeight <= 240);
            var root = Assert.IsType<Grid>(window.Content);
            var viewport = Assert.IsType<ScrollViewer>(root.Children[0]);
            gate.Lock(Tool.Arrow);
            Assert.False(viewport.IsEnabled);
            gate.Unlock();
            Assert.True(viewport.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class NoopModeEffects : IModeEffects
    {
        public void SetOverlaysClickThrough(bool enabled)
        {
        }

        public void SetToolbarVisible(bool visible)
        {
        }

        public void SetHotkeyScopeActive(HotkeyScope scope, bool active)
        {
        }

        public void BeginFrozenBackgroundCapture()
        {
        }

        public void ReleaseFrozenBackground()
        {
        }
    }

    // contract: C-TBR-1
    [WpfFact]
    public void Is_configured_as_the_toolbar_layer_and_is_never_made_click_through()
    {
        var controller = new RecordingWindowController();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var window = MakeWindow(controller, display);

        window.Show();

        Assert.Contains(controller.Configured, c => c.Layer == OverlayLayer.Toolbar);
        Assert.Empty(controller.ClickThroughCalls); // never click-through, Spec 3.5/C-TBR-1

        window.BringToFront();
        Assert.Contains(controller.BroughtToFront, c => c.Layer == OverlayLayer.Toolbar);

        window.Close();
    }

    // Roadmap Scenario 10 acceptance: "Given any button, then its tooltip shows the current
    // shortcut and it has an accessibility name."
    [WpfFact]
    public void Tool_and_action_buttons_have_tooltips_and_accessibility_names()
    {
        var controller = new RecordingWindowController();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var window = MakeWindow(controller, display);
        window.Show();

        var buttons = FindButtons(window).ToList();

        Assert.NotEmpty(buttons);
        foreach (var button in buttons)
        {
            Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(button)));
        }

        var arrowButton = buttons.First(b => Equals(AutomationProperties.GetName(b), "Tool: Arrow"));
        Assert.Contains("Arrow", GetTooltipText(arrowButton));
        Assert.Contains("A", GetTooltipText(arrowButton));

        var undoButton = buttons.First(b => Equals(AutomationProperties.GetName(b), "Undo"));
        Assert.Contains("Ctrl+Z", GetTooltipText(undoButton));

        window.Close();
    }

    [WpfFact]
    public void Has_eight_color_swatches_and_five_visible_tool_buttons_by_default()
    {
        var controller = new RecordingWindowController();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var window = MakeWindow(controller, display);
        window.Show();

        var buttons = FindButtons(window).Where(button => button.IsVisible).ToList();
        var toolButtons = buttons.Where(b => (AutomationProperties.GetName(b) ?? string.Empty).StartsWith("Tool:")).ToList();
        var colorButtons = buttons.Where(b => (AutomationProperties.GetName(b) ?? string.Empty).StartsWith("Color:")).ToList();

        Assert.Equal(5, toolButtons.Count);
        Assert.Equal(8, colorButtons.Count);
        Assert.Equal(Swatches.All.Select(swatch => $"Color: {swatch.Name}"),
            colorButtons.Select(AutomationProperties.GetName));

        window.Close();
    }

    [WpfFact]
    public void The_freeze_background_button_toggles_and_exposes_refresh()
    {
        var controller = new RecordingWindowController();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var window = MakeWindow(controller, display);
        window.Show();

        var buttons = FindButtons(window).ToList();
        var freezeButton = Assert.IsType<ToggleButton>(buttons.First(b => Equals(AutomationProperties.GetName(b), "Freeze background")));

        Assert.True(freezeButton.IsEnabled);
        Assert.True(freezeButton.IsChecked);
        Assert.NotNull(freezeButton.Command);
        freezeButton.Command.Execute(null);
        Assert.False(freezeButton.IsChecked);
        var refresh = Assert.IsType<MenuItem>(Assert.Single(freezeButton.ContextMenu!.Items.Cast<object>()));
        Assert.Equal("Refresh background", refresh.Header);
        Assert.NotNull(refresh.Command);
        Assert.True(refresh.Command.CanExecute(null));

        window.Close();
    }

    private static string GetTooltipText(ButtonBase button) =>
        button.ToolTip switch
        {
            string text => text,
            FrameworkElement element => string.Concat(FindTextBlocks(element).Select(t => t.Text)),
            _ => string.Empty,
        };

    private static IEnumerable<TextBlock> FindTextBlocks(DependencyObject root)
    {
        var childCount = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < childCount; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is TextBlock textBlock)
            {
                yield return textBlock;
            }

            foreach (var descendant in FindTextBlocks(child))
            {
                yield return descendant;
            }
        }
    }

    private static IEnumerable<ButtonBase> FindButtons(DependencyObject root)
    {
        var childCount = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < childCount; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);

            // RepeatButton is a ButtonBase too, but here it only ever appears deep inside a
            // Slider's own default template (Track.DecreaseRepeatButton/IncreaseRepeatButton) -
            // not a toolbar action we added, so it never gets (or needs) an automation name.
            if (child is ButtonBase button and not RepeatButton)
            {
                yield return button;
            }

            foreach (var descendant in FindButtons(child))
            {
                yield return descendant;
            }
        }
    }
}
