using System.Text.Json;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Input;
using Xunit;

namespace Drona.Core.Tests.Application;

public class ShortcutValidatorTests
{
    // contract: C-KEY-3
    [Fact]
    public void Matches_the_shared_windows_validation_vector()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);

        // Stand-in for the OS-specific reserved list (Drona.Wpf.Composition.WindowsReservedShortcuts
        // in the real app); Core.Tests cannot reference Drona.Wpf (Drona.Architecture.Tests enforces this).
        bool IsReserved(KeyCombo combo) => combo == KeyCombo.Parse("Alt+F4");

        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("shortcuts.json")));
        var cases = document.RootElement.GetProperty("validation").EnumerateArray()
            .Where(c => c.GetProperty("os").GetString() == "windows");

        foreach (var testCase in cases)
        {
            var action = Enum.Parse<AppAction>(testCase.GetProperty("action").GetString()!);
            var combo = KeyCombo.Parse(testCase.GetProperty("combo").GetString()!);
            var expected = testCase.GetProperty("expect").GetString();

            var result = ShortcutValidator.Validate(action, combo, map, IsReserved);

            Assert.Equal(expected, result.ToString());
        }
    }

    [Fact]
    public void Duplicate_names_the_other_action()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);

        var result = ShortcutValidator.Validate(AppAction.ToolPen, KeyCombo.Parse("A"), map, _ => false);

        Assert.Equal(ShortcutValidationKind.Duplicate, result.Kind);
        Assert.Equal(AppAction.ToolArrow, result.DuplicateOf);
    }

    [Fact]
    public void Reassigning_an_action_to_its_own_combo_is_not_a_duplicate()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);

        var result = ShortcutValidator.Validate(AppAction.ToolArrow, KeyCombo.Parse("A"), map, _ => false);

        Assert.Equal(ShortcutValidationResult.Ok, result);
    }

    [Fact]
    public void Unassigned_combo_is_ok()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);

        var result = ShortcutValidator.Validate(AppAction.QuickAnnotate, KeyCombo.Parse("F4"), map, _ => false);

        Assert.Equal(ShortcutValidationResult.Ok, result);
    }
}
