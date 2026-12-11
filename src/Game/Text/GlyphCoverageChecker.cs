using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>A character of a text that the typeface of the game cannot draw.</summary>
public sealed record MissingGlyph(int CodePoint, TextEntry Entry)
{
    public string Describe(string language) => throw new NotImplementedException();
}

/// <summary>Which characters of the texts have no glyph (idioma-y-textos, rule 13). No engine types: tests compile it.</summary>
public static class GlyphCoverageChecker
{
    public static IReadOnlyList<MissingGlyph> Missing(IEnumerable<TextEntry> entries, Func<int, bool> hasGlyph) =>
        throw new NotImplementedException();
}
