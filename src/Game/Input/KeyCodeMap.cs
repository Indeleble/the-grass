using System.Collections.Generic;
using Godot;

namespace TheGrass.Game.Input;

/// <summary>
/// Names the keys of the engine as <c>Presentation</c> and the data do: the UI Events <c>code</c> of the physical
/// place, and the letter that the player's layout writes on it.
/// </summary>
public static class KeyCodeMap
{
    private static readonly Dictionary<Key, string> Named = new()
    {
        [Key.Space] = "Space",
        [Key.Enter] = "Enter",
        [Key.Escape] = "Escape",
        [Key.Tab] = "Tab",
        [Key.Backspace] = "Backspace",
        [Key.Delete] = "Delete",
        [Key.Insert] = "Insert",
        [Key.Home] = "Home",
        [Key.End] = "End",
        [Key.Pageup] = "PageUp",
        [Key.Pagedown] = "PageDown",
        [Key.Up] = "ArrowUp",
        [Key.Down] = "ArrowDown",
        [Key.Left] = "ArrowLeft",
        [Key.Right] = "ArrowRight",
        [Key.Quoteleft] = "Backquote",
        [Key.Minus] = "Minus",
        [Key.Equal] = "Equal",
        [Key.Bracketleft] = "BracketLeft",
        [Key.Bracketright] = "BracketRight",
        [Key.Backslash] = "Backslash",
        [Key.Semicolon] = "Semicolon",
        [Key.Apostrophe] = "Quote",
        [Key.Comma] = "Comma",
        [Key.Period] = "Period",
        [Key.Slash] = "Slash",
        [Key.Section] = "IntlBackslash",
        [Key.KpAdd] = "NumpadAdd",
        [Key.KpSubtract] = "NumpadSubtract",
        [Key.KpMultiply] = "NumpadMultiply",
        [Key.KpDivide] = "NumpadDivide",
        [Key.KpPeriod] = "NumpadDecimal",
        [Key.KpEnter] = "NumpadEnter",
    };

    private static readonly Dictionary<Key, string> Codes = BuildCodes();

    /// <returns>Null for a key that no binding can name.</returns>
    public static string? PhysicalCode(Key physical, KeyLocation location) => physical switch
    {
        Key.Shift => Sided("Shift", location),
        Key.Ctrl => Sided("Control", location),
        Key.Alt => Sided("Alt", location),
        _ => Codes.GetValueOrDefault(physical),
    };

    /// <returns>The lower case letter, or an empty text for a key that writes none.</returns>
    public static string Letter(Key keycode) =>
        keycode is >= Key.A and <= Key.Z ? ((char)('a' + (keycode - Key.A))).ToString() : string.Empty;

    private static string Sided(string name, KeyLocation location) =>
        name + (location == KeyLocation.Right ? "Right" : "Left");

    private static Dictionary<Key, string> BuildCodes()
    {
        var codes = new Dictionary<Key, string>(Named);
        for (var key = Key.A; key <= Key.Z; key++)
        {
            codes[key] = "Key" + (char)key;
        }

        for (var digit = 0; digit <= 9; digit++)
        {
            codes[Key.Key0 + digit] = "Digit" + digit;
            codes[Key.Kp0 + digit] = "Numpad" + digit;
        }

        for (var function = 0; function < 12; function++)
        {
            codes[Key.F1 + function] = "F" + (function + 1);
        }

        return codes;
    }
}
