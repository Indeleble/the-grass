namespace TheGrass.Content.Locale;

/// <summary>One entry of a PO file: the key is the 'msgid', the text is the 'msgstr' (ADR-0027 D3, D7).</summary>
/// <param name="Key">Dotted key of segments in [a-z0-9_]; never empty.</param>
/// <param name="Text">The translation, or the pattern the translator wrote.</param>
/// <param name="Origin">The layer the file belongs to: the base game or a mod.</param>
/// <param name="File">The file the entry was read from.</param>
/// <param name="Line">The line of the 'msgid'.</param>
public sealed record PoEntry(string Key, string Text, string Origin, string File, int Line);
