using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Input;
using Xunit;

namespace Drona.Core.Tests.Application;

public class ShortcutMapTests
{
    [Fact]
    public void Get_returns_the_seeded_default()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);

        Assert.Equal(KeyCombo.Parse("A"), map.Get(AppAction.ToolArrow));
        Assert.Null(map.Get(AppAction.QuickAnnotate));
    }

    [Fact]
    public void Set_overwrites_a_binding_and_raises_changed()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var raised = 0;
        map.Changed += (_, _) => raised++;

        map.Set(AppAction.ToolArrow, KeyCombo.Parse("R"));

        Assert.Equal(KeyCombo.Parse("R"), map.Get(AppAction.ToolArrow));
        Assert.Equal(1, raised);
    }

    // Given reset to defaults, then the table matches Spec 3.6 for that OS and Quick Annotate stays unassigned.
    [Fact]
    public void ResetToDefaults_restores_every_binding()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        map.Set(AppAction.ToolArrow, KeyCombo.Parse("R"));
        map.Set(AppAction.QuickAnnotate, KeyCombo.Parse("Q"));

        map.ResetToDefaults(DefaultShortcuts.Windows);

        foreach (var (action, combo) in DefaultShortcuts.Windows)
        {
            Assert.Equal(combo, map.Get(action));
        }

        Assert.Null(map.Get(AppAction.QuickAnnotate));
    }
}
