namespace TheGrass.Presentation.Text;

/// <summary>
/// The key of a text: ASCII segments (lowercase letters, digits, '_') separated by dots (ADR-0027 D2).
/// <c>default</c> is the empty key; asking for it never throws.
/// </summary>
public readonly record struct TextKey(string Value);
