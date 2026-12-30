using System.Linq;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 157-2: the delete key over a built wall.</summary>
public class RoadEditWallInputTests
{
    private static readonly WallId Wall = new(5);

    private readonly RoadEditScene _scene = new();

    // A wall along z = 70 m, between x = 30 m and x = 50 m.
    public RoadEditWallInputTests()
    {
        _scene.Road();
        _scene.Walls.Take([new StandingWall(new(0), new(0), new(10), StepDirection.South)
        {
            Wall = Wall,
            Line = new WallStretch(new(30_000, 70_000), new(50_000, 70_000)),
        }]);
    }

    // The radius is that of Edit: 8 px at 0.5 m each.
    [Theory]
    [InlineData(70)]
    [InlineData(74)]
    public void Delete_OverAWallAndNoRoad_MarksIt(float z)
    {
        Assert.True(_scene.Input.Delete(new ScreenPoint(40, z)));

        Assert.Equal([Wall], _scene.Walls.Marked);
        Assert.Empty(_scene.Edit.Marked);
        Assert.Empty(_scene.Refusals);
        Assert.Empty(_scene.Inbox.Submitted);
    }

    [Fact]
    public void Delete_BeyondTheRadius_SaysNothingThere()
    {
        _scene.Input.Delete(new ScreenPoint(40, 75));

        Assert.Empty(_scene.Walls.Marked);
        Assert.Equal([RoadEditReasons.NothingThere], _scene.Refusals);
    }

    [Fact]
    public void Delete_WithARoadUnderTheCursor_MarksTheRoadAndNotTheWall()
    {
        _scene.Walls.Take([new StandingWall(new(0), new(0), new(10), StepDirection.South)
        {
            Wall = Wall,
            Line = new WallStretch(new(30_000, 51_000), new(50_000, 51_000)),
        }]);

        _scene.Input.Delete(new ScreenPoint(40, 50));

        Assert.Single(_scene.Edit.Marked);
        Assert.Empty(_scene.Walls.Marked);
    }

    [Fact]
    public void Delete_WithARoadSelected_AndTheCursorOnTheWall_MarksTheRoad()
    {
        // A double click: the first selects the road, the second its section.
        _scene.Input.Click(new ScreenPoint(40, 50));
        _scene.Input.Click(new ScreenPoint(40, 50));

        _scene.Input.Delete(new ScreenPoint(40, 70));

        Assert.Single(_scene.Edit.Marked);
        Assert.Empty(_scene.Walls.Marked);
    }

    [Fact]
    public void Delete_WithStrokesPending_MarksNoWall_AndSaysWhy()
    {
        _scene.Plan.PlacePoint(10, 10);
        _scene.Plan.PlacePoint(20, 10);
        _scene.Plan.FinishStroke();

        _scene.Input.Delete(new ScreenPoint(40, 70));

        Assert.Empty(_scene.Walls.Marked);
        Assert.Equal([RoadEditReasons.PendingStrokes], _scene.Refusals);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Delete_WithNoCursorOrNoGround_SaysNothingThere(bool noGround)
    {
        _scene.NoGround = noGround;

        _scene.Input.Delete(noGround ? new ScreenPoint(40, 70) : null);

        Assert.Empty(_scene.Walls.Marked);
        Assert.Equal([RoadEditReasons.NothingThere], _scene.Refusals);
    }

    // The reason next to the cursor goes once a wall is marked.
    [Fact]
    public void AReasonSaid_IsForgottenWhenAWallIsMarked()
    {
        var reason = new RoadEditReason(_scene.Selector, _scene.Plan, _scene.Edit, _scene.Input);
        reason.Say(RoadEditReasons.NothingThere);

        _scene.Walls.Mark(new(40_000, 70_000), 1_000);

        Assert.Null(reason.Frame());
    }

    // Marks are a pending plan for the selector, as those of the roads.
    [Fact]
    public void AWallMarked_IsContentOfTheRoadsTool()
    {
        var slot = new RoadToolSlot(_scene.Plan, _scene.Sight, _scene.Edit, _scene.Walls);
        Assert.False(slot.HasContent);

        _scene.Walls.Mark(new(40_000, 70_000), 1_000);

        Assert.True(slot.HasContent);
    }
}
