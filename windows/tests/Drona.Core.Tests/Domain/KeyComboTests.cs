using System.Text.Json;
using Drona.Core.Domain.Input;
using Xunit;

namespace Drona.Core.Tests.Domain;

public class KeyComboTests
{
    [Theory]
    [InlineData("A", ModifierKeys.None, KeyCode.A)]
    [InlineData("Ctrl+Z", ModifierKeys.Ctrl, KeyCode.Z)]
    [InlineData("Ctrl+Shift+Z", ModifierKeys.Ctrl | ModifierKeys.Shift, KeyCode.Z)]
    [InlineData("Ctrl+Shift+Del", ModifierKeys.Ctrl | ModifierKeys.Shift, KeyCode.Delete)]
    [InlineData("Ctrl+,", ModifierKeys.Ctrl, KeyCode.Comma)]
    [InlineData("Esc", ModifierKeys.None, KeyCode.Escape)]
    public void Parses_and_round_trips_known_formats(string text, ModifierKeys modifiers, KeyCode key)
    {
        var combo = KeyCombo.Parse(text);

        Assert.Equal(modifiers, combo.Modifiers);
        Assert.Equal(key, combo.Key);
        Assert.Equal(text, combo.ToString());
    }

    // contract: C-KEY-2
    [Fact]
    public void Matches_the_shared_windows_defaults_vector()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("shortcuts.json")));
        var windowsDefaults = document.RootElement.GetProperty("defaults").GetProperty("windows");

        Assert.Equal(
            windowsDefaults.GetProperty("ToolArrow").GetString(),
            DefaultShortcuts.Windows[AppAction.ToolArrow]!.ToString());
        Assert.Equal(
            windowsDefaults.GetProperty("Undo").GetString(),
            DefaultShortcuts.Windows[AppAction.Undo]!.ToString());
    }

    [Fact]
    public void Unassigned_actions_have_no_default_combo()
    {
        Assert.Null(DefaultShortcuts.Windows[AppAction.QuickAnnotate]);
        Assert.Null(DefaultShortcuts.Windows[AppAction.SelectColor5]);
    }

    // Given shortcuts.json, then every parse/format round trip gives the expected result. The
    // "Cmd"-prefixed entries are macOS-only and are exercised by DronaCore's own tests once that
    // app exists (shared/phase.json still marks macos "pending").
    [Fact]
    public void Round_trips_the_shared_vector_combos()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("shortcuts.json")));
        var roundTrip = document.RootElement.GetProperty("roundTrip").EnumerateArray()
            .Select(e => e.GetString()!)
            .Where(text => !text.StartsWith("Cmd", StringComparison.Ordinal));

        foreach (var text in roundTrip)
        {
            Assert.Equal(text, KeyCombo.Parse(text).ToString());
        }
    }
}
