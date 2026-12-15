using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using static TheGrass.Content.NeedsJson;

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

    private const string Letters = "letters_by_physical_key";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    private static KeyboardLayoutData Typed(SourceEntry entry, ICollection<ContentError> errors) =>
        new(
            TextOf(entry.Value, "id"),
            entry.Value[Letters]!.AsObject().ToDictionary(
                pair => pair.Key, pair => pair.Value!.GetValue<string>(), System.StringComparer.Ordinal));
}
