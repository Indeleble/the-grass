using System;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

// Story herramientas 088d4b: when the built walls are drawn again, and with which points.
public class BuiltWallSightTests
{
    // Eight chunks a side, of 32 m.
    private const int WidthCells = 128;
    private const int ChunksX = 8;
    private const int CrownUnits = 125_000;

    // What the foot goes into the ground, so that no light shows under the wall.
    private const float SinkM = 0.25f;

    private static readonly LayerId Relief = new(1);

    private readonly TerrainHeightLayout _layout = new(WidthCells, WidthCells, 16, 2f);
    private readonly BuiltWalls _walls;
    private readonly BuiltWallSight _sight;
    private Func<WorldPoint, float> _height = point => point.X * 0.5f;

    public BuiltWallSightTests()
    {
        _walls = new BuiltWalls(_layout);
        _sight = new BuiltWallSight(_walls, _layout, Ground());
    }

    [Fact]
    public void TakeDrawing_NoWalls_GivesNothing() => Assert.Null(_sight.TakeDrawing());

    // CA-H088d4b-1: the profile and the ground of the elevation before it, with the foot under the lowest of the cell
    // centres around each point, on both sides of a line of centres, and a little more.
    [Fact]
    public void TakeDrawing_AWallOnASlope_IsTheProfileOfItsLineWithTheFootSunk()
    {
        _walls.Take([Wall(Stretch(3_000, 3_000, 9_000, 3_000))]);

        var drawing = _sight.TakeDrawing()!.Value;

        var profile = WallProfile.Sample([new Mm2(3_000, 3_000), new Mm2(9_000, 3_000)], CrownUnits, Ground());
        // The centres are at the odd metres: the last one before the point, not the one under it.
        var expected = profile.SelectMany(run => run.Stations).Select(
            s => s with { GroundM = (((2 * MathF.Ceiling((s.Metres.X - 1) / 2)) - 1) * 0.5f) - SinkM });
        Assert.Equal(expected, Assert.Single(drawing).Stations);
        Assert.All(drawing[0].Stations, station => Assert.Equal(12.5f, station.CrownM));
    }

    // CA-H088d4b-1 and 4: the ground is drawn with triangles between cell centres, which can pass under the
    // bilinear height. Three centres of the square are at 0 m and one at 2 m.
    [Fact]
    public void TakeDrawing_AWallAcrossASquareWithOneHighCentre_HasItsFootUnderTheThreeLowOnes()
    {
        static float Rise(float metres) => Math.Clamp((metres - 71f) / 2f, 0f, 1f);
        _height = point => 2f * Rise(point.X) * Rise(point.Z);
        _walls.Take([Wall(Stretch(71_400, 71_400, 72_800, 72_600))]);

        var drawing = _sight.TakeDrawing()!.Value;

        Assert.All(Assert.Single(drawing).Stations, station => Assert.True(station.GroundM <= 0f, $"{station}"));
    }

    // CA-H088d4b-3
    [Fact]
    public void TakeDrawing_TheSameWallsAndGround_GivesNothingAgain()
    {
        _walls.Take([Wall(Stretch(1_000, 3_000, 9_000, 3_000))]);
        _sight.TakeDrawing();

        _walls.Take([Wall(Stretch(1_000, 3_000, 9_000, 3_000))]);

        Assert.Null(_sight.TakeDrawing());
    }

    // CA-H088d4b-2
    [Fact]
    public void TakeDrawing_AfterTheWallsAreDemolished_GivesAnEmptyDrawingOnce()
    {
        _walls.Take([Wall(Stretch(1_000, 3_000, 9_000, 3_000))]);
        _sight.TakeDrawing();

        _walls.Take([]);

        Assert.Empty(_sight.TakeDrawing()!.Value);
        Assert.Null(_sight.TakeDrawing());
    }

    // CA-H088d4b-3: the wall is in the chunk (2, 2), from 64 m to 96 m.
    [Theory]
    [InlineData(2, 2)]
    [InlineData(1, 1)]
    [InlineData(3, 2)]
    [InlineData(2, 3)]
    public void OnChunkApplied_ReliefUnderOrBesideAWall_DrawsItAgain(int column, int row)
    {
        DrawTheWallOfTheMiddle();

        _sight.OnChunkApplied(Relief, (row * ChunksX) + column);

        Assert.NotNull(_sight.TakeDrawing());
    }

    // CA-H088d4b-3
    [Theory]
    [InlineData(1, 4, 2)]
    [InlineData(1, 2, 0)]
    [InlineData(2, 2, 2)]
    [InlineData(8, 2, 2)]
    public void OnChunkApplied_ReliefFarAwayOrAnotherLayer_GivesNothing(int layer, int column, int row)
    {
        DrawTheWallOfTheMiddle();

        _sight.OnChunkApplied(new LayerId((ushort)layer), (row * ChunksX) + column);

        Assert.Null(_sight.TakeDrawing());
    }

    // CA-H088d4b-3: at most once a frame, whatever came in.
    [Fact]
    public void OnChunkApplied_SeveralChunksInOneFrame_DrawsOnce()
    {
        DrawTheWallOfTheMiddle();

        _sight.OnChunkApplied(Relief, (2 * ChunksX) + 2);
        _sight.OnChunkApplied(Relief, (2 * ChunksX) + 3);

        Assert.NotNull(_sight.TakeDrawing());
        Assert.Null(_sight.TakeDrawing());
    }

    // CA-H088d4b-3: a wall on the edge of the map has no chunk beyond it.
    [Fact]
    public void OnChunkApplied_AWallAtTheEdge_DoesNotWatchTheOtherSideOfTheMap()
    {
        _walls.Take([Wall(Stretch(1_000, 70_000, 3_000, 70_000))]);
        _sight.TakeDrawing();

        _sight.OnChunkApplied(Relief, (1 * ChunksX) + (ChunksX - 1));

        Assert.Null(_sight.TakeDrawing());
    }

    // CA-H088d4b-3: the chunks watched are those of the walls of now.
    [Fact]
    public void OnChunkApplied_AfterTheWallsMoved_WatchesTheNewPlaceOnly()
    {
        DrawTheWallOfTheMiddle();
        _walls.Take([Wall(Stretch(200_000, 200_000, 202_000, 200_000))]);
        _sight.TakeDrawing();

        _sight.OnChunkApplied(Relief, (2 * ChunksX) + 2);
        Assert.Null(_sight.TakeDrawing());
        _sight.OnChunkApplied(Relief, (6 * ChunksX) + 6);

        Assert.NotNull(_sight.TakeDrawing());
    }

    // CA-H088d4b-4: digging beside it takes the foot down with the ground.
    [Fact]
    public void TakeDrawing_AfterTheGroundIsDug_TheFootFollowsIt()
    {
        DrawTheWallOfTheMiddle();
        _height = _ => 1f;

        _sight.OnChunkApplied(Relief, (2 * ChunksX) + 2);
        var drawing = _sight.TakeDrawing()!.Value;

        Assert.All(Assert.Single(drawing).Stations, station => Assert.Equal(1f - SinkM, station.GroundM));
    }

    private void DrawTheWallOfTheMiddle()
    {
        _height = _ => 2f;
        _walls.Take([Wall(Stretch(70_000, 70_000, 72_000, 70_000))]);
        Assert.NotNull(_sight.TakeDrawing());
    }

    private WallGround Ground() => new(point => _height(point), point => _height(point));

    private static WallStretch Stretch(int fromX, int fromZ, int toX, int toZ) =>
        new(new Mm2(fromX, fromZ), new Mm2(toX, toZ));

    private static StandingWall Wall(WallStretch line) =>
        new(new CellIndex(0), new Elevation(0), new Elevation(CrownUnits), StepDirection.North) { Line = line };
}
