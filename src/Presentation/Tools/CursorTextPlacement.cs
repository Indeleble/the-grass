using System;
using TheGrass.Presentation.Input;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Where a text next to the cursor goes so that it never covers the announcement of the magnet, which starts right of
/// the cursor, ends a little below it and rises the higher the closer the camera is.
/// </summary>
public readonly record struct ScreenRect(float Left, float Top, float Right, float Bottom);

public static class CursorTextPlacement
{
    // Technical value of the layout, not of the design: how far below the cursor the announcement can end, as a part of
    // the height of the window, with which its texts grow. It covers the reach of the magnet and half of two lines.
    private const float AnnouncementDepthRatio = 0.06f;

    /// <summary>
    /// The top left corner of the text: left of the cursor; by the left edge, under the announcement; in the bottom left
    /// corner, where neither fits, at the top of the window.
    /// </summary>
    /// <param name="cursor">The cursor, in pixels of the window.</param>
    /// <param name="text">The width and height of the text.</param>
    /// <param name="window">The width and height of the window.</param>
    /// <param name="gapPx">How far from the cursor the text stays.</param>
    public static ScreenPoint ClearOfTheMagnet(
        ScreenPoint cursor, ScreenPoint text, ScreenPoint window, float gapPx, ScreenRect? announcement)
    {
        _ = announcement;
        var left = cursor.X - gapPx - text.X;
        if (left >= 0)
        {
            return new ScreenPoint(left, Math.Clamp(cursor.Y + gapPx, 0, Math.Max(window.Y - text.Y, 0)));
        }

        var under = cursor.Y + (window.Y * AnnouncementDepthRatio);
        return new ScreenPoint(0, under + text.Y <= window.Y ? under : 0);
    }
}
