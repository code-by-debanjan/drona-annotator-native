using System.IO;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Settings;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Input;
using Drona.Core.Domain.Style;
using Drona.Wpf.Composition;
using Drona.Wpf.Toolbar;
using Drona.Wpf.Settings;
using Xunit;

namespace Drona.Wpf.Tests.Composition;

public class SettingsBindingTests
{
    [WpfFact]
    public void Eraser_mode_is_shape_by_default_and_pixel_choice_survives_restart()
    {
        using var paths = new TestPaths();
        using (var settings = new JsonSettingsStore(paths, new TestLog()))
        {
            var toolbar = MakeToolbar();
            using var binding = new SettingsBinding(settings, toolbar, new ShortcutMap(DefaultShortcuts.Windows));
            Assert.Equal(EraserMode.Shape, toolbar.EraserMode);
            toolbar.EraserMode = EraserMode.Pixel;
            settings.Flush();
        }
        using var reloaded = new JsonSettingsStore(paths, new TestLog());
        var restored = MakeToolbar();
        using var restoredBinding = new SettingsBinding(reloaded, restored, new ShortcutMap(DefaultShortcuts.Windows));
        Assert.Equal(EraserMode.Pixel, restored.EraserMode);
        Assert.Equal(EraserMode.Pixel, reloaded.Current.EraserMode);
    }

    private sealed class Hotkeys : IHotkeyService
    {
        public HotkeyResult Register(AppAction action, KeyCombo combo, HotkeyScope scope) => HotkeyResult.Ok;
        public void Unregister(AppAction action) { }
        public void SetScopeActive(HotkeyScope scope, bool active) { }
        public void SuspendAll() { }
        public void ResumeAll() { }
        public event EventHandler<AppAction>? Pressed { add { } remove { } }
    }

    [Fact]
    public void Every_action_rebound_through_the_editor_survives_a_restart()
    {
        using var paths = new TestPaths();
        var expected = new Dictionary<AppAction, KeyCombo>();
        using (var settings = new JsonSettingsStore(paths, new TestLog()))
        {
            var toolbar = MakeToolbar();
            var map = new ShortcutMap(DefaultShortcuts.Windows);
            using var persistence = new SettingsBinding(settings, toolbar, map);
            var hotkeys = new Hotkeys();
            using var coordinator = new ShortcutBindingCoordinator(map, hotkeys);
            using var editor = new ShortcutEditorViewModel(map, hotkeys, coordinator);
            var index = 0;
            foreach (var row in editor.Rows)
            {
                var combo = new KeyCombo(ModifierKeys.Ctrl | ModifierKeys.Alt | ModifierKeys.Shift, KeyCode.A + index++);
                editor.BeginRecording(row);
                editor.Capture(combo);
                Assert.Equal(string.Empty, editor.Status);
                expected[row.Action] = combo;
            }
            settings.Flush();
        }
        using var reloaded = new JsonSettingsStore(paths, new TestLog());
        var restoredMap = new ShortcutMap(DefaultShortcuts.Windows);
        using var restoredBinding = new SettingsBinding(reloaded, MakeToolbar(), restoredMap);
        foreach (var (action, combo) in expected) { Assert.Equal(combo, restoredMap.Get(action)); }
    }

    private sealed class TestPaths : IAppPaths, IDisposable
    {
        public string AppDataDirectory { get; } = Path.Combine(Path.GetTempPath(), "DronaBindingTests", Guid.NewGuid().ToString());
        public string SettingsFilePath => Path.Combine(AppDataDirectory, "settings.json");
        public string LogsDirectory => AppDataDirectory;
        public string ExportsDirectory => AppDataDirectory;
        public void Dispose()
        {
            if (Directory.Exists(AppDataDirectory)) { Directory.Delete(AppDataDirectory, true); }
        }
    }

    private sealed class TestLog : IDiagnosticLog
    {
        public void Info(string category, string message) { }
        public void Warn(string category, string message) { }
        public void Error(string category, string message, Exception? exception = null) { }
    }

    private static ToolbarViewModel MakeToolbar() => new(
        new ToolController(Style.Create(Swatches.All[0], 1, 4, 24)), new UndoCoordinator(),
        new DisplayCanvasStore(), new ModeController(new ModeEffects()));

    // contract: C-LIVE-4
    [WpfFact]
    public void Live_background_is_persisted_and_restored_without_touching_the_freeze_value()
    {
        using var paths = new TestPaths();
        using (var settings = new JsonSettingsStore(paths, new TestLog()))
        {
            var toolbar = MakeToolbar();
            using var binding = new SettingsBinding(settings, toolbar, new ShortcutMap(DefaultShortcuts.Windows));
            Assert.False(toolbar.LiveBackground);

            toolbar.LiveBackground = true;
            settings.Flush();
        }

        using var reloaded = new JsonSettingsStore(paths, new TestLog());
        var restored = MakeToolbar();
        using var restoredBinding = new SettingsBinding(reloaded, restored, new ShortcutMap(DefaultShortcuts.Windows));

        Assert.True(reloaded.Current.LiveBackground);
        Assert.True(reloaded.Current.FrozenBackground);
        Assert.True(restored.LiveBackground);
        Assert.True(restored.FrozenBackground);
    }

    [Fact]
    public void Changed_preferences_restore_after_a_simulated_restart_without_saving_transient_state()
    {
        using var paths = new TestPaths();
        using (var settings = new JsonSettingsStore(paths, new TestLog()))
        {
            var toolbar = MakeToolbar();
            var shortcuts = new ShortcutMap(DefaultShortcuts.Windows);
            using var binding = new SettingsBinding(settings, toolbar, shortcuts);
            toolbar.SelectToolCommand.Execute(Tool.Text);
            toolbar.SelectColorCommand.Execute(Swatches.All[2]);
            toolbar.StyleStore.Set(Tool.Text, new(48, 0.4));
            toolbar.StyleStore.Set(Tool.Pen, new(12, 0.7));
            toolbar.Layout = ToolbarLayout.Vertical;
            toolbar.Theme = ThemeMode.Light;
            toolbar.FrozenBackground = false;
            shortcuts.Set(AppAction.ToolPen, KeyCombo.Parse("Ctrl+Q"));
            toolbar.IsCollapsed = true;
            toolbar.IsClickThroughOn = true;
            settings.Flush();
        }

        using var reloaded = new JsonSettingsStore(paths, new TestLog());
        var restored = MakeToolbar();
        var restoredShortcuts = new ShortcutMap(DefaultShortcuts.Windows);
        using var restoredBinding = new SettingsBinding(reloaded, restored, restoredShortcuts);
        Assert.Equal(Tool.Text, restored.CurrentTool);
        Assert.Equal(Swatches.All[2], restored.CurrentColor);
        Assert.Equal(48, restored.StyleStore.Get(Tool.Text).Primary);
        Assert.Equal(0.4, restored.StyleStore.Get(Tool.Text).Opacity);
        Assert.Equal(12, restored.StyleStore.Get(Tool.Pen).Primary);
        Assert.Equal(ToolbarLayout.Vertical, restored.Layout);
        Assert.Equal(ThemeMode.Light, restored.Theme);
        Assert.False(restored.FrozenBackground);
        Assert.Equal(KeyCombo.Parse("Ctrl+Q"), restoredShortcuts.Get(AppAction.ToolPen));
        Assert.False(restored.IsCollapsed);
    }

    [Fact]
    public void Restoring_slider_values_does_not_write_over_saved_tool_color_or_shortcuts()
    {
        using var paths = new TestPaths();
        using var settings = new JsonSettingsStore(paths, new TestLog());
        settings.Update(saved => saved with
        {
            Tool = Tool.Pen, ColorIndex = 5, Theme = ThemeMode.Dark,
            Shortcuts = new() { [nameof(AppAction.ToolPen)] = "Q" },
            ToolStyles = new() { ["Pen"] = new ToolStyleSetting(10, 0.6) },
        });
        var toolbar = MakeToolbar();
        using var binding = new SettingsBinding(settings, toolbar, new ShortcutMap(DefaultShortcuts.Windows));
        toolbar.StyleStore.Set(Tool.Pen, new(15, 0.3));
        Assert.Equal(Tool.Pen, settings.Current.Tool);
        Assert.Equal(5, settings.Current.ColorIndex);
        Assert.Equal(ThemeMode.Dark, settings.Current.Theme);
        Assert.Equal("Q", settings.Current.Shortcuts[nameof(AppAction.ToolPen)]);
    }
}