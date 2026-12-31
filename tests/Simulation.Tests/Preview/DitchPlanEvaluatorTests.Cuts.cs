using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 041, findings of its review: no stretch of a cut trace is lost or enters the
/// hole, whatever its angle, and a bed that was filled back is land.</summary>
public sealed partial class DitchPlanEvaluatorTests
{
    // The shares of a face are at least half a centimetre; what the cuts may add or take to the length of a sliver.
    private const int MinFaceMm = 5;
    private const int SliverToleranceMm = 40;

    // Finding 1: arcs whose chords cross the shore some millimetres away from their circle.
    [Theory]
    [InlineData(30_000, 8_000, 41_000, 50_000, -9_413, false, 13, 2, 2)]
    [InlineData(21_000, 36_000, 50_000, 47_000, -104, true, 18, 1, 1)]
    public void Evaluate_AnArcAcrossAShore_LosesNoStretch(
        int fromX, int fromZ, int toX, int toZ, int sagitta, bool isRow, int first, int width, int ditches)
    {
        bool IsHole(GridCell cell) => (isRow ? cell.Z : cell.X) is var at && at >= first && at < first + width;
        var stroke = new Stroke([new(new(fromX, fromZ)), new(new(toX, toZ))], [new Primitive(sagitta)]);

        var plan = AssertParted(IsHole, stroke);

        Assert.Equal(ditches, plan.Traces.Length);
    }

    // Finding 2, case A: through a corner of the grid at the shore.
    [Fact]
    public void Evaluate_ALineThroughACornerOfTheShore_CanBeBuilt()
    {
        var plan = AssertParted(cell => cell.X == 25, Line(new(52_000, 13_000), new(30_000, 46_000)));

        Assert.Equal(2, plan.Traces.Length);
    }

    // Finding 2, case B, and finding 3: every river in diagonal, of any width, under the two lines of the review.
    [Theory]
    [InlineData(10_000, 22_000, 34_000, 28_000)]
    [InlineData(32_000, 40_000, 52_000, 50_000)]
    public void Evaluate_ALineAcrossADiagonalRiver_NeverEntersItAndCanBeBuilt(int fromX, int fromZ, int toX, int toZ)
    {
        for (var first = -Side; first < 2 * Side; first++)
        {
            for (var width = 1; width <= 5; width++)
            {
                var (from, to) = (first, first + width);
                AssertParted(
                    cell => cell.X + cell.Z >= from && cell.X + cell.Z < to,
                    Line(new(fromX, fromZ), new(toX, toZ)));
                AssertParted(
                    cell => cell.X - cell.Z >= from && cell.X - cell.Z < to,
                    Line(new(fromX, fromZ), new(toX, toZ)));
            }
        }
    }

    [Theory]
    [InlineData(StrokeKind.LineInMetres)]
    [InlineData(StrokeKind.Line)]
    [InlineData(StrokeKind.Arc)]
    [InlineData(StrokeKind.ArcInMetres)]
    [InlineData(StrokeKind.Several)]
    public void Evaluate_AnyTraceAcrossAnyRiver_IsPartedAndCanBeBuilt(StrokeKind kind)
    {
        const int Seed = 41;
        var strokes = int.TryParse(Environment.GetEnvironmentVariable("DITCH_SWEEP"), out var asked) ? asked : 1_500;
        var random = new Random(Seed + (int)kind);
        var failures = new List<string>();
        for (var i = 0; i < strokes; i++)
        {
            var (first, width, way) = (random.Next(-Side, 2 * Side), random.Next(1, 6), random.Next(4));
            first = way < 2 ? random.Next(Side) : first;
            var stroke = RandomStroke(random, kind);
            try
            {
                AssertParted(cell => AcrossRiver(cell, way) is var at && at >= first && at < first + width, stroke);
            }
            catch (Exception fault)
            {
                failures.Add($"river {way}:{first}+{width}, {Told(stroke)}: {fault.Message}");
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count} of {strokes}: {string.Join('\n', failures.Take(5))}");
    }

    // Finding 1: an intake chosen for a ditch is never that of another one.
    [Fact]
    public void Evaluate_TheFirstStretchCannotBeBuilt_TheIntakeDoesNotPassToTheNext()
    {
        var world = WithHoles(4);
        world.RaiseWall(Cell(2, 5));
        var pinned = Trace(Straight()) with { Pins = [new PinnedBed(0, new Elevation(Ground - 2_000))] };

        var plan = world.EvaluatePlan(pinned);

        Assert.Equal([PlanPartClass.NotBuildable, PlanPartClass.Buildable], plan.Traces.Select(trace => trace.Class));
        Assert.Empty(plan.Traces[1].Order!.Value.Pins);
        Assert.Null(plan.Command);
    }

    // Finding 4: along a bed that was filled back, with no land in the trace to tell it by. The one row of the trace,
    // and the middle one of three.
    [Theory]
    [InlineData(5, 5)]
    [InlineData(4, 6)]
    public void Evaluate_AlongABedFilledBack_IsBuiltWhole(int firstRow, int lastRow)
    {
        var world = AlongABed(firstRow, lastRow);
        world.Fill(HoleDepth, [.. world.Water]);

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        Assert.Equal(FacesOf(Straight()), preview.Order!.Value.Faces);
        Assert.Equal((false, false), MouthsOf(preview));
        Assert.True(world.Send(preview.Order.Value).Applied);
    }

    [Fact]
    public void Evaluate_AlongATrenchFilledBack_IsBuiltWhole()
    {
        var world = AlongABed(5, 5);
        CellIndex[] cells = [.. world.Water];
        world.Water.Clear();
        ExcavationShape shape = new(
            [new(1_000, 11_000), new(63_000, 11_000)], 2_000, new Elevation(Ground - HoleDepth));
        world.Excavations.Add(new(1, [shape], [.. cells]));
        Assert.Empty(world.Evaluate(Trace(Straight())));

        world.Fill(HoleDepth, cells);
        world.Excavations.Add(new(2, [], []) { Filled = [.. cells] });

        Assert.Equal(FacesOf(Straight()), Assert.Single(world.Evaluate(Trace(Straight()))).Order!.Value.Faces);
    }

    // What is lower than the land is still a hole, and the bank of a bed nobody has filled tells nothing.
    [Fact]
    public void Evaluate_AlongABedFilledHalfway_IsDiscarded()
    {
        var world = AlongABed(5, 5);
        world.Fill(HoleDepth / 2, [.. world.Water]);

        Assert.Empty(world.Evaluate(Trace(Straight())));
    }

    // A causeway across the bed: the trace runs along the bed and only the filled cells are land.
    [Fact]
    public void Evaluate_AcrossACausewayInTheBed_IsADitchFromWaterToWater()
    {
        var world = AlongABed(4, 6);
        world.Fill(HoleDepth, Cell(3, 4), Cell(4, 4), Cell(3, 5), Cell(4, 5), Cell(3, 6), Cell(4, 6));

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        Assert.Equal((true, true), MouthsOf(preview));
        Assert.Equal(FacesOf(Straight()).Skip(2).Take(3), preview.Order!.Value.Faces);
        Assert.True(world.Send(preview.Order.Value).Applied);
    }

    // Filled up to the edge of what was captured: the search for land does not leave the capture.
    [Fact]
    public void Evaluate_ABedFilledBeyondTheCapture_DoesNotReadOutsideIt()
    {
        var world = AlongABed(0, ChunkSide - 1);
        world.Fill(HoleDepth, [.. world.Water]);

        Assert.Empty(world.EvaluateIn([new TerrainChunk(0)], Trace(Straight())).Traces);
    }

    /// <summary>What the sweep draws.</summary>
    public enum StrokeKind
    {
        LineInMetres,
        Line,
        Arc,
        ArcInMetres,
        Several,
    }

    // A bed along the whole map, a metre under the land.
    private static World AlongABed(int firstRow, int lastRow)
    {
        bool IsBed(CellIndex cell) => cell.Value / Side >= firstRow && cell.Value / Side <= lastRow;
        var world = new World(height: cell => IsBed(cell) ? Ground - HoleDepth : Ground);
        world.Water.UnionWith(Enumerable.Range(0, Shape.CellCount).Select(cell => new CellIndex(cell)).Where(IsBed));

        return world;
    }

    private static int AcrossRiver(GridCell cell, int way) => way switch
    {
        0 => cell.X,
        1 => cell.Z,
        2 => cell.X + cell.Z,
        _ => cell.X - cell.Z,
    };

    // Southwards, as one that turns back has faces too long. Within the map and no arc tighter than the radius, so that the trace is cut as drawn.
    private static Stroke RandomStroke(Random random, StrokeKind kind)
    {
        var step = kind is StrokeKind.LineInMetres or StrokeKind.ArcInMetres ? 1_000 : 1;
        Mm2 Point() => new(
            random.Next(20_000 / step, 44_000 / step) * step, random.Next(4_000 / step, 60_000 / step) * step);
        while (true)
        {
            var points = Enumerable.Range(0, kind == StrokeKind.Several ? random.Next(3, 5) : 2)
                .Select(_ => Point()).OrderBy(point => point.Z).Select(point => new StrokePoint(point)).ToArray();
            var primitives = points.Skip(1).Select((to, i) =>
            {
                var chord = (int)Distance(
                    to.Position.X - points[i].Position.X, to.Position.Z - points[i].Position.Z);
                var isArc = kind is StrokeKind.Arc or StrokeKind.ArcInMetres
                    || (kind == StrokeKind.Several && random.Next(2) == 0);

                return new Primitive(isArc ? random.Next(-chord / 3, (chord / 3) + 1) : 0);
            }).ToArray();
            var isFair = primitives.Select((primitive, i) => ArcRadius.IsAtLeast(
                points[i].Position, points[i + 1].Position, primitive.SagittaMm, RadiusMm)
                && points[i].Position != points[i + 1].Position).All(fair => fair);
            if (isFair)
            {
                return new Stroke(points, primitives);
            }
        }
    }

    // Every stretch of land of the trace is a ditch that the handler takes, but for the slivers between two holes.
    private static DitchPlanPreview AssertParted(Func<GridCell, bool> isRiver, Stroke stroke)
    {
        var holes = Enumerable.Range(0, Shape.CellCount).Select(cell => new CellIndex(cell))
            .Where(cell => isRiver(Shape.CellAt(cell))).ToHashSet();
        var chain = GridResolve.ResolveChannel(stroke, Side, Side, new Bare());
        if (chain.Fault != ChannelFault.None || chain.Faces.Count == 0)
        {
            return new([], null);
        }

        var world = new World(height: cell => holes.Contains(cell) ? Ground - HoleDepth : Ground);
        world.Water.UnionWith(holes);
        var cells = CellsOf(stroke, [.. chain.Faces.Select(face => face.Face)]);
        var plan = world.EvaluatePlan(Trace(stroke));

        var next = 0;
        foreach (var stretch in DitchMouths.Split(cells, holes, cell => holes.Contains(cell) ? 0 : 1))
        {
            var run = cells.GetRange(stretch.FirstFace, stretch.FaceCount + 1);
            var isGiven = next < plan.Traces.Length && EndsOf(plan.Traces[next]) == (run[0], run[^1]);
            Assert.True(isGiven || IsSliver(stroke, stretch, run), $"no ditch for {stretch}, of {plan.Traces.Length}");
            next += isGiven ? 1 : 0;
        }

        Assert.Equal(next, plan.Traces.Length);
        Assert.All(plan.Traces, trace =>
        {
            Assert.True(trace.Findings.IsEmpty, string.Join(",", trace.Findings));
            Assert.DoesNotContain(CellsOf(trace.Stroke, trace.Order!.Value.Faces).ToArray()[1..^1], holes.Contains);
        });
        Assert.True(plan.Traces.Length == 0 || world.Send(plan.Command!.Value).Applied);

        return plan;
    }

    private static (CellIndex First, CellIndex Last) EndsOf(DitchTracePreview trace)
    {
        var cells = CellsOf(trace.Stroke, FacesOf(trace.Stroke));

        return (cells[0], cells[^1]);
    }

    private static List<CellIndex> CellsOf(Stroke stroke, ImmutableArray<FaceIndex> faces) =>
        DitchMouths.CellsOf(stroke, faces, Shape);

    // Told by the length of the line inside its cells of land.
    private static bool IsSliver(Stroke stroke, DitchStretch stretch, List<CellIndex> run)
    {
        var line = GridResolve.PolylineOf(stroke);
        var land = run.GetRange(1, run.Count - 2).Sum(cell =>
            line.Zip(line.Skip(1), (from, to) => LengthInside(Shape.CellAt(cell), from, to)).Sum());

        return stretch is { OpensAtStart: true, OpensAtEnd: true }
            && land < (stretch.FaceCount * MinFaceMm) + SliverToleranceMm;
    }

    private static double LengthInside(GridCell cell, Mm2 from, Mm2 to)
    {
        var (enters, leaves) = (0.0, 1.0);
        foreach (var (start, way, low) in new[]
        {
            ((double)from.X, (double)(to.X - from.X), cell.X * 2_000.0),
            (from.Z, to.Z - from.Z, cell.Z * 2_000.0),
        })
        {
            if (way == 0)
            {
                leaves = start < low || start > low + 2_000 ? 0 : leaves;
                continue;
            }

            var (a, b) = ((low - start) / way, (low + 2_000 - start) / way);
            (enters, leaves) = (Math.Max(enters, Math.Min(a, b)), Math.Min(leaves, Math.Max(a, b)));
        }

        return Math.Max(0, leaves - enters) * Distance(to.X - from.X, to.Z - from.Z);
    }

    private static string Told(Stroke stroke) => string.Join(" ", stroke.Points.ToArray()
        .Select((point, i) => $"({point.Position.X},{point.Position.Z})"
            + (i < stroke.Primitives.Length ? $" {stroke.Primitives[i].SagittaMm}" : string.Empty)));
}
