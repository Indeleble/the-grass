using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story 048b2 (review of 048b): the text of an armed gesture stays next to the cursor and never covers the
/// announcement of the magnet, wherever the camera leaves it on screen.
/// </summary>
public class CursorTextPlacementTests
{
    private const float GapPx = 20;

    private static readonly ScreenPoint Window = new(1920, 1080);
    private static readonly ScreenPoint Text = new(400, 30);

    private static ScreenPoint PlaceAt(float x, float y, ScreenRect? announcement) =>
        CursorTextPlacement.ClearOfTheMagnet(new ScreenPoint(x, y), Text, Window, GapPx, announcement);

    // The announcement of two lines, its left and bottom edges given from the cursor.
    private static ScreenRect Announcement(float x, float y, float left, float bottom) =>
        new(x + left, y + bottom - 60, x + left + 250, y + bottom);

    private static bool Overlap(ScreenPoint text, ScreenRect other) =>
        text.X < other.Right && text.X + Text.X > other.Left && text.Y < other.Bottom && text.Y + Text.Y > other.Top;

    private static void AssertClearAndWhole(ScreenPoint placed, ScreenRect announcement)
    {
        Assert.False(Overlap(placed, announcement), $"At {placed} over {announcement}.");
        Assert.InRange(placed.X, 0, Window.X - Text.X);
        Assert.InRange(placed.Y, 0, Window.Y - Text.Y);
    }

    [Theory]
    [InlineData(960, 540, 980, 560)]
    [InlineData(0, 1079, 20, 1050)]
    [InlineData(1919, 540, 1520, 560)]
    public void WithNoAnnouncementTheTextGoesNextToTheCursorInsideTheWindow(float x, float y, float atX, float atY)
    {
        Assert.Equal(new ScreenPoint(atX, atY), PlaceAt(x, y, null));
    }

    [Theory]
    [InlineData(960, 540)]
    [InlineData(1919, 1079)]
    public void WithRoomTheTextIsToTheLeftOfTheCursor(float x, float y)
    {
        var announcement = Announcement(x, y, left: 12, bottom: 30);

        var placed = PlaceAt(x, y, announcement);

        Assert.Equal(x - GapPx, placed.X + Text.X);
        AssertClearAndWhole(placed, announcement);
    }

    // Vertical and close, the perspective takes the announcement left of the cursor.
    [Fact]
    public void WithTheAnnouncementShiftedLeftTheTextGoesLeftOfIt()
    {
        var announcement = Announcement(960, 700, left: -71, bottom: 67);

        var placed = PlaceAt(960, 700, announcement);

        Assert.Equal(960 - 71 - GapPx, placed.X + Text.X);
        AssertClearAndWhole(placed, announcement);
    }

    // Left of the centre of the window, where the announcement is shifted and there is little room left of it.
    [Fact]
    public void WithNoRoomLeftOfAShiftedAnnouncementTheTextGoesUnderIt()
    {
        var announcement = Announcement(360, 700, left: -71, bottom: 67);

        var placed = PlaceAt(360, 700, announcement);

        Assert.Equal(announcement.Bottom + GapPx, placed.Y);
        AssertClearAndWhole(placed, announcement);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(200, 540)]
    public void ByTheLeftEdgeTheTextGoesUnderTheAnnouncement(float x, float y)
    {
        var announcement = Announcement(x, y, left: 12, bottom: 100);

        var placed = PlaceAt(x, y, announcement);

        Assert.Equal(announcement.Bottom + GapPx, placed.Y);
        Assert.Equal(x + GapPx, placed.X);
        AssertClearAndWhole(placed, announcement);
    }

    // The icon is centred on the mark, left of where the text starts.
    [Fact]
    public void TheAnnouncementReachesTheLeftEdgeOfItsIcon()
    {
        var text = new ScreenRect(882, 707, 1132, 767);

        var announcement = text.WithIcon(markX: 854, iconSidePx: 46);

        Assert.Equal(text with { Left = 831 }, announcement);
    }

    // Never at the top of the window, where the clock is.
    [Theory]
    [InlineData(0, 1079)]
    [InlineData(200, 1010)]
    public void InTheBottomLeftCornerTheTextGoesOverTheAnnouncement(float x, float y)
    {
        var announcement = Announcement(x, y, left: 12, bottom: 30);

        var placed = PlaceAt(x, y, announcement);

        Assert.Equal(announcement.Top - GapPx, placed.Y + Text.Y);
        Assert.Equal(x + GapPx, placed.X);
        AssertClearAndWhole(placed, announcement);
    }
}
