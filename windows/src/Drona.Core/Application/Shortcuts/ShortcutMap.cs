using Drona.Core.Domain.Input;

namespace Drona.Core.Application.Shortcuts;

// Spec 3.6: the current bindings, starting from an OS default table and mutable from the editor
// (Scenario 19). Null means unassigned.
public sealed class ShortcutMap
{
    private readonly Dictionary<AppAction, KeyCombo?> _bindings;

    public ShortcutMap(IReadOnlyDictionary<AppAction, KeyCombo?> defaults)
    {
        _bindings = new Dictionary<AppAction, KeyCombo?>(defaults);
    }

    public event EventHandler? Changed;

    public IEnumerable<KeyValuePair<AppAction, KeyCombo?>> Bindings => _bindings;

    public KeyCombo? Get(AppAction action) => _bindings.TryGetValue(action, out var combo) ? combo : null;

    public void Set(AppAction action, KeyCombo? combo)
    {
        _bindings[action] = combo;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void ResetToDefaults(IReadOnlyDictionary<AppAction, KeyCombo?> defaults)
    {
        _bindings.Clear();
        foreach (var (action, combo) in defaults)
        {
            _bindings[action] = combo;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
