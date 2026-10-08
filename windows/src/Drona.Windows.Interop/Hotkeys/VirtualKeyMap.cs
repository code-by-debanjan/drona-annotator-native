using Drona.Core.Domain.Input;

namespace Drona.Windows.Interop.Hotkeys;

// Spec 5.4.5: KeyCode/ModifierKeys (OS-agnostic, Drona.Core) to Win32 virtual-key codes and the
// MOD_* flags RegisterHotKey expects.
public static class VirtualKeyMap
{
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;
    public const uint ModNoRepeat = 0x4000;

    public static uint ToModifiers(ModifierKeys modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(ModifierKeys.Ctrl)) result |= ModControl;
        if (modifiers.HasFlag(ModifierKeys.Shift)) result |= ModShift;
        if (modifiers.HasFlag(ModifierKeys.Alt)) result |= ModAlt;
        if (modifiers.HasFlag(ModifierKeys.Win)) result |= ModWin;
        return result;
    }

    public static uint ToVirtualKey(KeyCode key) => key switch
    {
        >= KeyCode.A and <= KeyCode.Z => (uint)('A' + (key - KeyCode.A)),
        >= KeyCode.D0 and <= KeyCode.D9 => (uint)('0' + (key - KeyCode.D0)),
        KeyCode.Escape => 0x1B,
        KeyCode.Delete => 0x2E,
        KeyCode.Comma => 0xBC, // VK_OEM_COMMA
        KeyCode.Tab => 0x09,
        KeyCode.F4 => 0x73,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "No virtual-key mapping for this KeyCode."),
    };
}
