using System.Text.Json.Nodes;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Settings;
using Drona.Core.Domain.Displays;
using Xunit;

namespace Drona.Core.Tests.Application;

public class SettingsTests
{
    [Theory]
    [InlineData("S", "E")]
    [InlineData("Ctrl+Q", "Ctrl+Q")]
    [InlineData(null, null)]
    public void Legacy_select_shortcut_becomes_eraser_without_resetting_custom_bindings(string? saved, string? expected)
    {
        var settings = new AppSettings
        {
            Shortcuts = new Dictionary<string, string?> { ["ToolSelect"] = saved, ["DeleteSelected"] = "Delete" },
        }.Normalize();
        Assert.Equal(expected, settings.Shortcuts["ToolSelect"]);
        Assert.Null(settings.Shortcuts["DeleteSelected"]);
    }

    [Fact]
    public void Light_is_default_but_an_explicit_saved_theme_is_preserved()
    {
        Assert.Equal(ThemeMode.Light, new AppSettings().Normalize().Theme);
        using var paths = new TestPaths();
        File.WriteAllText(paths.SettingsFilePath, "{\"schemaVersion\":1}");
        using (var store = new JsonSettingsStore(paths, new TestLog()))
        {
            Assert.Equal(ThemeMode.Light, store.Current.Theme);
        }
        File.WriteAllText(paths.SettingsFilePath, "{\"schemaVersion\":1,\"theme\":\"System\"}");
        using var existing = new JsonSettingsStore(paths, new TestLog());
        Assert.Equal(ThemeMode.System, existing.Current.Theme);
    }

    private sealed class TestPaths : IAppPaths, IDisposable
    {
        public string AppDataDirectory { get; } = Path.Combine(Path.GetTempPath(), "DronaSettingsTests", Guid.NewGuid().ToString());
        public string SettingsFilePath => Path.Combine(AppDataDirectory, "settings.json");
        public string LogsDirectory => AppDataDirectory;
        public string ExportsDirectory => AppDataDirectory;
        public TestPaths() => Directory.CreateDirectory(AppDataDirectory);
        public void Dispose() => Directory.Delete(AppDataDirectory, true);
    }

    private sealed class TestLog : IDiagnosticLog
    {
        public List<string> Warnings { get; } = [];
        public TaskCompletionSource Saved { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int SaveCount;
        public void Info(string category, string message)
        {
            if (category == "Settings")
            {
                Interlocked.Increment(ref SaveCount);
                Saved.TrySetResult();
            }
        }
        public void Warn(string category, string message) => Warnings.Add(message);
        public void Error(string category, string message, Exception? exception = null) { }
    }

    // contract: C-SET-2
    [Theory]
    [InlineData("v0.json")]
    [InlineData("v1.json")]
    public void Shared_settings_vectors_migrate_to_current_defaults(string filename)
    {
        var input = JsonNode.Parse(File.ReadAllText(SharedVectors.Path("settings/" + filename)))!.AsObject();
        var output = SettingsMigrator.Migrate(input);
        Assert.Equal(1, output["schemaVersion"]!.GetValue<int>());
        Assert.Equal(24, output["fontSize"]!.GetValue<int>());
        Assert.True(output["frozenBackground"]!.GetValue<bool>());
        Assert.Equal("A", output["shortcuts"]!["ToolArrow"]!.GetValue<string>());
        Assert.Equal(90, output["toolbar"]!["y"]!.GetValue<int>());
    }

    [Fact]
    public void Popup_only_settings_keep_per_tool_values_when_migrated()
    {
        var output = SettingsMigrator.Migrate(JsonNode.Parse("""
            {"version":1,"toolStyles":{"Arrow":{"weight":12,"opacity":0.4}}}
            """)!.AsObject());
        Assert.Equal(1, output["schemaVersion"]!.GetValue<int>());
        Assert.Equal(12, output["toolStyles"]!["Arrow"]!["weight"]!.GetValue<int>());
    }

    [Fact]
    public void Global_values_seed_each_tool_and_loaded_values_are_clamped()
    {
        var settings = (new AppSettings { Weight = 8, FontSize = 48, Opacity = 0.4, ColorIndex = 20 }).Normalize();
        Assert.Equal(8, settings.ColorIndex);
        Assert.Equal(8, settings.GetToolStyles()[Tool.Pen].Primary);
        Assert.Equal(48, settings.GetToolStyles()[Tool.Text].Primary);
        Assert.Equal(0.4, settings.GetToolStyles()[Tool.Text].Opacity);
        Assert.True(new AppSettings().FrozenBackground);
        Assert.False(new AppSettings().ShapeSelectionEnabled);
    }

    [Fact]
    public void Board_color_defaults_to_white_normalizes_and_survives_a_save_and_load()
    {
        Assert.Equal("#FFFFFF", new AppSettings().BoardColor);
        Assert.Equal("#1F3D2B", (new AppSettings { BoardColor = "1f3d2b" }).Normalize().BoardColor);
        Assert.Equal("#FFFFFF", (new AppSettings { BoardColor = "Red" }).Normalize().BoardColor);
        Assert.Equal("#FFFFFF", (new AppSettings { BoardColor = null! }).Normalize().BoardColor);

        using var paths = new TestPaths();
        var log = new TestLog();
        using (var store = new JsonSettingsStore(paths, log))
        {
            store.Update(settings => settings with { BoardColor = "#000000" });
            store.Flush();
        }

        using var restored = new JsonSettingsStore(paths, log);
        Assert.Equal("#000000", restored.Current.BoardColor);
    }

    [Fact]
    public void Per_display_undo_is_off_by_default_and_survives_a_save_and_load()
    {
        Assert.False(new AppSettings().PerDisplayUndo);
        Assert.False(new AppSettings().Normalize().PerDisplayUndo);

        using var paths = new TestPaths();
        var log = new TestLog();
        using (var store = new JsonSettingsStore(paths, log))
        {
            store.Update(settings => settings with { PerDisplayUndo = true });
            store.Flush();
        }

        using var restored = new JsonSettingsStore(paths, log);
        Assert.True(restored.Current.PerDisplayUndo);
    }

    // contract: C-LIVE-4, C-SET-4
    [Fact]
    public void Live_background_is_off_by_default_keeps_the_freeze_value_and_survives_a_save_and_load()
    {
        Assert.False(new AppSettings().LiveBackground);
        Assert.False(new AppSettings().Normalize().LiveBackground);

        using var paths = new TestPaths();
        var log = new TestLog();
        using (var store = new JsonSettingsStore(paths, log))
        {
            store.Update(settings => settings with { LiveBackground = true, FrozenBackground = true });
            store.Flush();
        }

        using var restored = new JsonSettingsStore(paths, log);
        Assert.True(restored.Current.LiveBackground);
        Assert.True(restored.Current.FrozenBackground);
        Assert.Contains("\"liveBackground\"", File.ReadAllText(paths.SettingsFilePath));
    }

    [Fact]
    public void Full_settings_round_trip_uses_shared_names_and_preserves_per_tool_values()
    {
        using var paths = new TestPaths();
        var log = new TestLog();
        using (var store = new JsonSettingsStore(paths, log))
        {
            store.Update(settings => settings with
            {
                Tool = Tool.Text, ColorIndex = 3, Weight = 9, FontSize = 48, Opacity = 0.4,
                Theme = ThemeMode.Dark, FrozenBackground = false, TrayHintShown = true, FrozenBackgroundHintShown = true,
                Toolbar = new ToolbarSettings { Layout = ToolbarLayout.Vertical, DisplayId = "display-two", X = 130, Y = 240 },
                Shortcuts = new() { ["ToolPen"] = "Ctrl+Q", ["ToolArrow"] = null },
                ToolStyles = new() { ["Text"] = new ToolStyleSetting(48, 0.4), ["Pen"] = new ToolStyleSetting(12, 0.7) },
            });
            store.Flush();
        }
        using var restored = new JsonSettingsStore(paths, log);
        var actual = restored.Current;
        Assert.Equal(Tool.Text, actual.Tool);
        Assert.Equal(3, actual.ColorIndex);
        Assert.Equal(9, actual.Weight);
        Assert.Equal(48, actual.FontSize);
        Assert.Equal(0.4, actual.Opacity);
        Assert.Equal(ThemeMode.Dark, actual.Theme);
        Assert.False(actual.FrozenBackground);
        Assert.True(actual.TrayHintShown);
        Assert.True(actual.FrozenBackgroundHintShown);
        Assert.Equal(new ToolbarSettings { Layout = ToolbarLayout.Vertical, DisplayId = "display-two", X = 130, Y = 240 }, actual.Toolbar);
        Assert.Equal("Ctrl+Q", actual.Shortcuts["ToolPen"]);
        Assert.Null(actual.Shortcuts["ToolArrow"]);
        Assert.Equal(12, actual.GetToolStyles()[Tool.Pen].Primary);
        var json = JsonNode.Parse(File.ReadAllText(paths.SettingsFilePath))!;
        Assert.Equal(1, json["schemaVersion"]!.GetValue<int>());
        Assert.Equal("Text", json["tool"]!.GetValue<string>());
        Assert.False(File.Exists(paths.SettingsFilePath + ".tmp"));
    }

    // contract: C-SET-2
    [Fact]
    public void Corrupt_shared_vector_is_backed_up_and_defaults_are_used()
    {
        using var paths = new TestPaths();
        var corrupt = File.ReadAllText(SharedVectors.Path("settings/corrupt.json"));
        File.WriteAllText(paths.SettingsFilePath, corrupt);
        var log = new TestLog();
        using var store = new JsonSettingsStore(paths, log);
        Assert.Equal(corrupt, File.ReadAllText(paths.SettingsFilePath + ".bak"));
        Assert.Equal(Tool.Arrow, store.Current.Tool);
        Assert.True(store.Current.FrozenBackground);
        Assert.Single(log.Warnings);
        store.Update(settings => settings with { ColorIndex = 4 });
        store.Flush();
        Assert.Equal(corrupt, File.ReadAllText(paths.SettingsFilePath + ".bak"));
    }

    [Fact]
    public void Unknown_fields_and_actions_are_ignored_and_missing_fields_take_defaults()
    {
        using var paths = new TestPaths();
        File.WriteAllText(paths.SettingsFilePath, """
            {"schemaVersion":1,"other":{},"shortcuts":{"Unknown":"A","ToolPen":"broken","ToggleQuickAnnotate":null}}
            """);
        using var store = new JsonSettingsStore(paths, new TestLog());
        Assert.Equal(24, store.Current.FontSize);
        Assert.True(store.Current.FrozenBackground);
        Assert.Single(store.Current.Shortcuts);
        Assert.Null(store.Current.Shortcuts["QuickAnnotate"]);
    }

    [Theory]
    [InlineData("v0.json")]
    [InlineData("v1.json")]
    public void Shared_vectors_load_through_the_real_settings_store(string filename)
    {
        using var paths = new TestPaths();
        File.Copy(SharedVectors.Path("settings/" + filename), paths.SettingsFilePath);
        using var store = new JsonSettingsStore(paths, new TestLog());
        Assert.Equal(1, store.Current.SchemaVersion);
        Assert.Equal(24, store.Current.FontSize);
        Assert.True(store.Current.FrozenBackground);
        Assert.Equal(90, store.Current.Toolbar.Y);
        Assert.Equal("A", store.Current.Shortcuts["ToolArrow"]);
    }

    // contract: C-SET-2
    [Fact]
    public async Task Changes_are_debounced_into_one_atomic_save_of_the_latest_snapshot()
    {
        using var paths = new TestPaths();
        var log = new TestLog();
        using var store = new JsonSettingsStore(paths, log);
        for (var index = 0; index < 5; index++)
        {
            store.Update(settings => settings with { ColorIndex = index });
        }
        Assert.False(File.Exists(paths.SettingsFilePath));
        await log.Saved.Task.WaitAsync(TimeSpan.FromSeconds(5));
        using var restored = new JsonSettingsStore(paths, log);
        Assert.Equal(4, restored.Current.ColorIndex);
        Assert.Equal(1, log.SaveCount);
        Assert.False(File.Exists(paths.SettingsFilePath + ".tmp"));
    }

    [Fact]
    public void Missing_toolbar_display_falls_back_to_primary_and_clamps_the_position()
    {
        var primary = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.5, true);
        var secondary = new DisplayInfo("secondary", "Secondary", new PixelRect(-1920, 0, 1920, 1080), 1, false);
        var settings = new ToolbarSettings { DisplayId = "removed", X = 9000, Y = -50 };
        var display = ToolbarPlacement.ResolveDisplay(settings, [secondary, primary]);
        Assert.Same(primary, display);
        var placed = ToolbarPlacement.Restore(settings, display, 700, 80);
        Assert.Equal(580, placed.X);
        Assert.Equal(0, placed.Y);
        Assert.True(placed.X + placed.Width <= 1280);
        Assert.True(placed.Y + placed.Height <= 720);
        Assert.Same(secondary, ToolbarPlacement.ResolveDisplay(settings with { DisplayId = "secondary" }, [primary, secondary]));
    }
}