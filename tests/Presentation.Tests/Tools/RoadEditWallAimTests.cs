using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 161: the delete key over any part of a wall seen by a tilted camera.</summary>
public class RoadEditWallAimTests
{
    private static readonly WallId Wall = new(5);

    private readonly RoadEditScene _scene = new() { MetresPerPixel = 0.05 };

    // The camera 30 m up, 30 m south of a wall of 3 m along z = 70 m. The radius of Edit is 0.4 m.
    public RoadEditWallAimTests()
    {
        _scene.Eye = new Vector3(40, 30, 100);
        Build(70_000);
    }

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

    private void Build(int zMm) =>
        _scene.Walls.Take([new StandingWall(new(0), new(0), new(3 * Elevation.UnitsPerMetre), StepDirection.South)
        {
            Wall = Wall,
            Line = new WallStretch(new(30_000, zMm), new(50_000, zMm)),
        }]);
}
