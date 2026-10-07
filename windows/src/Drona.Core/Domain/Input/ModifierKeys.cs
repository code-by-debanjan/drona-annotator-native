namespace Drona.Core.Domain.Input;

[Flags]
public enum ModifierKeys
{
    None = 0,
    Ctrl = 1 << 0,
    Shift = 1 << 1,
    Alt = 1 << 2,
    Win = 1 << 3,
}
