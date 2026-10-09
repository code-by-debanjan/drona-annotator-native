using System.Windows.Controls;
using System.Windows.Input;
using Drona.Core.Domain.Input;
using CoreModifiers = Drona.Core.Domain.Input.ModifierKeys;

namespace Drona.Wpf.Settings;

public sealed class ShortcutRecorder : Button
{
    public static KeyCombo? ReadCombo(KeyEventArgs args)
    {
        var key = args.Key == Key.System ? args.SystemKey : args.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
        {
            return null;
        }
        if (!Enum.TryParse<KeyCode>(key == Key.OemComma ? "Comma" : key.ToString(), out var code))
        {
            return null;
        }
        var modifiers = CoreModifiers.None;
        if (Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control)) { modifiers |= CoreModifiers.Ctrl; }
        if (Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift)) { modifiers |= CoreModifiers.Shift; }
        if (Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Alt)) { modifiers |= CoreModifiers.Alt; }
        if (Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Windows)) { modifiers |= CoreModifiers.Win; }
        return new KeyCombo(modifiers, code);
    }
}