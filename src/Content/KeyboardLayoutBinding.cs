using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>A keyboard layout as the data says it: the letter that each physical key writes.</summary>
public sealed record KeyboardLayoutData(string Id, IReadOnlyDictionary<string, string> LettersByPhysicalKey);

/// <summary>How the keyboard layouts are loaded from data/.</summary>
public static class KeyboardLayoutBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "keyboard_layouts";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/controls/keyboard_layouts.jsonc";

    public static TableBinding Table => throw new NotImplementedException();
}
