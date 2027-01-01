using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.Tools.RoadEditControllerTests;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 157-4: what is drawn of the built walls tells the marked ones from the others.</summary>
public class BuiltWallMarkTests
{
    private static readonly WallId South = new(3);
    private static readonly WallId North = new(7);

    private readonly BuiltWalls _walls = new(new TerrainHeightLayout(128, 128, 16, 2f));
    private readonly WallDemolitionController _demolition = new(new FakeInbox(), new GridShape(128, 128, 16));
    private readonly BuiltWallSight _sight;

    public BuiltWallMarkTests()
    {
        _sight = new BuiltWallSight(_walls, new TerrainHeightLayout(128, 128, 16, 2f), new WallGround(_ => 0, _ => 0))
        {
            Demolition = _demolition,
        };

        // Two walls of one order with one crown: they would be drawn alike.
        ImmutableArray<StandingWall> standing = [Built(South, 10_000), Built(North, 30_000)];
        _walls.Take(standing);
        _demolition.Take(standing);
    }

    [Fact]
    public void TheMarkedWall_IsToldFromTheOthers()
    {
        _sight.TakeDrawing();

        _demolition.Mark(new(12_000, 10_000), 1_000);
        var drawing = _sight.TakeDrawing()!.Value;

        Assert.Equal([10f], drawing.Where(wall => wall.IsMarked).Select(wall => wall.Stations[0].Metres.Y));
        Assert.Equal([30f], drawing.Where(wall => !wall.IsMarked).Select(wall => wall.Stations[0].Metres.Y));
        Assert.Null(_sight.TakeDrawing());
    }

    [Fact]
    public void WithTheMarkTakenAway_TheWallIsAsTheOthersAgain()
    {
        _demolition.Mark(new(12_000, 10_000), 1_000);
        _sight.TakeDrawing();

        _demolition.Discard();
        var drawing = _sight.TakeDrawing()!.Value;

        Assert.Equal(2, drawing.Length);
        Assert.DoesNotContain(drawing, wall => wall.IsMarked);
    }

    // The same marks, or none, give the same runs: nothing is drawn again.
    [Fact]
    public void TheSameMarks_DrawNothingAgain()
    {
        _walls.Mark([South]);
        var runs = _walls.Runs;

        _walls.Mark([South]);

        Assert.Same(runs, _walls.Runs);
    }

    // Walls that join are one line while they look alike, and two once one of them is marked.
    [Fact]
    public void AMarkedWallThatJoinsAnother_IsItsOwnRun()
    {
        _walls.Take([Built(South, 10_000), Built(North, 10_000, 14_000)]);
        Assert.Single(_walls.Runs);

        _walls.Mark([North]);

        Assert.Equal([false, true], _walls.Runs.Select(run => run.IsMarked).Order());
    }

    private static StandingWall Built(WallId wall, int zMm, int fromXMm = 10_000) =>
        new(new CellIndex(zMm + fromXMm), new(0), new(125_000), StepDirection.South)
        {
            Wall = wall,
            Line = new WallStretch(new(fromXMm, zMm), new(fromXMm + 4_000, zMm)),
        };
}
