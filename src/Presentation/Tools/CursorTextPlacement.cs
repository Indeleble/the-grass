using System;
using TheGrass.Presentation.Input;

namespace TheGrass.Presentation.Tools;

/// <summary>A rectangle of the window, in pixels.</summary>
public readonly record struct ScreenRect(float Left, float Top, float Right, float Bottom)
{
    /// <summary>
    /// The text of an announcement widened to take in its icon (rule 11), a square centred on the mark, left of the
    /// text. Only in width: the icon fits in the height of the text.
    /// </summary>
    public ScreenRect WithIcon(float markX, float iconSidePx) =>
        this with { Left = Math.Min(Left, markX - (iconSidePx / 2)) };
}

/// <summary>
/// Where a text next to the cursor goes so that it never covers the announcement of the magnet, which moves on screen
/// with the camera.
/// </summary>
public static class CursorTextPlacement
{
    /// <summary>
    /// The top left corner of the text. With no announcement, below and right of the cursor. With one, the first place
    /// with room: left of the cursor and of the announcement, under it, or over it.
    /// </summary>
    /// <param name="cursor">The cursor, in pixels of the window.</param>
    /// <param name="text">The width and height of the text.</param>
    /// <param name="window">The width and height of the window.</param>
    /// <param name="gapPx">How far from the cursor and the announcement the text stays.</param>
    /// <param name="announcement">Where the announcement is drawn; null while there is none.</param>
    public static ScreenPoint ClearOfTheMagnet(
        ScreenPoint cursor, ScreenPoint text, ScreenPoint window, float gapPx, ScreenRect? announcement)
    {
        var right = Inside(cursor.X + gapPx, text.X, window.X);
        var level = Inside(cursor.Y + gapPx, text.Y, window.Y);
        if (announcement is not { } taken)
        {
            return new ScreenPoint(right, level);
        }

        var left = Math.Min(cursor.X, taken.Left) - gapPx - text.X;
        if (left >= 0)
        {
            return new ScreenPoint(Inside(left, text.X, window.X), level);
        }

        var under = Math.Max(cursor.Y, taken.Bottom) + gapPx;
        var over = Math.Min(cursor.Y, taken.Top) - gapPx - text.Y;
        return new ScreenPoint(right, Inside(under + text.Y <= window.Y ? under : over, text.Y, window.Y));
    }

    // One coordinate of the text, moved so that the text stays whole inside the window.
    private static float Inside(float start, float size, float window) =>
        Math.Clamp(start, 0, Math.Max(window - size, 0));
}
