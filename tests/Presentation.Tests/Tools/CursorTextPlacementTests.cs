using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story 048b2 (review of 048b): the text of an armed gesture stays where the announcement of the magnet, which starts
/// right of the cursor and reaches a little below it, never is.
/// </summary>
public class CursorTextPlacementTests
{
    private const float GapPx = 20;

    // The farthest below the cursor the announcement gets at 1080 px: the reach of the magnet and half of two lines.
    private const float AnnouncementBottomPx = 51;

    private static readonly ScreenPoint Window = new(1920, 1080);
    private static readonly ScreenPoint Text = new(400, 30);

    private static ScreenPoint PlaceAt(float x, float y) =>
        CursorTextPlacement.ClearOfTheMagnet(new ScreenPoint(x, y), Text, Window, GapPx);

    [Theory]
    [InlineData(960, 540)]
    [InlineData(1919, 540)]
    [InlineData(1919, 1079)]
    [InlineData(420, 0)]
    public void WithRoomTheTextIsWholeToTheLeftOfTheCursor(float x, float y)
    {
        var placed = PlaceAt(x, y);

        Assert.Equal(x - GapPx, placed.X + Text.X);
        Assert.InRange(placed.Y, 0, Window.Y - Text.Y);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(200, 540)]
    [InlineData(419, 900)]
    public void ByTheLeftEdgeTheTextGoesUnderTheAnnouncement(float x, float y)
    {
        var placed = PlaceAt(x, y);

        Assert.Equal(0, placed.X);
        Assert.True(placed.Y >= y + AnnouncementBottomPx, $"At {placed.Y}, under a cursor at {y}.");
        Assert.True(placed.Y + Text.Y <= Window.Y);
    }

    // No room left of the cursor nor under it, and how high the announcement gets depends on the zoom.
    [Theory]
    [InlineData(0, 1079)]
    [InlineData(200, 1000)]
    public void InTheBottomLeftCornerTheTextGoesToTheTopOfTheWindow(float x, float y)
    {
        Assert.Equal(new ScreenPoint(0, 0), PlaceAt(x, y));
    }
}
