using System;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 161: the delete key over any part of a wall seen by a tilted camera.</summary>
public class RoadEditWallAimTests
{
    private static readonly WallId Wall = new(5);

    private RoadEditScene _scene = null!;

    // The camera 30 m up, 30 m south of a wall of 3 m along z = 70 m. The radius of Edit is 0.4 m.
    public RoadEditWallAimTests() => Look(new RoadEditScene());

    // The ground behind the face, at z = 68.42 m and 66.8 m: seen through the middle and near the crown of the wall.
    [Theory]
    [InlineData(68.42f)]
    [InlineData(66.8f)]
    public void Delete_OnTheFaceOfAWall_MarksIt(float groundZ)
    {
        _scene.Input.Delete(new ScreenPoint(40, groundZ));

        Assert.Equal([Wall], _scene.Walls.Marked);
        Assert.Empty(_scene.Refusals);
    }

    // Over the crown, beside its end, and on the ground in front of it.
    [Theory]
    [InlineData(40, 66.4f)]
    [InlineData(60, 68.42f)]
    [InlineData(40, 72)]
    public void Delete_BesideTheFaceOfAWall_MarksNothing(float x, float groundZ)
    {
        _scene.Input.Delete(new ScreenPoint(x, groundZ));

        Assert.Empty(_scene.Walls.Marked);
        Assert.Equal([RoadEditReasons.NothingThere], _scene.Refusals);
    }

    // With the sky behind the wall the cursor is over no ground.
    [Fact]
    public void Delete_OnTheFaceOfAWallWithNoGroundBehind_MarksIt()
    {
        _scene.NoGround = true;

        _scene.Input.Delete(new ScreenPoint(40, 68.42f));

        Assert.Equal([Wall], _scene.Walls.Marked);
    }

    [Fact]
    public void Delete_OnAWallThatHidesARoad_MarksTheWall()
    {
        _scene.Road();
        Build(51_000);

        _scene.Input.Delete(new ScreenPoint(40, 50));

        Assert.Equal([Wall], _scene.Walls.Marked);
        Assert.Empty(_scene.Edit.Marked);
    }

    // The order waits, as with the game paused.
    [Fact]
    public void Delete_OnAWallAlreadyInTheQueue_SaysItIsQueued()
    {
        _scene.Input.Delete(new ScreenPoint(40, 70));
        _scene.Walls.Confirm();

        _scene.Input.Delete(new ScreenPoint(40, 68.42f));

        Assert.Empty(_scene.Walls.Marked);
        Assert.Equal([RoadEditReasons.WallQueued], _scene.Refusals);
    }

    // With a wall in front no road is highlighted, whatever is selected.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Hover_OnAWallThatHidesARoad_HighlightsNoRoad(bool isRoadSelected)
    {
        var road = _scene.Road();
        Build(51_000);
        _scene.Sight.Select(isRoadSelected ? RoadEditNetwork.SectionOf(road) : default);

        _scene.Input.Hover(new ScreenPoint(40, 50));

        Assert.Equal(default, _scene.Sight.Highlighted);
    }

    // A deck along x = 40 m, over the wall: the ray to z = 68.42 m is 1.5 m high at the wall, and meets a deck as high
    // as 3.5 m before it. The heights are those of its ends, at z = 60 m and z = 80 m.
    [Theory]
    [InlineData(35_000, 35_000)]
    [InlineData(0, 50_000)]
    [InlineData(50_000, 0)]
    public void Delete_OnADeckOverAWall_MarksTheFootbridgeHighlighted(int northTenthMm, int southTenthMm)
    {
        var deck = Deck(40, northTenthMm, southTenthMm);

        _scene.Input.Hover(new ScreenPoint(40, 68.42f));
        var highlighted = _scene.Sight.Highlighted;
        _scene.Input.Delete(new ScreenPoint(40, 68.42f));

        Assert.Equal(RoadEditNetwork.SectionOf(deck), highlighted);
        Assert.Equal(RoadEditNetwork.Ids(deck), _scene.Edit.Marked);
        Assert.Empty(_scene.Walls.Marked);
    }

    // Seen along the wall: the ray meets the deck along x = 40 m right over the wall, and the ground beyond it is at the
    // foot of the wall and out of the deck.
    [Fact]
    public void OnADeckOverAWallSeenAlongIt_TheFootbridgeIsWhatCounts()
    {
        _scene.Eye = new Vector3(65, 30, 70.1f);

        AssertTheDeckCounts(Deck(40, 35_000, 35_000), new ScreenPoint(36.7f, 70));
    }

    // A deck beside the wall, along z = 73 m: the ground beyond it is at the foot of the wall, on either side.
    [Theory]
    [InlineData(69.7f, 0.05)]
    [InlineData(70.2f, 0.05)]
    [InlineData(68.42f, 0.25)]
    public void OnADeckBesideAWall_TheFootbridgeIsWhatCounts(float groundZ, double metresPerPixel)
    {
        _scene.MetresPerPixel = metresPerPixel;

        AssertTheDeckCounts(DeckAlongTheWall(), new ScreenPoint(40, groundZ));
    }

    [Fact]
    public void OnADeckAgainstTheSky_TheFootbridgeIsWhatCounts()
    {
        _scene.NoGround = true;

        AssertTheDeckCounts(DeckAlongTheWall(), new ScreenPoint(40, 70));
    }

    // The rise is nearer than the deck, which is not seen.
    [Fact]
    public void Delete_OnADeckBehindGrazedGround_MarksNothing()
    {
        DeckAlongTheWall();
        _scene.Grazed = new Vector3(40, 10, 80);

        _scene.Input.Delete(new ScreenPoint(40, 70));

        Assert.Empty(_scene.Edit.Marked);
        Assert.Empty(_scene.Walls.Marked);
    }

    // Below the ray at the wall, level or as a ramp, and beside it: the deck is 2 m wide.
    [Theory]
    [InlineData(40, 10_000, 10_000)]
    [InlineData(40, 0, 20_000)]
    [InlineData(42, 35_000, 35_000)]
    public void Delete_OnAWallThatADeckDoesNotHide_MarksTheWall(int xM, int northTenthMm, int southTenthMm)
    {
        Deck(xM, northTenthMm, southTenthMm);

        _scene.Input.Hover(new ScreenPoint(40, 68.42f));
        var highlighted = _scene.Sight.Highlighted;
        _scene.Input.Delete(new ScreenPoint(40, 68.42f));

        Assert.Equal(default, highlighted);
        Assert.Equal([Wall], _scene.Walls.Marked);
        Assert.Empty(_scene.Edit.Marked);
    }

    // A rise in front of the wall, seen so flat that it is no point to click on.
    [Fact]
    public void Delete_OnAWallBehindGrazedGround_MarksNothing()
    {
        _scene.Grazed = new Vector3(40, 10, 80);

        _scene.Input.Delete(new ScreenPoint(40, 68.42f));

        Assert.Empty(_scene.Walls.Marked);
        Assert.Equal([RoadEditReasons.NothingThere], _scene.Refusals);
    }

    // The face is 41.4 m from the camera.
    [Theory]
    [InlineData(41, false)]
    [InlineData(42, true)]
    public void Delete_OnAWallAgainstTheSky_ReachesAsFarAsTheCameraSees(double reachM, bool marks)
    {
        Look(new RoadEditScene(reachM) { NoGround = true });

        _scene.Input.Delete(new ScreenPoint(40, 68.42f));

        Assert.Equal(marks, _scene.Walls.Marked.Count == 1);
    }

    [Fact]
    public void Queued_IsSaidAlongTheWall_AndEndsOffIt()
    {
        var reason = SayQueued();

        Assert.Equal(RoadEditReasons.WallQueued, FrameAt(reason, 45, 68.42f));
        Assert.Null(FrameAt(reason, 10, 10));
    }

    [Fact]
    public void Queued_EndsWhenTheWallFalls_WithTheCursorStill()
    {
        var reason = SayQueued();
        Assert.Equal(RoadEditReasons.WallQueued, FrameAt(reason, 40, 68.42f));

        _scene.Walls.Take([]);

        Assert.Null(FrameAt(reason, 40, 68.42f));
    }

    // Hover runs every frame: with the cursor still, looking for decks must not make garbage for each footbridge.
    [Fact]
    public void Hover_WithTheCursorStill_AllocatesNothingMoreForEachFootbridge()
    {
        Deck(10, 35_000, 35_000);
        var withOne = BytesOfHoveringStill();
        for (var x = 11; x < 30; x++)
        {
            Deck(x, 35_000, 35_000);
        }

        Assert.Equal(withOne, BytesOfHoveringStill());
    }

    private long BytesOfHoveringStill()
    {
        var cursor = new ScreenPoint(40, 68.42f);
        _scene.Input.Hover(cursor);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            _scene.Input.Hover(cursor);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private RoadEditReason SayQueued()
    {
        var reason = new RoadEditReason(_scene.Selector, _scene.Plan, _scene.Edit, _scene.Input);
        _scene.Input.Refused += reason.Say;
        _scene.Input.Delete(new ScreenPoint(40, 68.42f));
        _scene.Walls.Confirm();
        _scene.Input.Delete(new ScreenPoint(40, 68.42f));
        return reason;
    }

    private string? FrameAt(RoadEditReason reason, float x, float z)
    {
        _scene.Input.Hover(new ScreenPoint(x, z));
        return reason.Frame();
    }

    // It is highlighted, marked by the key and selected by the click.
    private void AssertTheDeckCounts(RoadSectionId deck, ScreenPoint cursor)
    {
        _scene.Input.Hover(cursor);
        var highlighted = _scene.Sight.Highlighted;
        _scene.Input.Delete(cursor);
        _scene.Input.Click(cursor);

        Assert.Equal(RoadEditNetwork.SectionOf(deck), highlighted);
        Assert.Empty(_scene.Walls.Marked);
        Assert.Equal(RoadEditNetwork.Ids(deck), _scene.Edit.Marked);
        Assert.Equal(RoadEditNetwork.SectionOf(deck), _scene.Sight.Selected);
    }

    private RoadSectionId DeckAlongTheWall()
    {
        var deck = _scene.World.Built(
            _scene.World.Node(30, 73, 35_000), _scene.World.Node(50, 73, 35_000), RoadEditNetwork.Footbridge);
        _scene.Publish();
        return deck;
    }

    private RoadSectionId Deck(int xM, int northTenthMm, int southTenthMm)
    {
        var deck = _scene.World.Built(
            _scene.World.Node(xM, 60, northTenthMm), _scene.World.Node(xM, 80, southTenthMm), RoadEditNetwork.Footbridge);
        _scene.Publish();
        return deck;
    }

    private void Look(RoadEditScene scene)
    {
        _scene = scene;
        _scene.MetresPerPixel = 0.05;
        _scene.Eye = new Vector3(40, 30, 100);
        Build(70_000);
    }

    private void Build(int zMm) =>
        _scene.Walls.Take([new StandingWall(new(0), new(0), new(3 * Elevation.UnitsPerMetre), StepDirection.South)
        {
            Wall = Wall,
            Line = new WallStretch(new(30_000, zMm), new(50_000, zMm)),
        }]);
}
