using Drona.Core.Abstractions;
using Drona.Core.Domain.Input;

namespace Drona.Core.Application.Shortcuts;

public sealed class ShortcutBindingCoordinator : IDisposable
{
    private readonly IHotkeyService _hotkeys;
    private readonly ShortcutMap _map;
    private Dictionary<AppAction, KeyCombo?> _applied;
    private bool _updating;

    public ShortcutBindingCoordinator(ShortcutMap map, IHotkeyService hotkeys)
    {
        _map = map;
        _hotkeys = hotkeys;
        _applied = map.Bindings.ToDictionary(entry => entry.Key, entry => entry.Value);
        foreach (var (action, combo) in _applied)
        {
            if (combo is not null && action != AppAction.OpenSettings)
            {
                _hotkeys.Register(action, combo, ShortcutScopes.For(action));
            }
        }
        _map.Changed += OnMapChanged;
    }

    public HotkeyResult Set(AppAction action, KeyCombo? combo)
    {
        if (action != AppAction.OpenSettings)
        {
            if (combo is null) { _hotkeys.Unregister(action); }
            else
            {
                var result = _hotkeys.Register(action, combo, ShortcutScopes.For(action));
                if (result != HotkeyResult.Ok) { return result; }
            }
        }
        var next = new Dictionary<AppAction, KeyCombo?>(_applied) { [action] = combo };
        Commit(next);
        return HotkeyResult.Ok;
    }

    public HotkeyResult Swap(AppAction first, AppAction second)
    {
        var next = new Dictionary<AppAction, KeyCombo?>(_applied);
        (next[first], next[second]) = (next.GetValueOrDefault(second), next.GetValueOrDefault(first));
        return ApplyBatch(next);
    }

    public HotkeyResult ResetDefaults() => ApplyBatch(new Dictionary<AppAction, KeyCombo?>(DefaultShortcuts.Windows));

    private HotkeyResult ApplyBatch(Dictionary<AppAction, KeyCombo?> next)
    {
        var changed = _applied.Keys.Union(next.Keys).Where(action => _applied.GetValueOrDefault(action) != next.GetValueOrDefault(action)).ToArray();
        foreach (var action in changed.Where(action => action != AppAction.OpenSettings)) { _hotkeys.Unregister(action); }
        foreach (var action in changed.Where(action => action != AppAction.OpenSettings))
        {
            var combo = next.GetValueOrDefault(action);
            if (combo is null) { continue; }
            var result = _hotkeys.Register(action, combo, ShortcutScopes.For(action));
            if (result == HotkeyResult.Ok) { continue; }
            foreach (var rollback in changed.Where(action => action != AppAction.OpenSettings)) { _hotkeys.Unregister(rollback); }
            foreach (var rollback in changed.Where(action => action != AppAction.OpenSettings))
            {
                if (_applied.GetValueOrDefault(rollback) is { } previous)
                {
                    _hotkeys.Register(rollback, previous, ShortcutScopes.For(rollback));
                }
            }
            return result;
        }
        Commit(next);
        return HotkeyResult.Ok;
    }

    private void Commit(Dictionary<AppAction, KeyCombo?> next)
    {
        _applied = next;
        _updating = true;
        try { _map.ResetToDefaults(next); }
        finally { _updating = false; }
    }

    private void OnMapChanged(object? sender, EventArgs e)
    {
        if (_updating) { return; }
        var next = _map.Bindings.ToDictionary(entry => entry.Key, entry => entry.Value);
        if (ApplyBatch(next) != HotkeyResult.Ok) { Commit(new Dictionary<AppAction, KeyCombo?>(_applied)); }
    }

    public void Dispose() => _map.Changed -= OnMapChanged;
}