using Drona.Core.Abstractions;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Input;
using Xunit;

namespace Drona.Core.Tests.Application;

public class ShortcutScopesTests
{
    [Theory]
    [InlineData(AppAction.QuickAnnotate)]
    [InlineData(AppAction.ToggleClickThrough)]
    public void Always_scope_actions(AppAction action)
    {
        Assert.Equal(HotkeyScope.Always, ShortcutScopes.For(action));
    }

    [Theory]
    [InlineData(AppAction.ToolArrow)]
    [InlineData(AppAction.Undo)]
    [InlineData(AppAction.OpenSettings)]
    [InlineData(AppAction.ToggleFrozenBackground)]
    [InlineData(AppAction.RefreshBackground)]
    public void Drawing_scope_actions(AppAction action)
    {
        Assert.Equal(HotkeyScope.Drawing, ShortcutScopes.For(action));
    }

    // contract: C-KEY-2
    [Fact]
    public void Frozen_background_actions_exist_in_drawing_scope_and_are_unassigned()
    {
        Assert.Equal(HotkeyScope.Drawing, ShortcutScopes.For(AppAction.ToggleFrozenBackground));
        Assert.Equal(HotkeyScope.Drawing, ShortcutScopes.For(AppAction.RefreshBackground));
        Assert.Null(DefaultShortcuts.Windows[AppAction.ToggleFrozenBackground]);
        Assert.Null(DefaultShortcuts.Windows[AppAction.RefreshBackground]);
    }
}
