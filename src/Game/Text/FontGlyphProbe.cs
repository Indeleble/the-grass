using Godot;

namespace TheGrass.Game.Text;

/// <summary>
/// The typeface of the game: the one of the project theme or, while there is none, the one built into the engine.
/// Neither is a typeface of the operating system.
/// </summary>
public static class FontGlyphProbe
{
    public static Font Typeface => ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;

    public static bool HasGlyph(int codePoint) => Typeface.HasChar(codePoint);

    /// <summary>Stops the engine from borrowing characters from the fonts of the operating system.</summary>
    public static void PinTypeface()
    {
        if (Typeface is FontFile file)
        {
            file.AllowSystemFallback = false;
        }
    }
}
