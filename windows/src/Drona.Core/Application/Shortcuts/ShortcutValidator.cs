using Drona.Core.Domain.Input;

namespace Drona.Core.Application.Shortcuts;

public enum ShortcutValidationKind
{
    Ok,
    Duplicate,
    Reserved,
}

// ToString() matches the "expect" strings in shared/test-vectors/shortcuts.json, e.g. "Duplicate:ToolArrow".
public readonly record struct ShortcutValidationResult
{
    private ShortcutValidationResult(ShortcutValidationKind kind, AppAction? duplicateOf)
    {
        Kind = kind;
        DuplicateOf = duplicateOf;
    }

    public ShortcutValidationKind Kind { get; }

    public AppAction? DuplicateOf { get; }

    public static ShortcutValidationResult Ok { get; } = new(ShortcutValidationKind.Ok, null);

    public static ShortcutValidationResult Reserved { get; } = new(ShortcutValidationKind.Reserved, null);

    public static ShortcutValidationResult Duplicate(AppAction otherAction) => new(ShortcutValidationKind.Duplicate, otherAction);

    public override string ToString() =>
        Kind == ShortcutValidationKind.Duplicate ? $"Duplicate:{DuplicateOf}" : Kind.ToString();
}

// Spec 3.6: no duplicate bindings, reserved OS combos rejected. The reserved-combo check is
// supplied by the caller because it is OS-specific (Windows: Drona.Wpf.Composition.WindowsReservedShortcuts).
public static class ShortcutValidator
{
    public static ShortcutValidationResult Validate(AppAction action, KeyCombo combo, ShortcutMap map, Func<KeyCombo, bool> isReserved)
    {
        if (isReserved(combo))
        {
            return ShortcutValidationResult.Reserved;
        }

        foreach (var (otherAction, otherCombo) in map.Bindings)
        {
            if (otherAction != action && otherCombo == combo)
            {
                return ShortcutValidationResult.Duplicate(otherAction);
            }
        }

        return ShortcutValidationResult.Ok;
    }
}
