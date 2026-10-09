using Drona.Core.Abstractions;
using Drona.Core.Domain.Input;
using Drona.Windows.Interop.Native;

namespace Drona.Windows.Interop.Hotkeys;

// Spec 5.4.5 / Roadmap Scenario 14 (KEY-2): registers real global hotkeys scoped to HotkeyScope, so
// a Drawing-only binding never fires while Drona is Background or ClickThroughWithToolbar (decision
// D9). Uses the MessageWindow (Drona.Wpf.Composition) through IWindowMessageSource to stay WPF-free.
public sealed class WindowsHotkeyService : IHotkeyService, IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int ErrorHotkeyAlreadyRegistered = 1409;

    private sealed record Binding(AppAction Action, KeyCombo Combo, HotkeyScope Scope, int Id);

    private readonly IHotkeyNativeApi _api;
    private readonly IWindowMessageSource _messageSource;
    private readonly nint _hwnd;
    private readonly Dictionary<AppAction, Binding> _bindings = [];
    private readonly Dictionary<int, AppAction> _actionsById = [];
    private readonly HashSet<int> _registeredIds = [];
    private readonly HashSet<HotkeyScope> _activeScopes = [];
    private int _nextId = 1;
    private bool _suspended;

    public WindowsHotkeyService(IHotkeyNativeApi api, IWindowMessageSource messageSource, nint hwnd)
    {
        _api = api;
        _messageSource = messageSource;
        _hwnd = hwnd;
        _messageSource.Message += OnMessage;
    }

    public event EventHandler<AppAction>? Pressed;
    public event Action<AppAction, HotkeyResult>? RegistrationFailed;

    // Spec 3.6 / Roadmap: if the OS refuses the new combo, the old binding for this action (if any)
    // stays registered and active - nothing is touched until the new one actually succeeds.
    public HotkeyResult Register(AppAction action, KeyCombo combo, HotkeyScope scope)
    {
        _bindings.TryGetValue(action, out var previous);
        var candidate = new Binding(action, combo, scope, _nextId++);

        if (!ShouldBeRegistered(scope))
        {
            ReplaceBinding(previous, candidate);
            return HotkeyResult.Ok;
        }

        var result = RegisterNow(candidate);
        if (result != HotkeyResult.Ok)
        {
            return result;
        }

        ReplaceBinding(previous, candidate);
        return HotkeyResult.Ok;
    }

    public void Unregister(AppAction action)
    {
        if (!_bindings.Remove(action, out var binding))
        {
            return;
        }

        _actionsById.Remove(binding.Id);
        UnregisterNow(binding);
    }

    // Decision D9: Drawing-scope bindings register only while a Drawing state is active
    // (ModeController drives this through IModeEffects.SetHotkeyScopeActive); Always registers at
    // startup and stays registered for the rest of the session.
    public void SetScopeActive(HotkeyScope scope, bool active)
    {
        if (active ? !_activeScopes.Add(scope) : !_activeScopes.Remove(scope))
        {
            return; // already in the requested state
        }

        if (_suspended)
        {
            return; // bindings come back (or not) in ResumeAll, based on the scope state at that time
        }

        foreach (var binding in BindingsIn(scope))
        {
            if (active)
            {
                RegisterNow(binding);
            }
            else
            {
                UnregisterNow(binding);
            }
        }
    }

    public void SuspendAll()
    {
        if (_suspended)
        {
            return;
        }

        _suspended = true;
        foreach (var binding in _bindings.Values.Where(b => ShouldBeRegisteredIgnoringSuspend(b.Scope)))
        {
            UnregisterNow(binding);
        }
    }

    public void ResumeAll()
    {
        if (!_suspended)
        {
            return;
        }

        _suspended = false;
        foreach (var binding in _bindings.Values.Where(b => ShouldBeRegisteredIgnoringSuspend(b.Scope)))
        {
            RegisterNow(binding);
        }
    }

    public void Dispose()
    {
        _messageSource.Message -= OnMessage;
        foreach (var binding in _bindings.Values)
        {
            UnregisterNow(binding);
        }

        _bindings.Clear();
        _actionsById.Clear();
    }

    private IEnumerable<Binding> BindingsIn(HotkeyScope scope) => _bindings.Values.Where(b => b.Scope == scope);

    private bool ShouldBeRegisteredIgnoringSuspend(HotkeyScope scope) => _activeScopes.Contains(scope);

    private bool ShouldBeRegistered(HotkeyScope scope) => !_suspended && ShouldBeRegisteredIgnoringSuspend(scope);

    private void ReplaceBinding(Binding? previous, Binding candidate)
    {
        if (previous is not null)
        {
            _actionsById.Remove(previous.Id);
            UnregisterNow(previous);
        }

        _bindings[candidate.Action] = candidate;
        _actionsById[candidate.Id] = candidate.Action;
    }

    private HotkeyResult RegisterNow(Binding binding)
    {
        var modifiers = VirtualKeyMap.ToModifiers(binding.Combo.Modifiers) | VirtualKeyMap.ModNoRepeat;
        var vk = VirtualKeyMap.ToVirtualKey(binding.Combo.Key);
        var error = _api.RegisterHotKey(_hwnd, binding.Id, modifiers, vk);
        var result = error switch
        {
            null => HotkeyResult.Ok,
            ErrorHotkeyAlreadyRegistered => HotkeyResult.AlreadyInUse,
            _ => HotkeyResult.Failed,
        };
        if (result == HotkeyResult.Ok) { _registeredIds.Add(binding.Id); }
        else
        {
            _registeredIds.Remove(binding.Id);
            RegistrationFailed?.Invoke(binding.Action, result);
        }
        return result;
    }

    private void UnregisterNow(Binding binding)
    {
        if (_registeredIds.Remove(binding.Id)) { _api.UnregisterHotKey(_hwnd, binding.Id); }
    }

    private bool OnMessage(int msg, nint wParam, nint lParam)
    {
        if (msg != WM_HOTKEY || !_registeredIds.Contains((int)wParam)
            || !_actionsById.TryGetValue((int)wParam, out var action)
            || !ShouldBeRegistered(_bindings[action].Scope))
        {
            return false;
        }

        Pressed?.Invoke(this, action);
        return true;
    }
}
