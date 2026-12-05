using System.Windows.Input;

namespace AFKTOOL.WPF.Services;

public sealed class HotkeySpec
{
    public uint Modifiers { get; init; }
    public uint VirtualKey { get; init; }
    public string KeyToken { get; init; } = "";
    public string KeyDisplay { get; init; } = "";

    public static HotkeySpec? Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        var cleaned = text.Replace("<", "").Replace(">", "");
        var parts = cleaned.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return null;
        }

        uint modifiers = 0;
        Key? key = null;
        foreach (var raw in parts)
        {
            var token = raw.Trim().ToLowerInvariant();
            switch (token)
            {
                case "ctrl":
                case "control":
                    modifiers |= NativeMethods.MOD_CONTROL;
                    break;
                case "alt":
                    modifiers |= NativeMethods.MOD_ALT;
                    break;
                case "shift":
                    modifiers |= NativeMethods.MOD_SHIFT;
                    break;
                case "win":
                case "cmd":
                    modifiers |= NativeMethods.MOD_WIN;
                    break;
                default:
                    key = TokenToKey(token);
                    break;
            }
        }
        if (key is null)
        {
            return null;
        }
        return Create(key.Value, modifiers);
    }

    public static HotkeySpec FromKey(Key key, ModifierKeys modifierKeys)
    {
        uint modifiers = 0;
        if (modifierKeys.HasFlag(ModifierKeys.Control)) modifiers |= NativeMethods.MOD_CONTROL;
        if (modifierKeys.HasFlag(ModifierKeys.Alt)) modifiers |= NativeMethods.MOD_ALT;
        if (modifierKeys.HasFlag(ModifierKeys.Shift)) modifiers |= NativeMethods.MOD_SHIFT;
        if (modifierKeys.HasFlag(ModifierKeys.Windows)) modifiers |= NativeMethods.MOD_WIN;
        return Create(key, modifiers);
    }

    private static HotkeySpec Create(Key key, uint modifiers) => new()
    {
        Modifiers = modifiers,
        VirtualKey = (uint)KeyInterop.VirtualKeyFromKey(key),
        KeyToken = KeyToToken(key),
        KeyDisplay = KeyToDisplay(key),
    };

    public string ToStorage()
    {
        var parts = new List<string>();
        if ((Modifiers & NativeMethods.MOD_CONTROL) != 0) parts.Add("<ctrl>");
        if ((Modifiers & NativeMethods.MOD_ALT) != 0) parts.Add("<alt>");
        if ((Modifiers & NativeMethods.MOD_SHIFT) != 0) parts.Add("<shift>");
        if ((Modifiers & NativeMethods.MOD_WIN) != 0) parts.Add("<cmd>");
        parts.Add(KeyToken.StartsWith('<') ? KeyToken : KeyToken.ToLowerInvariant());
        return string.Join("+", parts);
    }

    public string Pretty()
    {
        var parts = new List<string>();
        if ((Modifiers & NativeMethods.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((Modifiers & NativeMethods.MOD_ALT) != 0) parts.Add("Alt");
        if ((Modifiers & NativeMethods.MOD_SHIFT) != 0) parts.Add("Shift");
        if ((Modifiers & NativeMethods.MOD_WIN) != 0) parts.Add("Win");
        parts.Add(KeyDisplay);
        return string.Join(" + ", parts);
    }

    public static bool IsModifier(Key key) => key is Key.LeftCtrl or Key.RightCtrl
        or Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift
        or Key.LWin or Key.RWin;

    private static Key? TokenToKey(string token)
    {
        if (token.Length == 1)
        {
            var ch = token[0];
            if (ch is >= 'a' and <= 'z')
            {
                return Enum.TryParse<Key>(char.ToUpperInvariant(ch).ToString(), out var letter) ? letter : null;
            }
            if (ch is >= '0' and <= '9')
            {
                return Enum.TryParse<Key>("D" + ch, out var digit) ? digit : null;
            }
        }
        return token switch
        {
            "space" => Key.Space,
            "enter" => Key.Enter,
            "return" => Key.Enter,
            "esc" => Key.Escape,
            "escape" => Key.Escape,
            "tab" => Key.Tab,
            _ => Enum.TryParse<Key>(token, true, out var named) ? named : null,
        };
    }

    private static string KeyToToken(Key key)
    {
        if (key is >= Key.A and <= Key.Z)
        {
            return key.ToString().ToLowerInvariant();
        }
        if (key is >= Key.D0 and <= Key.D9)
        {
            return ((int)key - (int)Key.D0).ToString();
        }
        if (key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return ((int)key - (int)Key.NumPad0).ToString();
        }
        return key switch
        {
            Key.Space => "<space>",
            Key.Enter => "<enter>",
            Key.Escape => "<esc>",
            Key.Tab => "<tab>",
            _ => "<" + key.ToString().ToLowerInvariant() + ">",
        };
    }

    private static string KeyToDisplay(Key key)
    {
        if (key is >= Key.A and <= Key.Z)
        {
            return key.ToString();
        }
        if (key is >= Key.D0 and <= Key.D9)
        {
            return ((int)key - (int)Key.D0).ToString();
        }
        if (key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return ((int)key - (int)Key.NumPad0).ToString();
        }
        return key switch
        {
            Key.Space => "Space",
            Key.Enter => "Enter",
            Key.Escape => "Esc",
            Key.Tab => "Tab",
            _ => key.ToString(),
        };
    }
}
