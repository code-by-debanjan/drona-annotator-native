namespace Drona.Core.Domain.Input;

// Spec 3.11: persisted and displayed as e.g. "Ctrl+Shift+Z", "A", "Ctrl+,", "Ctrl+Shift+Del", "Esc".
public sealed record KeyCombo(ModifierKeys Modifiers, KeyCode Key)
{
    public static KeyCombo Parse(string text)
    {
        var modifiers = ModifierKeys.None;
        KeyCode? key = null;

        foreach (var token in text.Split('+'))
        {
            switch (token)
            {
                case "Ctrl": modifiers |= ModifierKeys.Ctrl; break;
                case "Shift": modifiers |= ModifierKeys.Shift; break;
                case "Alt": modifiers |= ModifierKeys.Alt; break;
                case "Win": modifiers |= ModifierKeys.Win; break;
                default: key = TokenToKey(token); break;
            }
        }

        if (key is null)
        {
            throw new FormatException($"No key token found in key combo '{text}'.");
        }

        return new KeyCombo(modifiers, key.Value);
    }

    public override string ToString()
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(ModifierKeys.Ctrl))
        {
            parts.Add("Ctrl");
        }

        if (Modifiers.HasFlag(ModifierKeys.Shift))
        {
            parts.Add("Shift");
        }

        if (Modifiers.HasFlag(ModifierKeys.Alt))
        {
            parts.Add("Alt");
        }

        if (Modifiers.HasFlag(ModifierKeys.Win))
        {
            parts.Add("Win");
        }

        parts.Add(KeyToToken(Key));
        return string.Join('+', parts);
    }

    private static string KeyToToken(KeyCode key) => key switch
    {
        KeyCode.Escape => "Esc",
        KeyCode.Delete => "Del",
        KeyCode.Comma => ",",
        >= KeyCode.D0 and <= KeyCode.D9 => ((int)(key - KeyCode.D0)).ToString(),
        _ => key.ToString(),
    };

    private static KeyCode TokenToKey(string token) => token switch
    {
        "Esc" => KeyCode.Escape,
        "Del" => KeyCode.Delete,
        "," => KeyCode.Comma,
        "0" => KeyCode.D0,
        "1" => KeyCode.D1,
        "2" => KeyCode.D2,
        "3" => KeyCode.D3,
        "4" => KeyCode.D4,
        "5" => KeyCode.D5,
        "6" => KeyCode.D6,
        "7" => KeyCode.D7,
        "8" => KeyCode.D8,
        "9" => KeyCode.D9,
        _ => Enum.Parse<KeyCode>(token),
    };
}
