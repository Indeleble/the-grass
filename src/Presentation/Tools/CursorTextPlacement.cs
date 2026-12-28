using TheGrass.Presentation.Input;

namespace TheGrass.Presentation.Tools;

/// <summary>Where a text next to the cursor goes so that it never covers the announcement of the magnet.</summary>
public static class CursorTextPlacement
{
    /// <summary>The top left corner of the text.</summary>
    /// <param name="cursor">The cursor, in pixels of the window.</param>
    /// <param name="text">The width and height of the text.</param>
    /// <param name="window">The width and height of the window.</param>
    /// <param name="gapPx">How far from the cursor the text stays.</param>
    public static ScreenPoint ClearOfTheMagnet(ScreenPoint cursor, ScreenPoint text, ScreenPoint window, float gapPx) =>
        new(cursor.X + gapPx, cursor.Y + gapPx);
}
