using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>A character of a text that the typeface of the game cannot draw.</summary>
public sealed record MissingGlyph(int CodePoint, TextEntry Entry)
{
    public string Describe(string language) => string.Create(
        CultureInfo.InvariantCulture,
        $"U+{CodePoint:X4} '{char.ConvertFromUtf32(CodePoint)}' in entry '{Entry.Key}' ({language})");
}

/// <summary>Which characters of the texts have no glyph (idioma-y-textos, rule 13). No engine types: tests compile it.</summary>
public static class GlyphCoverageChecker
{
    // Universal constants of Unicode.
    private const int Space = 0x20;
    private const int NoBreakSpace = 0xA0;

    /// <returns>Each character without glyph once per entry, in the order of the entries and of their text.</returns>
    public static IReadOnlyList<MissingGlyph> Missing(IEnumerable<TextEntry> entries, Func<int, bool> hasGlyph)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(hasGlyph);

        return
        [
            .. entries.SelectMany(entry => entry.Text.EnumerateRunes()
                .Where(rune => !Rune.IsControl(rune) && !IsDrawn(rune.Value, hasGlyph))
                .Distinct()
                .Select(rune => new MissingGlyph(rune.Value, entry))),
        ];
    }

    // A no-break space without its own glyph is drawn as a space.
    private static bool IsDrawn(int codePoint, Func<int, bool> hasGlyph) =>
        hasGlyph(codePoint) || (codePoint == NoBreakSpace && hasGlyph(Space));
}
