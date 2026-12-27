using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

// Story herramientas 088d4: the built walls, read from the publication, as runs along the drawn line.
public class BuiltWallsTests
{
    private const int WidthCells = 64;
    private const float Tolerance = 0.002f;

    private readonly BuiltWalls _walls = new(new TerrainHeightLayout(WidthCells, WidthCells, 16, 2f));

    // CA-H088d4-1
    [Fact]
    public void Take_NoWalls_GivesNoRuns()
    {
        _walls.Take([]);

        Assert.Empty(_walls.Runs);
    }

    // CA-H088d4-1
    [Fact]
    public void Take_ASection_RunsOnItsLineAndNotOnTheCentreOfItsCell()
    {
        _walls.Take([Wall(cell: 0, line: Stretch(1_000, 3_000, 3_000, 3_500))]);

        var run = Assert.Single(_walls.Runs);
        Assert.Equal([new WorldPoint(1f, 3f), new WorldPoint(3f, 3.5f)], run.Points);
        Assert.Equal(12.5f, run.CrownM);
    }

    // CA-H088d4-2: the two arms of a corner, of different lines of one order, given out of order.
    [Fact]
    public void Take_PiecesThatShareAnEnd_AreOneRunThatKeepsItsVertices()
    {
        _walls.Take([
            Wall(line: Stretch(4_000, 0, 4_000, 2_000)),
            Wall(line: Stretch(0, 0, 2_000, 0)),
            Wall(line: Stretch(2_000, 0, 4_000, 0)),
        ]);

        var run = Assert.Single(_walls.Runs);
        WorldPoint[] expected = [new(0f, 0f), new(2f, 0f), new(4f, 0f), new(4f, 2f)];
        Assert.Equal(expected, run.Points[0] == expected[0] ? run.Points : [.. run.Points.Reverse()]);
    }

    // CA-H088d4-2: the last end meets the first one.
    [Fact]
    public void Take_AClosedWall_IsOneRunThatEndsWhereItStarts()
    {
        _walls.Take([
            Wall(line: Stretch(0, 0, 2_000, 0)),
            Wall(line: Stretch(2_000, 0, 2_000, 2_000)),
            Wall(line: Stretch(2_000, 2_000, 0, 2_000)),
            Wall(line: Stretch(0, 2_000, 0, 0)),
        ]);

        var run = Assert.Single(_walls.Runs);
        Assert.Equal(5, run.Points.Length);
        Assert.Equal(run.Points[0], run.Points[^1]);
    }

    // CA-H088d4-2: a run is one polyline, so it cannot go on past a fork.
    [Fact]
    public void Take_ThreePiecesThatMeet_AreThreeRuns()
    {
        _walls.Take([
            Wall(line: Stretch(0, 0, 2_000, 0)),
            Wall(line: Stretch(2_000, 0, 4_000, 0)),
            Wall(line: Stretch(2_000, 0, 2_000, 2_000)),
        ]);

        Assert.Equal(3, _walls.Runs.Count);
        Assert.All(_walls.Runs, run => Assert.Equal(2, run.Points.Length));
    }

    // CA-H088d4-2
    [Theory]
    [InlineData(2, 9_000)]
    [InlineData(1, 8_000)]
    public void Take_PiecesOfAnotherOrderOrCrown_AreNotJoined(long order, int crownUnits)
    {
        _walls.Take([
            Wall(line: Stretch(0, 0, 2_000, 0), order: 1, crownUnits: 9_000),
            Wall(line: Stretch(2_000, 0, 4_000, 0), order: order, crownUnits: crownUnits),
        ]);

        Assert.Equal(2, _walls.Runs.Count);
    }

    // CA-H088d4-2: the section that was demolished, or never had one.
    [Fact]
    public void Take_AGap_SplitsTheRun()
    {
        _walls.Take([
            Wall(line: Stretch(0, 0, 2_000, 0)),
            Wall(line: Stretch(2_000, 0, 4_000, 0)),
            Wall(line: Stretch(6_000, 0, 8_000, 0)),
        ]);

        Assert.Equal([3, 2], _walls.Runs.Select(run => run.Points.Length));
    }

    // CA-H088d4-2: the pieces share a line of 10 m at 30 degrees, cut to the millimetre.
    [Fact]
    public void Take_AWallAtThirtyDegrees_DoesNotStep()
    {
        const int Cells = 7;
        Mm2 At(int position) => new(8_660 * position / Cells, 5_000 * position / Cells);

        _walls.Take([.. Enumerable.Range(0, Cells).Select(i => Wall(cell: i, line: new WallStretch(At(i), At(i + 1))))]);

        var run = Assert.Single(_walls.Runs);
        Assert.Equal(Cells + 1, run.Points.Length);
        Assert.All(run.Points, point => Assert.InRange(
            MathF.Abs((point.X * 5f) - (point.Z * 8.66f)) / 10f, 0f, Tolerance));
    }

    // CA-H088d4-3: the cell (3, 1) has its centre at (7, 3).
    [Theory]
    [InlineData(StepDirection.North, 6f, 3f, 8f, 3f)]
    [InlineData(StepDirection.East, 7f, 2f, 7f, 4f)]
    [InlineData(StepDirection.NorthEast, 6f, 2f, 8f, 4f)]
    [InlineData(StepDirection.NorthWest, 6f, 4f, 8f, 2f)]
    public void Take_ASectionWithoutALine_RunsAcrossItsCellPerpendicularToItsFacing(
        StepDirection facing, float fromX, float fromZ, float toX, float toZ)
    {
        _walls.Take([Wall(cell: WidthCells + 3, line: null, facing: facing)]);

        var points = Assert.Single(_walls.Runs).Points.OrderBy(point => point.X).ThenBy(point => point.Z).ToArray();
        Assert.Equal(2, points.Length);
        Assert.Equal(fromX, points[0].X, Tolerance);
        Assert.Equal(fromZ, points[0].Z, Tolerance);
        Assert.Equal(toX, points[1].X, Tolerance);
        Assert.Equal(toZ, points[1].Z, Tolerance);
    }

    // CA-H088d4-4
    [Fact]
    public void Take_TheSameWalls_KeepsTheSameRuns()
    {
        _walls.Take([Wall(line: Stretch(0, 0, 2_000, 0))]);
        var before = _walls.Runs;

        _walls.Take([Wall(line: Stretch(0, 0, 2_000, 0))]);

        Assert.Same(before, _walls.Runs);
    }

    // CA-H088d4-4
    [Fact]
    public void Apply_APublicationWithoutADemolishedSection_NoLongerHasIt()
    {
        var two = HarnessWith(positions: [0, 1]);
        var one = HarnessWith(positions: [0]);

        Apply(two);
        Assert.Equal(3, Assert.Single(_walls.Runs).Points.Length);
        Apply(one);

        Assert.Equal(2, Assert.Single(_walls.Runs).Points.Length);
    }

    // CA-H088d4-4
    [Fact]
    public void Apply_APublicationWithoutEarthworks_KeepsWhatThereWas()
    {
        Apply(HarnessWith(positions: [0]));
        var before = _walls.Runs;
        var registry = new PublisherRegistry();
        registry.Register(new View.FakePublisher(static (in PublishContext _, PublicationWriter _) => { }));
        registry.Publish(View.ViewFakes.ContextOf(1));
        Assert.True(registry.View.TryTakeNext(out var publication));

        _walls.Apply(publication);

        Assert.Same(before, _walls.Runs);
        Assert.Single(before);
    }

    // CA-H088d4-4: nothing is reserved while the walls stay the same, neither with the same published object
    // nor with a new one.
    [Fact]
    public void Apply_UnchangedWalls_KeepsTheSameRunsAndReservesNothing()
    {
        var first = HarnessWith(positions: [0, 1]);
        var second = HarnessWith(positions: [0, 1]);
        Apply(first);
        var before = _walls.Runs;
        second.PublishStep();
        Assert.True(second.View.TryTakeNext(out var publication));
        _walls.Apply(publication);

        var allocated = GC.GetAllocatedBytesForCurrentThread();
        _walls.Apply(publication);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - allocated);
        Assert.Same(before, _walls.Runs);
    }

    private void Apply(TerrainHarness harness)
    {
        harness.PublishStep();
        Assert.True(harness.View.TryTakeNext(out var publication));
        _walls.Apply(publication);
        harness.View.Release(publication);
    }

    // A wall of one order with a finished section in the cells at the given positions of a line of two.
    internal static TerrainHarness HarnessWith(int[] positions)
    {
        var harness = new TerrainHarness();
        ImmutableArray<CellIndex> cells = [new CellIndex(0), new CellIndex(1)];
        var sections = positions.Select(at => new PlannedSection(cells[at], new Elevation(100), new Elevation(900))
        {
            LengthMm = 2_000,
        }).ToImmutableArray();
        var planned = new PlannedWall(StepDirection.North, 0, cells, sections) { Line = Stretch(0, 1_000, 4_000, 1_000) };
        var order = harness.Works.Create(
            sections.Select(section => new SegmentDefinition(
                SegmentTask.Wall, new Duration(1_000), [new TargetCell(section.Cell, section.Crown)])).ToArray(),
            walls: [planned]);
        foreach (var segment in harness.Works.Segments.Of(order).ToArray())
        {
            Assert.True(harness.Works.TryMove(segment, SegmentState.InProgress));
            Assert.True(harness.Works.TryMove(segment, SegmentState.Finished));
        }

        return harness;
    }

    private static WallStretch Stretch(int fromX, int fromZ, int toX, int toZ) =>
        new(new Mm2(fromX, fromZ), new Mm2(toX, toZ));

    private static StandingWall Wall(
        WallStretch? line,
        int cell = 0,
        long order = 1,
        int crownUnits = 125_000,
        StepDirection facing = StepDirection.North) =>
        new(new CellIndex(cell), new Elevation(0), new Elevation(crownUnits), facing)
        {
            Order = new WorkOrderId(order),
            Line = line,
        };
}
