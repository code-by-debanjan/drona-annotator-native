using Drona.Core.Abstractions;
using Drona.Core.Domain.Input;
using Drona.Windows.Interop.Hotkeys;
using Drona.Windows.Interop.Native;
using Xunit;

namespace Drona.Windows.Interop.Tests.Hotkeys;

public class WindowsHotkeyServiceTests
{
    private const int ErrorHotkeyAlreadyRegistered = 1409;

    private sealed class FakeHotkeyNativeApi : IHotkeyNativeApi
    {
        public HashSet<int> Registered { get; } = [];

        public HashSet<(uint Modifiers, uint Vk)> TakenByAnotherProgram { get; } = [];

        public int RegisterCallCount { get; private set; }

        public int? RegisterHotKey(nint hwnd, int id, uint fsModifiers, uint vk)
        {
            RegisterCallCount++;
            if (TakenByAnotherProgram.Contains((fsModifiers, vk)))
            {
                return ErrorHotkeyAlreadyRegistered;
            }

            Registered.Add(id);
            return null;
        }

        public void UnregisterHotKey(nint hwnd, int id) => Registered.Remove(id);
    }

    private sealed class FakeMessageSource : IWindowMessageSource
    {
        public event Func<int, nint, nint, bool>? Message;

        public bool Raise(int msg, nint wParam) => Message?.Invoke(msg, wParam, nint.Zero) ?? false;
    }

    private static WindowsHotkeyService MakeService(out FakeHotkeyNativeApi api, out FakeMessageSource messages)
    {
        api = new FakeHotkeyNativeApi();
        messages = new FakeMessageSource();
        return new WindowsHotkeyService(api, messages, hwnd: 1);
    }

    [Fact]
    public void Delayed_registration_failure_is_reported_and_resume_can_recover()
    {
        using var service = MakeService(out var api, out var messages);
        var failures = new List<(AppAction Action, HotkeyResult Result)>();
        service.RegistrationFailed += (action, result) => failures.Add((action, result));
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);
        api.TakenByAnotherProgram.Add((VirtualKeyMap.ModNoRepeat, VirtualKeyMap.ToVirtualKey(KeyCode.A)));
        service.SetScopeActive(HotkeyScope.Drawing, true);
        Assert.Equal([(AppAction.ToolArrow, HotkeyResult.AlreadyInUse)], failures);
        Assert.False(messages.Raise(0x0312, 1));
        service.SuspendAll();
        api.TakenByAnotherProgram.Clear();
        service.ResumeAll();
        Assert.Single(api.Registered);
        Assert.True(messages.Raise(0x0312, 1));
    }

    [Fact]
    public void Queued_hotkey_messages_do_not_dispatch_after_suspend_or_scope_exit()
    {
        using var service = MakeService(out var api, out var messages);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);
        service.SetScopeActive(HotkeyScope.Drawing, true);
        var registered = api.Registered.Single();
        var presses = 0;
        service.Pressed += (_, _) => presses++;
        service.SuspendAll();
        Assert.False(messages.Raise(0x0312, registered));
        service.ResumeAll();
        Assert.True(messages.Raise(0x0312, registered));
        service.SetScopeActive(HotkeyScope.Drawing, false);
        Assert.False(messages.Raise(0x0312, registered));
        Assert.Equal(1, presses);
    }

    [Fact]
    public void Register_does_not_call_the_os_until_its_scope_is_active()
    {
        var service = MakeService(out var api, out _);

        var result = service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);

        Assert.Equal(HotkeyResult.Ok, result);
        Assert.Equal(0, api.RegisterCallCount);
    }

    // Given the toggle or Quick Annotate shortcut, then it works from any app in every state (Always
    // registers at startup and is independent of Drawing).
    // contract: C-KEY-1
    [Fact]
    public void SetScopeActive_registers_and_unregisters_only_that_scopes_bindings()
    {
        var service = MakeService(out var api, out _);
        service.Register(AppAction.QuickAnnotate, KeyCombo.Parse("F4"), HotkeyScope.Always);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);

        service.SetScopeActive(HotkeyScope.Always, true);
        Assert.Single(api.Registered);

        service.SetScopeActive(HotkeyScope.Drawing, true);
        Assert.Equal(2, api.Registered.Count);

        service.SetScopeActive(HotkeyScope.Drawing, false);
        Assert.Single(api.Registered); // Always stays registered

        service.SetScopeActive(HotkeyScope.Always, false);
        Assert.Empty(api.Registered);
    }

    [Fact]
    public void SetScopeActive_is_idempotent()
    {
        var service = MakeService(out var api, out _);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);

        service.SetScopeActive(HotkeyScope.Drawing, true);
        service.SetScopeActive(HotkeyScope.Drawing, true);

        Assert.Equal(1, api.RegisterCallCount);
    }

    // Given a rebind at runtime, then it takes effect without restarting.
    // contract: C-KEY-5
    [Fact]
    public void Rebinding_an_active_action_swaps_the_combo_without_a_gap_in_registration_count()
    {
        var service = MakeService(out var api, out _);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);
        service.SetScopeActive(HotkeyScope.Drawing, true);

        var result = service.Register(AppAction.ToolArrow, KeyCombo.Parse("R"), HotkeyScope.Drawing);

        Assert.Equal(HotkeyResult.Ok, result);
        Assert.Single(api.Registered);
    }

    // Given a combo already taken by another program, then registration fails with a clear message
    // and the old binding stays.
    // contract: C-KEY-5
    [Fact]
    public void Os_refusal_on_rebind_keeps_the_old_binding_registered_and_working()
    {
        var service = MakeService(out var api, out var messages);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);
        service.SetScopeActive(HotkeyScope.Drawing, true);
        var registeredIdBefore = api.Registered.Single();
        api.TakenByAnotherProgram.Add((VirtualKeyMap.ModNoRepeat, VirtualKeyMap.ToVirtualKey(KeyCode.R)));

        var result = service.Register(AppAction.ToolArrow, KeyCombo.Parse("R"), HotkeyScope.Drawing);

        Assert.Equal(HotkeyResult.AlreadyInUse, result);
        Assert.Equal([registeredIdBefore], api.Registered);

        AppAction? pressed = null;
        service.Pressed += (_, action) => pressed = action;
        messages.Raise(0x0312, registeredIdBefore);

        Assert.Equal(AppAction.ToolArrow, pressed);
    }

    [Fact]
    public void A_combo_taken_by_another_program_on_first_registration_leaves_the_action_unbound()
    {
        var service = MakeService(out var api, out _);
        api.TakenByAnotherProgram.Add((VirtualKeyMap.ModNoRepeat, VirtualKeyMap.ToVirtualKey(KeyCode.A)));
        service.SetScopeActive(HotkeyScope.Drawing, true);

        var result = service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);

        Assert.Equal(HotkeyResult.AlreadyInUse, result);
        Assert.Empty(api.Registered);
    }

    [Fact]
    public void Wm_hotkey_raises_pressed_for_the_bound_action()
    {
        var service = MakeService(out _, out var messages);
        service.Register(AppAction.Undo, KeyCombo.Parse("Ctrl+Z"), HotkeyScope.Always);
        service.SetScopeActive(HotkeyScope.Always, true);
        AppAction? pressed = null;
        service.Pressed += (_, action) => pressed = action;

        var handled = messages.Raise(0x0312, wParam: 1);

        Assert.True(handled);
        Assert.Equal(AppAction.Undo, pressed);
    }

    [Fact]
    public void Unknown_hotkey_id_is_not_handled()
    {
        var service = MakeService(out _, out var messages);

        var handled = messages.Raise(0x0312, wParam: 999);

        Assert.False(handled);
    }

    // Given a 10-minute session, then no registrations leak (the registration count returns to the
    // expected number).
    [Fact]
    public void Repeated_mode_toggling_never_leaks_registrations()
    {
        var service = MakeService(out var api, out _);
        service.Register(AppAction.QuickAnnotate, KeyCombo.Parse("F4"), HotkeyScope.Always);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);
        service.Register(AppAction.Undo, KeyCombo.Parse("Ctrl+Z"), HotkeyScope.Drawing);
        service.SetScopeActive(HotkeyScope.Always, true);

        for (var i = 0; i < 50; i++)
        {
            service.SetScopeActive(HotkeyScope.Drawing, true);
            Assert.Equal(3, api.Registered.Count);
            service.SetScopeActive(HotkeyScope.Drawing, false);
            Assert.Single(api.Registered);
        }
    }

    // contract: C-KEY-4
    [Fact]
    public void SuspendAll_unregisters_everything_and_ResumeAll_restores_the_active_scopes()
    {
        var service = MakeService(out var api, out _);
        service.Register(AppAction.QuickAnnotate, KeyCombo.Parse("F4"), HotkeyScope.Always);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);
        service.SetScopeActive(HotkeyScope.Always, true);
        service.SetScopeActive(HotkeyScope.Drawing, true);

        service.SuspendAll();
        Assert.Empty(api.Registered);

        service.ResumeAll();
        Assert.Equal(2, api.Registered.Count);
    }

    [Fact]
    public void SuspendAll_then_SetScopeActive_does_not_register_until_resumed()
    {
        var service = MakeService(out var api, out _);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);
        service.SuspendAll();

        service.SetScopeActive(HotkeyScope.Drawing, true);
        Assert.Empty(api.Registered);

        service.ResumeAll();
        Assert.Single(api.Registered);
    }

    [Fact]
    public void Unregister_removes_an_active_binding()
    {
        var service = MakeService(out var api, out _);
        service.Register(AppAction.ToolArrow, KeyCombo.Parse("A"), HotkeyScope.Drawing);
        service.SetScopeActive(HotkeyScope.Drawing, true);

        service.Unregister(AppAction.ToolArrow);

        Assert.Empty(api.Registered);
    }

    [Fact]
    public void Dispose_unregisters_every_active_binding()
    {
        var service = MakeService(out var api, out _);
        service.Register(AppAction.QuickAnnotate, KeyCombo.Parse("F4"), HotkeyScope.Always);
        service.SetScopeActive(HotkeyScope.Always, true);

        service.Dispose();

        Assert.Empty(api.Registered);
    }
}
