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

    // A trace crosses a face at least every side of a cell, but where it comes back by the one it crossed.
    private const int LongestMeanFaceMm = 2_200;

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
        // Westwards from the far side of the column, so it starts in the water.
        var plan = AssertParted(cell => cell.X == 25, Line(new(52_000, 13_000), new(30_000, 46_000)));

        Assert.Single(plan.Traces);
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
        const int Threads = 8;
        const int Strokes = 3_000;
        var random = new Random(Seed + (int)kind);
        var cases = Enumerable.Range(0, Strokes).Select(_ => RandomCase(random, kind)).ToArray();

        var failures = cases.AsParallel().AsOrdered().WithDegreeOfParallelism(Threads)
            .Select(each => FaultOf(each.River, each.Stroke)).OfType<string>().ToList();

        Assert.True(failures.Count == 0, $"{failures.Count} of {Strokes}: {string.Join('\n', failures.Take(5))}");
    }

    // Found by longer sweeps, all of them at the edge of what a cut can give.
    [Fact]
    public void Evaluate_ATraceThatGrazesAShore_IsParted()
    {
        // The line starts 3 mm from the shore: too short a ditch to be seen, or built.
        Assert.Single(AssertParted(cell => cell.X - cell.Z == 15, Line(new(38_823, 7_998), new(43_404, 48_679))).Traces);

        // So nearly along a side of the cell of the hole that it takes some centimetres to get a millimetre in.
        AssertParted(cell => cell.X + cell.Z == 23, Line(new(23_968, 16_947), new(24_104, 38_518)));

        // Out of the hole, a dip back into it by the next cell, and out for good.
        AssertParted(cell => cell.Z == 26, new Stroke(
            [new(new(26_180, 52_655)), new(new(31_208, 54_645)), new(new(39_638, 52_368)), new(new(27_182, 5_677))],
            [default, new Primitive(1_336), default]));

        // The end of the arc is on the line of the shore it has just crossed.
        AssertParted(
            cell => cell.X + cell.Z is 15 or 16,
            new Stroke([new(new(33_000, 12_000)), new(new(24_000, 6_000))], [new Primitive(-1_895)]));

        // Its first 0.8 m are 3 mm out of the hole: the arc of them is a line on the shore.
        Assert.Single(AssertParted(
            cell => cell.Z is >= 21 and < 25,
            new Stroke([new(new(29_000, 42_000)), new(new(40_000, 59_000))], [new Primitive(5_752)])).Traces);
    }

    // Finding 1: only by a dip of millimetres does this arc go round the first cell of the hole, and no shorter one
    // does. It is one in some 100,000 traces; it is refused and not left out, and the rest is told.
    [Fact]
    public void Evaluate_AStretchThatNoCutGives_IsRefusedAndNotLeftOut()
    {
        var plan = InAValleyWith(cell => cell.X + cell.Z is >= 25 and < 28).EvaluatePlan(Trace(new Stroke(
            [new(new(40_181, 21_002)), new(new(32_666, 21_445))], [new Primitive(762)])));

        var refused = plan.Traces[0];
        Assert.Equal((PlanPartClass.NotBuildable, DitchReasons.FacesMismatch), (refused.Class, refused.Findings[0].Reason));
        Assert.Null(plan.Command);
    }

    // Finding 6: 41.8 m of land no further than 8 mm from the shore, which no cut gives. The player drew them.
    [Fact]
    public void Evaluate_ALongTraceAlongAShore_IsRefusedAndNotLeftOut()
    {
        var plan = InAValleyWith(cell => cell.X == 16).EvaluatePlan(Trace(Line(new(31_992, 54_401), new(32_001, 7_403))));

        var refused = Assert.Single(plan.Traces);
        Assert.Equal((PlanPartClass.NotBuildable, DitchReasons.FacesMismatch), (refused.Class, refused.Findings[0].Reason));
        Assert.Null(plan.Command);
    }

    // Finding 6: both ends within a centimetre of the line of a shore.
    [Fact]
    public void Evaluate_AnyTraceAlongAShore_LosesNoLongStretch()
    {
        const int Seed = 6;
        const int Strokes = 1_000;
        const int Shore = 32_000;
        var random = new Random(Seed);
        var world = InAValleyWith(cell => cell.X == Shore / 2_000);
        int Beside() => Shore + random.Next(-10, 11);
        for (var i = 0; i < Strokes; i++)
        {
            var stroke = Line(new(Beside(), random.Next(4_000, 30_000)), new(Beside(), random.Next(34_000, 60_000)));
            var cells = CellsOf(stroke, FacesOf(stroke));
            var longOnes = DitchMouths.Split(cells, world.Water, cell => world.Water.Contains(cell) ? 0 : 1)
                .Count(stretch => !IsSliver(stroke, stretch, cells.GetRange(stretch.FirstFace, stretch.FaceCount + 1)));

            var plan = world.EvaluatePlan(Trace(stroke));

            Assert.True(plan.Traces.Length >= longOnes, $"{plan.Traces.Length} of {longOnes}: {Told(stroke)}");
        }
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

    // Finding 7: a trench dug a metre into a filled level area, out by its edge to lower ground.
    [Fact]
    public void Evaluate_AcrossATrenchDugInFilledGround_GivesTwoDitches()
    {
        var world = FilledGroundWithATrench(dug: HoleDepth);

        AssertCrossedAsAHole(world);
    }

    // As finding 7: the last thing dug counts, though the trench had been filled back before.
    [Fact]
    public void Evaluate_AcrossATrenchFilledBackAndDugAgain_GivesTwoDitches()
    {
        var world = FilledGroundWithATrench(dug: HoleDepth);
        world.Excavations.Add(new(2, [], []) { Filled = world.Excavations[0].Cells });
        world.Excavations.Add(world.Excavations[0] with { Order = 3 });

        AssertCrossedAsAHole(world);
    }

    // As finding 7: filled halfway it is still lower than both its banks, whatever there is at its way out.
    [Fact]
    public void Evaluate_AcrossATrenchFilledHalfwayWithAWayOut_GivesTwoDitches()
    {
        var world = FilledGroundWithATrench(dug: HoleDepth / 2);
        world.Excavations.Add(new(2, [], []) { Filled = world.Excavations[0].Cells });

        AssertCrossedAsAHole(world);
    }

    // The same for a bed, which no order has dug.
    [Fact]
    public void Evaluate_AcrossABedFilledHalfwayWithAWayOut_GivesTwoDitches()
    {
        var world = FilledGroundWithATrench(dug: HoleDepth / 2);
        world.Water.UnionWith(world.Excavations[0].Cells);
        world.Excavations.Clear();

        AssertCrossedAsAHole(world);
    }

    // The closing fills of a cancelled order are published with what it had dug.
    [Fact]
    public void Evaluate_AcrossATrenchThatItsOwnOrderFilledBack_IsBuiltWhole()
    {
        var world = FilledGroundWithATrench(dug: 0);
        world.Excavations[0] = world.Excavations[0] with { Filled = world.Excavations[0].Cells };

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

    // Rows 0 to 7 were filled two metres and column 4 of them was dug; from row 8 on the ground is lower than all.
    private static World FilledGroundWithATrench(int dug)
    {
        const int FilledRows = 8;
        const int Fill = 2 * HoleDepth;
        bool IsFilled(CellIndex cell) => cell.Value / Side < FilledRows;
        bool IsTrench(CellIndex cell) => IsFilled(cell) && cell.Value % Side == 4;
        var cells = Enumerable.Range(0, Shape.CellCount).Select(cell => new CellIndex(cell)).ToArray();
        var world = new World(height: cell => IsFilled(cell) ? Ground - Fill : Ground - (2 * Fill));
        world.Fill(Fill, [.. cells.Where(cell => IsFilled(cell) && !IsTrench(cell))]);
        world.Fill(Fill - dug, [.. cells.Where(IsTrench)]);
        ExcavationShape shape = new([new(9_000, 1_000), new(9_000, 15_000)], 2_000, new Elevation(Ground - HoleDepth));
        world.Excavations.Add(new(1, [shape], [.. cells.Where(IsTrench)]));

        return world;
    }

    private static void AssertCrossedAsAHole(World world)
    {
        var plan = world.EvaluatePlan(Trace(Straight()));

        Assert.Equal([(false, true), (true, false)], plan.Traces.Select(MouthsOf));
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    private static World InAValleyWith(Func<GridCell, bool> isRiver)
    {
        var holes = Enumerable.Range(0, Shape.CellCount).Select(cell => new CellIndex(cell))
            .Where(cell => isRiver(Shape.CellAt(cell))).ToHashSet();
        var world = new World(height: cell => holes.Contains(cell) ? Ground - HoleDepth : Ground);
        world.Water.UnionWith(holes);

        return world;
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
    private static World AlongABed(int firstRow, int lastRow) =>
        InAValleyWith(cell => cell.Z >= firstRow && cell.Z <= lastRow);

    // Up to five cells wide, straight or in diagonal.
    private readonly record struct River(int First, int Width, int Way)
    {
        public bool Holds(GridCell cell) => Way switch
        {
            0 => cell.X,
            1 => cell.Z,
            2 => cell.X + cell.Z,
            _ => cell.X - cell.Z,
        } is var at && at >= First && at < First + Width;
    }

    private static (River River, Stroke Stroke) RandomCase(Random random, StrokeKind kind)
    {
        var way = random.Next(4);
        var first = way < 2 ? random.Next(Side) : random.Next(-Side, 2 * Side);

        return (new River(first, random.Next(1, 6), way), RandomStroke(random, kind));
    }

    // Null if the trace is parted as it has to be.
    private static string? FaultOf(River river, Stroke stroke)
    {
        try
        {
            AssertParted(river.Holds, stroke);

            return null;
        }
        catch (Exception fault)
        {
            return $"{river}, {Told(stroke)}: {fault.Message}";
        }
    }

    // Turning less than half back, as what doubles back has faces too long. Within the map and no arc tighter than the
    // radius, so that the trace is cut as drawn.
    private static Stroke RandomStroke(Random random, StrokeKind kind)
    {
        var step = kind is StrokeKind.LineInMetres or StrokeKind.ArcInMetres ? 1_000 : 1;
        Mm2 Point() => new(
            random.Next(20_000 / step, 44_000 / step) * step, random.Next(4_000 / step, 60_000 / step) * step);
        while (true)
        {
            var points = Enumerable.Range(0, kind == StrokeKind.Several ? random.Next(3, 5) : 2)
                .Select(_ => new StrokePoint(Point())).ToArray();
            var primitives = points.Skip(1).Select((to, i) =>
            {
                var chord = (int)Distance(
                    to.Position.X - points[i].Position.X, to.Position.Z - points[i].Position.Z);
                var isArc = kind is StrokeKind.Arc or StrokeKind.ArcInMetres
                    || (kind == StrokeKind.Several && random.Next(2) == 0);

                return new Primitive(isArc ? random.Next(-chord / 3, (chord / 3) + 1) : 0);
            }).ToArray();
            if (Enumerable.Range(0, primitives.Length).All(i => IsFair(points, primitives[i], i)))
            {
                return new Stroke(points, primitives);
            }
        }
    }

    private static bool IsFair(StrokePoint[] points, Primitive primitive, int place)
    {
        var (from, to) = (points[place].Position, points[place + 1].Position);

        return from != to
            && ArcRadius.IsAtLeast(from, to, primitive.SagittaMm, RadiusMm)
            && (place == 0 || GoesOn(points[place - 1].Position, from, to));
    }

    private static bool GoesOn(Mm2 from, Mm2 through, Mm2 to) =>
        ((long)(through.X - from.X) * (to.X - through.X)) + ((long)(through.Z - from.Z) * (to.Z - through.Z)) > 0;

    // Every stretch of land of the trace is a ditch that the handler takes, but for the slivers at a shore. Nothing is
    // asked of a trace refused as drawn, such as one that doubles back.
    private static DitchPlanPreview AssertParted(Func<GridCell, bool> isRiver, Stroke stroke)
    {
        var chain = GridResolve.ResolveChannel(stroke, Side, Side, new Bare());
        if (chain.Faces.Count == 0 || chain.LengthMm > chain.Faces.Count * LongestMeanFaceMm)
        {
            return new([], null);
        }

        var world = InAValleyWith(isRiver);
        var holes = world.Water;
        var cells = CellsOf(stroke, [.. chain.Faces.Select(face => face.Face)]);
        var plan = world.EvaluatePlan(Trace(stroke));

        var next = 0;
        foreach (var stretch in DitchMouths.Split(cells, holes, cell => holes.Contains(cell) ? 0 : 1))
        {
            var run = cells.GetRange(stretch.FirstFace, stretch.FaceCount + 1);
            var isGiven = next < plan.Traces.Length && Gives(plan.Traces[next], stroke, stretch, run);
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

    // From the cell of each mouth, or from the end of the trace where it has none.
    private static bool Gives(DitchTracePreview trace, Stroke drawn, DitchStretch stretch, List<CellIndex> run)
    {
        var cells = CellsOf(trace.Stroke, FacesOf(trace.Stroke));

        return (stretch.OpensAtStart ? cells[0] == run[0] : trace.Stroke.Points[0] == drawn.Points[0])
            && (stretch.OpensAtEnd ? cells[^1] == run[^1] : trace.Stroke.Points[^1] == drawn.Points[^1]);
    }

    private static List<CellIndex> CellsOf(Stroke stroke, ImmutableArray<FaceIndex> faces) =>
        DitchMouths.CellsOf(stroke, faces, Shape);

    // Told by the length of the line inside its cells of land.
    private static bool IsSliver(Stroke stroke, DitchStretch stretch, List<CellIndex> run)
    {
        var line = GridResolve.PolylineOf(stroke);
        var (skipped, left) = (stretch.OpensAtStart ? 1 : 0, stretch.OpensAtEnd ? 1 : 0);
        var land = run.GetRange(skipped, run.Count - skipped - left).Sum(cell =>
            line.Zip(line.Skip(1), (from, to) => LengthInside(Shape.CellAt(cell), from, to)).Sum());

        return skipped + left > 0
            && (land < (stretch.FaceCount * MinFaceMm) + SliverToleranceMm
                || (land < GridResolve.CellSizeMm && IsAlongTheShore(line, stretch, run)));
    }

    // No further from the line of its mouth than a chord may stray from its arc.
    private static bool IsAlongTheShore(List<Mm2> line, DitchStretch stretch, List<CellIndex> run)
    {
        var land = run.ToHashSet();
        land.Remove(stretch.OpensAtStart ? run[0] : run[^1]);
        var (at, beside) = stretch.OpensAtStart
            ? (Shape.CellAt(run[1]), Shape.CellAt(run[0]))
            : (Shape.CellAt(run[^2]), Shape.CellAt(run[^1]));

        return line.Where(point => land.Contains(Shape.CellContaining(point))).All(point =>
            (at.X != beside.X
                ? Math.Abs(point.X - (Math.Max(at.X, beside.X) * 2_000))
                : Math.Abs(point.Z - (Math.Max(at.Z, beside.Z) * 2_000))) <= ArcSampling.ToleranceMm);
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
