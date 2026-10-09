using Drona.Core.Abstractions;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Input;
using Drona.Wpf.Settings;
using Xunit;

namespace Drona.Wpf.Tests.Settings;

public class ShortcutEditorTests
{
    private sealed class FakeHotkeys : IHotkeyService
    {
        public bool Suspended { get; private set; }
        public KeyCombo? Refused { get; set; }
        public Dictionary<AppAction, KeyCombo> Bindings { get; } = [];
        public HotkeyResult Register(AppAction action, KeyCombo combo, HotkeyScope scope)
        {
            if (combo == Refused) { return HotkeyResult.AlreadyInUse; }
            if (Bindings.Any(entry => entry.Key != action && entry.Value == combo)) { return HotkeyResult.AlreadyInUse; }
            Bindings[action] = combo;
            return HotkeyResult.Ok;
        }
        public void Unregister(AppAction action) => Bindings.Remove(action);
        public void SetScopeActive(HotkeyScope scope, bool active) { }
        public void SuspendAll() => Suspended = true;
        public void ResumeAll() => Suspended = false;
        public event EventHandler<AppAction>? Pressed { add { } remove { } }
    }

    [Fact]
    public void A_failed_reset_rolls_back_all_bindings_and_dispose_ends_recording()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new FakeHotkeys();
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var pen = editor.Rows.Single(row => row.Action == AppAction.ToolPen);
        editor.BeginRecording(pen);
        editor.Capture(KeyCombo.Parse("Q"));
        hotkeys.Refused = KeyCombo.Parse("P");
        editor.ResetCommand.Execute(null);
        Assert.Equal(KeyCombo.Parse("Q"), map.Get(AppAction.ToolPen));
        Assert.Equal(KeyCombo.Parse("Q"), hotkeys.Bindings[AppAction.ToolPen]);
        editor.BeginRecording(pen);
        editor.Dispose();
        Assert.False(hotkeys.Suspended);
    }

    // contract: C-KEY-3,C-KEY-4,C-KEY-5
    [Fact]
    public void Recording_suspends_hotkeys_rebinds_immediately_and_keeps_old_binding_on_refusal()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new FakeHotkeys();
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        using var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var pen = editor.Rows.Single(row => row.Action == AppAction.ToolPen);
        editor.BeginRecording(pen);
        Assert.True(hotkeys.Suspended);
        editor.Capture(KeyCombo.Parse("Q"));
        Assert.False(hotkeys.Suspended);
        Assert.Equal("Q", pen.Combo);
        hotkeys.Refused = KeyCombo.Parse("B");
        editor.BeginRecording(pen);
        editor.Capture(hotkeys.Refused);
        Assert.Equal("Q", pen.Combo);
        Assert.Contains("previous", editor.Status);
    }

    [Fact]
    public void Duplicate_offers_swap_reserved_is_rejected_and_cancel_resumes_hotkeys()
    {
        var map = new ShortcutMap(DefaultShortcuts.Windows);
        var hotkeys = new FakeHotkeys();
        using var bindings = new ShortcutBindingCoordinator(map, hotkeys);
        using var editor = new ShortcutEditorViewModel(map, hotkeys, bindings);
        var pen = editor.Rows.Single(row => row.Action == AppAction.ToolPen);
        editor.BeginRecording(pen);
        editor.Capture(KeyCombo.Parse("A"));
        Assert.True(editor.HasConflict);
        Assert.Equal("P", pen.Combo);
        editor.SwapCommand.Execute(null);
        Assert.Equal(KeyCombo.Parse("A"), map.Get(AppAction.ToolPen));
        Assert.Equal(KeyCombo.Parse("P"), map.Get(AppAction.ToolArrow));
        editor.BeginRecording(pen);
        editor.Capture(KeyCombo.Parse("Alt+F4"));
        Assert.Contains("reserved", editor.Status);
        editor.BeginRecording(pen);
        editor.Cancel();
        Assert.False(hotkeys.Suspended);
        editor.ResetCommand.Execute(null);
        Assert.Equal(KeyCombo.Parse("P"), map.Get(AppAction.ToolPen));
        Assert.DoesNotContain(AppAction.OpenSettings, hotkeys.Bindings.Keys);
    }
}