using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Input;
using Drona.Core.Domain.Style;
using Drona.Wpf.Composition;
using Drona.Wpf.Settings;
using Drona.Wpf.Themes;
using Drona.Wpf.Toolbar;
using Xunit;
using ThemeMode = Drona.Core.Application.Settings.ThemeMode;

namespace Drona.Wpf.Tests.Settings;

public class SettingsWindowTests
{
    private sealed class Startup : IStartupService
    {
        public StartupState State { get; set; }
        public int Writes { get; private set; }
        public int SettingsOpens { get; private set; }
        public StartupState GetState() => State;
        public Task<StartupState> SetEnabledAsync(bool enabled)
        {
            Writes++;
            State = enabled ? StartupState.Enabled : StartupState.Disabled;
            return Task.FromResult(State);
        }
        public void OpenSystemSettings() => SettingsOpens++;
    }

    // contract: C-LOGIN-1,C-LOGIN-2
    [WpfFact]
    public async Task General_switch_reads_OS_state_changes_without_persistence_and_respects_system_disablement()
    {
        var startup = new Startup();
        var model = new ToolbarViewModel(new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24)),
            new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new ModeEffects()));
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new Hotkeys();
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        using var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var owner = new Window { Width = 100, Height = 100 };
        owner.Show();
        var dialog = new SettingsWindow(model, editor, owner, new Controller(),
            new Displays(new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true)), startup: startup);
        try
        {
            dialog.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var sections = (TabControl)dialog.FindName("Sections");
            Assert.Equal("General", ((TabItem)sections.SelectedItem).Header);
            var toggle = Descendants(dialog).OfType<CheckBox>().Single();
            Assert.False(toggle.IsChecked);
            Assert.True(toggle.IsEnabled);
            Assert.Equal(0, startup.Writes);
            toggle.IsChecked = true;
            toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(StartupState.Enabled, startup.State);
            Assert.True(toggle.IsChecked);
            toggle.IsChecked = false;
            toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(StartupState.Disabled, startup.State);
            Assert.Equal(2, startup.Writes);
            sections.SelectedIndex = 1;
            startup.State = StartupState.DisabledByUser;
            sections.SelectedIndex = 0;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            toggle = Descendants(dialog).OfType<CheckBox>().Single();
            Assert.False(toggle.IsChecked);
            Assert.False(toggle.IsEnabled);
            var open = Descendants(dialog).OfType<Button>().Single(button => Equals(button.Content, "Open startup settings"));
            Assert.True(open.IsVisible);
            open.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Assert.Equal(1, startup.SettingsOpens);
            Assert.Equal(2, startup.Writes);
        }
        finally { dialog.Close(); owner.Close(); }
    }

    [WpfTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Settings_locks_toolbar_and_hotkey_actions_until_closed(bool openAbout)
    {
        var controller = new Controller();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var displays = new Displays(display);
        var store = new DisplayCanvasStore();
        var tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24));
        var mode = new ModeController(new ModeEffects());
        var model = new ToolbarViewModel(tool, new UndoCoordinator(), store, mode);
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new Hotkeys();
        var gate = new ToolbarGate();
        var options = new ToolOptionsController(gate);
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var owner = new ToolbarWindow(model, controller, display, gate, options, model.StyleStore, displays);
        using var service = new SettingsDialogService(model, owner, editor, map, controller, displays, gate);
        var router = new HotkeyActionRouter(model, mode, gate, options);
        try
        {
            owner.Show();
            if (openAbout) { service.OpenAbout(); }
            else { service.Open(); }
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.True(service.IsOpen);
            Assert.True(gate.IsLocked);
            Assert.True(tool.IsInputSuspended);
            Assert.Null(gate.OwnerTool);
            var panel = (StackPanel)owner.FindName("RootPanel");
            Assert.False(panel.IsEnabled);
            Assert.Equal(Visibility.Visible, ((Border)owner.FindName("LockShield")).Visibility);
            router.Handle(AppAction.ToolRectangle);
            router.Handle(AppAction.SelectColor2);
            router.Handle(AppAction.ToggleLayout);
            router.Handle(AppAction.ToggleClickThrough);
            Assert.Equal(Tool.Arrow, model.CurrentTool);
            Assert.Equal(Swatches.All[0], model.CurrentColor);
            Assert.Equal(ToolbarLayout.Horizontal, model.Layout);
            Assert.Equal(AppMode.Background, mode.Current);
            service.Open();
            Assert.True(gate.IsLocked);
            editor.BeginRecording(editor.Rows[0]);
            service.HandleEscape();
            Assert.True(service.IsOpen);
            Assert.True(gate.IsLocked);
            Assert.False(hotkeys.Suspended);
            service.HandleEscape();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.False(service.IsOpen);
            Assert.False(gate.IsLocked);
            Assert.False(tool.IsInputSuspended);
            Assert.True(panel.IsEnabled);
            Assert.Equal(Visibility.Collapsed, ((Border)owner.FindName("LockShield")).Visibility);
            router.Handle(AppAction.ToolRectangle);
            Assert.Equal(Tool.Rectangle, model.CurrentTool);
        }
        finally
        {
            service.Dispose();
            owner.Close();
        }
    }

    [WpfTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_failed_settings_open_releases_the_toolbar_lock(bool previouslySuspended)
    {
        var controller = new Controller();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var displays = new Displays(display);
        var model = new ToolbarViewModel(new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24)),
            new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new ModeEffects()));
        model.IsAnnotationInputSuspended = previouslySuspended;
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new Hotkeys();
        var gate = new ToolbarGate();
        var owner = new ToolbarWindow(model, controller, display, gate, new ToolOptionsController(gate), model.StyleStore, displays);
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        using var service = new SettingsDialogService(model, owner, new ShortcutEditorViewModel(map, hotkeys, bindings), map, controller, displays, gate);
        try
        {
            Assert.Throws<InvalidOperationException>(service.Open);
            Assert.False(gate.IsLocked);
            Assert.Equal(previouslySuspended, model.IsAnnotationInputSuspended);
            Assert.True(((StackPanel)owner.FindName("RootPanel")).IsEnabled);
        }
        finally
        {
            owner.Close();
        }
    }

    private sealed class Controller : IWindowController
    {
        public List<OverlayLayer> Layers { get; } = [];
        public void Configure(nint hwnd, OverlayLayer layer) => Layers.Add(layer);
        public void SetBounds(nint hwnd, DisplayInfo display) { }
        public void SetClickThrough(nint hwnd, bool enabled) { }
        public void SetActivatable(nint hwnd, bool activatable) { }
        public void BringToFront(nint hwnd, OverlayLayer layer) { }
        public IDisposable ExcludeFromCapture(nint hwnd) => throw new NotSupportedException();
        public nint GetForegroundWindow() => nint.Zero;
        public void RestoreForegroundWindow(nint hwnd) { }
    }
    private sealed class Displays(DisplayInfo display) : IDisplayService
    {
        public IReadOnlyList<DisplayInfo> GetDisplays() => [display];
        public event EventHandler? DisplaysChanged { add { } remove { } }
    }
    private sealed class Hotkeys : IHotkeyService
    {
        public bool Suspended { get; private set; }
        public HotkeyResult Register(AppAction action, KeyCombo combo, HotkeyScope scope) => HotkeyResult.Ok;
        public void Unregister(AppAction action) { }
        public void SetScopeActive(HotkeyScope scope, bool active) { }
        public void SuspendAll() => Suspended = true;
        public void ResumeAll() => Suspended = false;
        public event EventHandler<AppAction>? Pressed { add { } remove { } }
    }
    private sealed class SystemTheme : ISystemThemeSource
    {
        public bool IsLight => true;
        public bool IsHighContrast => false;
        public event EventHandler? Changed { add { } remove { } }
        public void Dispose() { }
    }

    // contract: C-SET-1,C-KEY-4
    [WpfFact]
    public async Task Settings_sections_are_keyboard_reachable_recording_cancels_and_theme_choices_update_state()
    {
        var resources = new ResourceDictionary();
        using var theme = new ThemeService(resources, new SystemTheme(), ThemeMode.Light);
        var model = new ToolbarViewModel(new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24)),
            new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new ModeEffects()));
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new Hotkeys();
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        using var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var owner = new Window { Left = 100, Top = 100, Width = 100, Height = 100 };
        owner.Show();
        var controller = new Controller();
        var dialog = new SettingsWindow(model, editor, owner, controller,
            new Displays(new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true)));
        dialog.Resources.MergedDictionaries.Add(resources);
        try
        {
            dialog.Show();
            dialog.Activate();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Contains(OverlayLayer.Dialog, controller.Layers);
            var sections = (TabControl)dialog.FindName("Sections");
            Assert.Equal(new[] { "General", "Shortcuts", "Appearance", "Layout", "Drawing", "Whiteboard", "About" }, sections.Items.Cast<TabItem>().Select(tab => tab.Header));
            sections.SelectedIndex = 1;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var recorder = Descendants(dialog).OfType<ShortcutRecorder>().First();
            var recorderPeer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(recorder)!;
            Assert.False(string.IsNullOrWhiteSpace(recorderPeer.GetName()));
            Assert.Equal(recorder.Content?.ToString(), recorderPeer.GetItemStatus());
            Assert.Contains("Enter", recorderPeer.GetHelpText());
            var clearButtons = Descendants(dialog).OfType<Button>().Where(button => ReferenceEquals(button.Command, editor.ClearCommand)).ToArray();
            Assert.Equal(editor.Rows.Count, clearButtons.Length);
            var clearNames = clearButtons.Select(button => System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(button)!.GetName()).ToArray();
            Assert.All(clearNames, name => Assert.StartsWith("Clear shortcut for ", name));
            Assert.Equal(clearNames.Length, clearNames.Distinct().Count());
            Assert.Equal(KeyboardNavigationMode.Cycle, KeyboardNavigation.GetTabNavigation(dialog));
            Assert.True(recorder.Focus());
            Assert.True(recorder.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)));
            recorder.Command.Execute(recorder.CommandParameter);
            Assert.True(hotkeys.Suspended);
            dialog.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(dialog), 0, Key.Escape)
                { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            Assert.False(hotkeys.Suspended);
            Assert.True(dialog.IsVisible);
            SaveScreenshot(dialog, "settings-shortcuts-light");
            sections.SelectedIndex = 2;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var choices = Descendants(dialog).OfType<RadioButton>().ToArray();
            Assert.Equal(3, choices.Length);
            var dark = choices.Single(choice => Equals(choice.Content, "Dark"));
            Assert.True(dark.Focus());
            dark.IsChecked = true;
            Assert.Equal(ThemeMode.Dark, model.Theme);
            SaveScreenshot(dialog, "settings-light");
            theme.SetMode(ThemeMode.Dark);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            SaveScreenshot(dialog, "settings-dark");
            foreach (var tab in sections.Items.Cast<TabItem>())
            {
                tab.Focus();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.True(tab.IsKeyboardFocusWithin || (tab.IsSelected && ((FrameworkElement)tab.Content).IsKeyboardFocusWithin),
                    $"Keyboard focus did not reach {tab.Header}.");
            }
            dialog.SelectAbout();
            theme.SetMode(ThemeMode.Light);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            SaveScreenshot(dialog, "about-light");
            theme.SetMode(ThemeMode.Dark);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            SaveScreenshot(dialog, "about-dark");
            var about = Descendants(dialog).OfType<AboutView>().Single();
            Assert.Empty(Descendants(about).OfType<Button>());
            Assert.Empty(Descendants(about).OfType<TextBox>());
            var labels = Descendants(about).OfType<TextBlock>().Select(label => label.Text).ToArray();
            Assert.Contains(AppIdentity.Name, labels);
            Assert.Contains(AppIdentity.Copyright, labels);
            Assert.DoesNotContain("Open-Source Notices", labels);
            Assert.DoesNotContain("Export Diagnostics", labels);
            Assert.True(dialog.IsVisible);
        }
        finally
        {
            dialog.Close();
            owner.Close();
        }
    }

    // Roadmap Scenario 32: Settings > Drawing > Undo each display separately (default Off) plus the M13 note.
    [WpfFact]
    public async Task Drawing_section_has_the_per_display_undo_switch_and_shows_the_reset_message()
    {
        var model = new ToolbarViewModel(new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24)),
            new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new ModeEffects()));
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new Hotkeys();
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        using var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var owner = new Window { Left = 100, Top = 100, Width = 100, Height = 100 };
        owner.Show();
        var dialog = new SettingsWindow(model, editor, owner, new Controller(),
            new Displays(new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true)));
        try
        {
            dialog.Show();
            var sections = (TabControl)dialog.FindName("Sections");
            sections.SelectedItem = sections.Items.Cast<TabItem>().Single(tab => Equals(tab.Header, "Drawing"));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            var toggle = Descendants(dialog).OfType<CheckBox>().Single(box => Equals(box.Content, "Undo each display separately"));
            var note = (TextBlock)dialog.FindName("HistoryResetNote");
            Assert.False(toggle.IsChecked);
            Assert.False(model.PerDisplayUndo);
            Assert.Equal(string.Empty, note.Text);
            Assert.Contains(Descendants(dialog).OfType<TextBlock>(), label => label.Text ==
                "Undo, Redo and Clear all then affect only the display your pointer is on. Changing this resets the undo history.");

            toggle.IsChecked = true;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.True(model.PerDisplayUndo);
            Assert.Equal("Undo history was reset because you changed this setting.", note.Text);
        }
        finally { dialog.Close(); owner.Close(); }
    }

    // Roadmap Scenario 34: Settings > Whiteboard - dropdown of monitors, Open board, board color.
    [WpfFact]
    public async Task Whiteboard_section_lists_the_monitors_opens_the_board_and_changes_its_color()
    {
        var mode = new ModeController(new ModeEffects());
        var primary = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var second = new DisplayInfo("second", "Second", new PixelRect(1920, 0, 1920, 1080), 1, false);
        var displays = new TwoDisplays(primary, second);
        var board = new WhiteboardController(mode, () => ["primary", "second"]);
        var whiteboard = new WhiteboardSettingsViewModel(board, displays, () => "primary", _ => "#102030");
        var model = new ToolbarViewModel(new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24)),
            new UndoCoordinator(), new DisplayCanvasStore(), mode, whiteboard: board);
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new Hotkeys();
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        using var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var owner = new Window { Left = 100, Top = 100, Width = 100, Height = 100 };
        owner.Show();
        var dialog = new SettingsWindow(model, editor, owner, new Controller(), displays, whiteboard: whiteboard);
        try
        {
            dialog.Show();
            var sections = (TabControl)dialog.FindName("Sections");
            sections.SelectedItem = dialog.FindName("WhiteboardTab");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            var combo = (ComboBox)dialog.FindName("BoardDisplayCombo");
            Assert.Equal(2, combo.Items.Count);
            Assert.Equal("Second", ((BoardDisplayChoice)combo.Items[1]).Label);
            var openButton = (Button)dialog.FindName("OpenBoardButton");
            var closeButton = (Button)dialog.FindName("CloseBoardButton");
            Assert.Equal(Visibility.Collapsed, closeButton.Visibility);

            combo.SelectedIndex = 1;
            Assert.True(openButton.Command.CanExecute(null));
            openButton.Command.Execute(null);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.Equal("second", board.DisplayId);
            Assert.Equal(AppMode.Drawing, mode.Current);
            Assert.Equal(Visibility.Visible, closeButton.Visibility);

            ((Button)dialog.FindName("ChooseBoardColorButton")).Command.Execute(null);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal("#102030", board.Color);
            var preview = (Border)dialog.FindName("BoardColorPreview");
            Assert.Equal(System.Windows.Media.Color.FromRgb(0x10, 0x20, 0x30), ((System.Windows.Media.SolidColorBrush)preview.Background).Color);

            closeButton.Command.Execute(null);
            Assert.False(board.IsOpen);
        }
        finally { dialog.Close(); owner.Close(); }
    }

    // Roadmap Scenario 36 / C-IMG-1: Add image... in Settings works only while a board is open and asks to close Settings.
    [WpfFact]
    public async Task The_add_image_button_needs_an_open_board_and_reports_that_pictures_were_added()
    {
        var mode = new ModeController(new ModeEffects());
        var primary = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var displays = new TwoDisplays(primary);
        var board = new WhiteboardController(mode, () => ["primary"]);
        var asked = 0;
        var whiteboard = new WhiteboardSettingsViewModel(board, displays, () => "primary", addImages: () => { asked++; return Task.FromResult(true); });
        var added = 0;
        whiteboard.ImagesAdded += () => added++;
        var model = new ToolbarViewModel(new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24)),
            new UndoCoordinator(), new DisplayCanvasStore(), mode, whiteboard: board);
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new Hotkeys();
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        using var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var owner = new Window { Left = 100, Top = 100, Width = 100, Height = 100 };
        owner.Show();
        var dialog = new SettingsWindow(model, editor, owner, new Controller(), displays, whiteboard: whiteboard);
        try
        {
            dialog.Show();
            ((TabControl)dialog.FindName("Sections")).SelectedItem = dialog.FindName("WhiteboardTab");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var button = (Button)dialog.FindName("AddBoardImageButton");
            Assert.False(button.Command.CanExecute(null));

            board.Open("primary");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.True(button.Command.CanExecute(null));
            await whiteboard.AddImageCommand.ExecuteAsync(null);

            Assert.Equal((1, 1), (asked, added));
        }
        finally { dialog.Close(); owner.Close(); }
    }

    // Roadmap Scenario 36: a cancelled or failed pick does not ask Settings to close.
    [Fact]
    public async Task A_pick_that_adds_nothing_keeps_settings_open()
    {
        var mode = new ModeController(new ModeEffects());
        var primary = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var board = new WhiteboardController(mode, () => ["primary"]);
        var whiteboard = new WhiteboardSettingsViewModel(board, new TwoDisplays(primary), () => "primary", addImages: () => Task.FromResult(false));
        var added = 0;
        whiteboard.ImagesAdded += () => added++;
        board.Open("primary");

        await whiteboard.AddImageCommand.ExecuteAsync(null);

        Assert.Equal(0, added);
    }

    [Fact]
    public void The_add_image_command_is_disabled_without_a_configured_picker()
    {
        var mode = new ModeController(new ModeEffects());
        var primary = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var board = new WhiteboardController(mode, () => ["primary"]);
        var whiteboard = new WhiteboardSettingsViewModel(board, new TwoDisplays(primary), () => "primary");

        board.Open("primary");

        Assert.False(whiteboard.AddImageCommand.CanExecute(null));
    }

    private sealed class TwoDisplays(params DisplayInfo[] displays) : IDisplayService
    {
        public event EventHandler? DisplaysChanged { add { } remove { } }
        public IReadOnlyList<DisplayInfo> GetDisplays() => displays;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            yield return child;
            foreach (var descendant in Descendants(child)) { yield return descendant; }
        }
    }

    private static void SaveScreenshot(SettingsWindow dialog, string name)
    {
        var visual = (FrameworkElement)dialog.Content;
        var image = new RenderTargetBitmap((int)visual.ActualWidth, (int)visual.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        var directory = Path.Combine(Path.GetTempPath(), "DronaThemeReview");
        Directory.CreateDirectory(directory);
        using var output = File.Create(Path.Combine(directory, name + ".png"));
        encoder.Save(output);
    }
}