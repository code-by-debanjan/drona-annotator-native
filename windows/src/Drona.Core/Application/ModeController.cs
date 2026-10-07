using Drona.Core.Abstractions;

namespace Drona.Core.Application;

// Spec 3.1: one place owning the four states and their side effects. HideToolbar is not in the
// table - it always returns to whichever state (Background or QuickDrawing) was active before the
// toolbar was shown, tracked separately in _modeBeforeToolbar.
public sealed class ModeController(IModeEffects effects)
{
    private static readonly Dictionary<(AppMode From, ModeEvent Event), AppMode> Table = new()
    {
        [(AppMode.Background, ModeEvent.QuickAnnotate)] = AppMode.QuickDrawing,
        [(AppMode.Background, ModeEvent.ShowToolbar)] = AppMode.Drawing,
        [(AppMode.Background, ModeEvent.ToggleClickThrough)] = AppMode.Drawing,
        [(AppMode.QuickDrawing, ModeEvent.QuickAnnotate)] = AppMode.Background,
        [(AppMode.QuickDrawing, ModeEvent.Escape)] = AppMode.Background,
        [(AppMode.QuickDrawing, ModeEvent.ToggleClickThrough)] = AppMode.Background,
        [(AppMode.QuickDrawing, ModeEvent.ShowToolbar)] = AppMode.Drawing,
        [(AppMode.Drawing, ModeEvent.ToggleClickThrough)] = AppMode.ClickThroughWithToolbar,
        [(AppMode.Drawing, ModeEvent.Escape)] = AppMode.Background,
        [(AppMode.ClickThroughWithToolbar, ModeEvent.ToggleClickThrough)] = AppMode.Drawing,
    };

    private AppMode _modeBeforeToolbar = AppMode.Background;

    public AppMode Current { get; private set; } = AppMode.Background;

    public event EventHandler? ModeChanged;

    public void Handle(ModeEvent modeEvent)
    {
        var previous = Current;
        AppMode next;

        if (modeEvent == ModeEvent.HideToolbar && previous is AppMode.Drawing or AppMode.ClickThroughWithToolbar)
        {
            next = _modeBeforeToolbar;
        }
        else if (!Table.TryGetValue((previous, modeEvent), out next))
        {
            return; // no transition defined for this (state, event) pair; ignore
        }

        if (next == AppMode.Drawing && previous is AppMode.Background or AppMode.QuickDrawing)
        {
            _modeBeforeToolbar = previous;
        }

        Current = next;
        Apply(previous, next);
        ModeChanged?.Invoke(this, EventArgs.Empty);
    }

    // Re-applies the current state's effects again, e.g. after a display change (Scenario 8).
    public void Reapply() => Apply(Current, Current);

    private void Apply(AppMode previous, AppMode next)
    {
        var row = EffectsFor(next);
        effects.SetOverlaysClickThrough(row.ClickThrough);
        effects.SetToolbarVisible(row.Toolbar);
        effects.SetHotkeyScopeActive(HotkeyScope.Drawing, row.DrawingScope);
        if (row.FrozenBackground)
        {
            effects.BeginFrozenBackgroundCapture();
        }
        else
        {
            effects.ReleaseFrozenBackground();
        }
    }

    private static ModeEffectsRow EffectsFor(AppMode mode) => mode switch
    {
        AppMode.Background => new ModeEffectsRow(ClickThrough: true, Toolbar: false, DrawingScope: false, FrozenBackground: false),
        AppMode.QuickDrawing => new ModeEffectsRow(ClickThrough: false, Toolbar: false, DrawingScope: true, FrozenBackground: true),
        AppMode.Drawing => new ModeEffectsRow(ClickThrough: false, Toolbar: true, DrawingScope: true, FrozenBackground: true),
        AppMode.ClickThroughWithToolbar => new ModeEffectsRow(ClickThrough: true, Toolbar: true, DrawingScope: false, FrozenBackground: false),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    private readonly record struct ModeEffectsRow(bool ClickThrough, bool Toolbar, bool DrawingScope, bool FrozenBackground);
}
