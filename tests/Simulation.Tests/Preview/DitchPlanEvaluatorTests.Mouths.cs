using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 041: a trace stops at the shore of a hole and is parted where it crosses one.
/// The straight trace runs east from x = 1 m to 17 m over cells 0 to 8 of its row.</summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int HoleDepth = 10_000;
    private const int LengthToleranceMm = 1;

    // The length of an arc is that of its chords (ADR-0020 D2), and a shorter arc is halved into others. Up to a
    // centimetre of error is taken as good (decision of the user, 2026-12-31).
    private const int ArcLengthToleranceMm = 10;

    [Fact]
    public void Evaluate_EndingInTheWater_StopsAtTheShoreWithAMouth()
    {
        var world = WithHoles(6, 7, 8);

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        AssertStretch(preview, firstFace: 0, faceCount: 6, fromX: 1_000, toX: 12_000);
        Assert.Equal((false, true), MouthsOf(preview));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_StartingInTheWater_StartsAtTheShoreWithAMouth()
    {
        var world = WithHoles(0, 1, 2);

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        AssertStretch(preview, firstFace: 2, faceCount: 6, fromX: 6_000, toX: 17_000);
        Assert.Equal((true, false), MouthsOf(preview));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_CrossingAHole_GivesTwoDitchesInTheSameCommand()
    {
        var world = WithHoles(4);

        var plan = world.EvaluatePlan(Trace(Straight()));

        Assert.Equal(2, plan.Traces.Length);
        AssertStretch(plan.Traces[0], firstFace: 0, faceCount: 4, fromX: 1_000, toX: 8_000);
        AssertStretch(plan.Traces[1], firstFace: 4, faceCount: 4, fromX: 10_000, toX: 17_000);
        Assert.Equal((false, true), MouthsOf(plan.Traces[0]));
        Assert.Equal((true, false), MouthsOf(plan.Traces[1]));
        Assert.All(plan.Traces, trace => Assert.Equal(0, trace.Source));
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    [Fact]
    public void Evaluate_CrossingTwoHoles_GivesThreeAndOnlyTheFirstKeepsTheIntake()
    {
        var world = WithHoles(2, 6);
        var pinned = Trace(Straight()) with { Pins = [new PinnedBed(0, new Elevation(Ground - 2_000))] };

        var plan = world.EvaluatePlan(pinned);

        Assert.Equal(3, plan.Traces.Length);
        Assert.Equal([1, 0, 0], plan.Traces.Select(trace => trace.Order!.Value.Pins.Length));
        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    [Fact]
    public void Evaluate_WhollyInAHole_IsDiscarded()
    {
        var world = WithHoles(0, 1, 2, 3, 4, 5, 6, 7, 8);

        var plan = world.EvaluatePlan(Trace(Straight()), Trace(Line(new(1_000, 11_000), new(1_500, 11_000))));

        Assert.Empty(plan.Traces);
        Assert.Null(plan.Command);
    }

    // Lower ground that is neither water nor a trench, and water filled back to the ground, are not holes.
    [Theory]
    [InlineData(Ground - HoleDepth, false)]
    [InlineData(Ground, true)]
    public void Evaluate_WhatIsNoHole_IsNotCut(int height, bool isWater)
    {
        var world = new World(height: cell => cell == Cell(4, 5) ? height : Ground);
        if (isWater)
        {
            world.Water.Add(Cell(4, 5));
        }

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        Assert.Equal(FacesOf(Straight()), preview.Order!.Value.Faces);
        Assert.Equal((false, false), MouthsOf(preview));
        Assert.True(world.Send(preview.Order.Value).Applied);
    }

    [Fact]
    public void Evaluate_ABranchFromAnotherDitch_IsNotCut()
    {
        var world = new World();
        world.Build(Straight());

        var preview = Assert.Single(world.Evaluate(Trace(Line(new(9_000, 11_000), new(9_000, 21_000)))));

        Assert.Equal((false, false), MouthsOf(preview));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // A trench is dug with a shape; what a road or a level area dug has none.
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    public void Evaluate_OverWhatWasDug_IsCutOnlyByATrench(bool hasShape, int ditches)
    {
        var world = new World(height: cell => cell == Cell(4, 5) ? Ground - HoleDepth : Ground);
        ExcavationShape[] shapes = hasShape
            ? [new([new(9_000, 1_000), new(9_000, 21_000)], 2_000, new Elevation(Ground - HoleDepth))]
            : [];
        world.Excavations.Add(new PublishedExcavation(1, [.. shapes], [Cell(4, 5)]));

        Assert.Equal(ditches, world.Evaluate(Trace(Straight())).Length);
    }

    // Across the bend of an arc of the same circle, parted by a column of water.
    [Fact]
    public void Evaluate_AnArcCrossingAHole_KeepsItsCircle()
    {
        var world = new World(height: cell => cell.Value % Side == 4 ? Ground - HoleDepth : Ground);
        world.Water.UnionWith(Enumerable.Range(0, Side).Select(z => Cell(4, z)));
        var drawn = new Stroke([new(new(1_000, 21_000)), new(new(17_000, 21_000))], [new Primitive(3_000)]);
        var (centreX, centreZ, radius) = CircleOf(drawn);

        var plan = world.EvaluatePlan(Trace(drawn));

        Assert.Equal(2, plan.Traces.Length);
        foreach (var piece in plan.Traces)
        {
            var (x, z, pieceRadius) = CircleOf(piece.Stroke);
            var (start, end) = (piece.Stroke.Points[0].Position, piece.Stroke.Points[^1].Position);
            Assert.All(new[] { start, end }, point => Assert.InRange(
                Distance(point.X - centreX, point.Z - centreZ),
                radius - LengthToleranceMm, radius + LengthToleranceMm));
            // A sagitta in whole millimetres tells the radius of a short arc only roughly.
            Assert.InRange(pieceRadius, radius * 0.995, radius * 1.005);
            Assert.InRange(Distance(x - centreX, z - centreZ), 0, radius * 0.01);
            var length = GridResolve.ResolveChannel(piece.Stroke, Side, Side, new Bare()).LengthMm;
            Assert.InRange(length - LengthBetween(drawn, start.X, end.X), -ArcLengthToleranceMm, ArcLengthToleranceMm);
        }

        Assert.True(world.Send(plan.Command!.Value).Applied);
    }

    // Both the arc itself and its chords, which are what the water runs along.
    [Fact]
    public void Evaluate_AnyCutArc_IsAsLongAsItsPartOfTheCircle()
    {
        const int Seed = 1;
        const int Strokes = 3_000;
        var random = new Random(Seed);
        var strays = new List<(double Stray, string Case)>();
        for (var i = 0; i < Strokes; i++)
        {
            var (river, stroke) = RandomCase(random, i % 2 == 0 ? StrokeKind.Arc : StrokeKind.ArcInMetres);
            strays.AddRange(InAValleyWith(river.Holds).Evaluate(Trace(stroke))
                .Where(piece => piece.Stroke != stroke && piece.Order is not null)
                .SelectMany(piece => new[] { ArcLength(piece.Stroke), ChordsLength(piece.Stroke) }.Select(length => (
                    Math.Abs(length - PartOfTheCircle(stroke, piece.Stroke)), $"{river}, {Told(stroke)}"))));
        }

        Assert.NotEmpty(strays);
        var beyond = strays.Where(each => each.Stray > ArcLengthToleranceMm).OrderDescending().ToList();
        Assert.True(beyond.Count == 0, $"{beyond.Count} of {strays.Count}: {string.Join('\n', beyond.Take(5))}");
    }

    private static double ChordsLength(Stroke stroke) =>
        GridResolve.ResolveChannel(stroke, Side, Side, new Bare()).LengthMm;

    private static double ArcLength(Stroke arc)
    {
        var (from, to) = (arc.Points[0].Position, arc.Points[^1].Position);
        var chord = Distance(to.X - from.X, to.Z - from.Z);
        var sagitta = Math.Abs(arc.Primitives[0].SagittaMm);

        return sagitta == 0 ? chord : 4 * Math.Atan(2 * sagitta / chord) * CircleOf(arc).Radius;
    }

    // An arc is half a circle at most.
    private static double PartOfTheCircle(Stroke arc, Stroke piece)
    {
        var (centreX, centreZ, radius) = CircleOf(arc);
        double AngleOf(StrokePoint point) => Math.Atan2(point.Position.Z - centreZ, point.Position.X - centreX);
        var turn = Math.Abs(AngleOf(piece.Points[^1]) - AngleOf(piece.Points[0]));

        return Math.Min(turn, (2 * Math.PI) - turn) * radius;
    }

    // The cells of the row of the straight trace, told by their x, are lower ground with water.
    private static World WithHoles(params int[] columns)
    {
        var holes = columns.Select(x => Cell(x, 5)).ToHashSet();
        var world = new World(height: cell => holes.Contains(cell) ? Ground - HoleDepth : Ground);
        world.Water.UnionWith(holes);

        return world;
    }

    private static void AssertStretch(DitchTracePreview preview, int firstFace, int faceCount, int fromX, int toX)
    {
        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.Equal(FacesOf(Straight()).Skip(firstFace).Take(faceCount), preview.Order!.Value.Faces);
        var (start, end) = (preview.Stroke.Points[0].Position, preview.Stroke.Points[^1].Position);
        Assert.InRange(start.X, fromX - LengthToleranceMm, fromX + LengthToleranceMm);
        Assert.InRange(end.X, toX - LengthToleranceMm, toX + LengthToleranceMm);
        Assert.Equal((11_000, 11_000), (start.Z, end.Z));
    }

    private static (bool Start, bool End) MouthsOf(DitchTracePreview preview) =>
        (preview.Order!.Value.Profile.OpensAtStart, preview.Order.Value.Profile.OpensAtEnd);

    // Of the chords of a stroke that always goes east, between two distances east.
    private static double LengthBetween(Stroke stroke, int fromX, int toX)
    {
        var line = GridResolve.PolylineOf(stroke);

        return line.Zip(line.Skip(1), (a, b) =>
        {
            double inside = Math.Min(b.X, toX) - Math.Max(a.X, fromX);

            return inside <= 0 ? 0 : Distance(b.X - a.X, b.Z - a.Z) * inside / (b.X - a.X);
        }).Sum();
    }

    private static double Distance(double x, double z) => Math.Sqrt((x * x) + (z * z));

    // The circle of the only arc of a stroke: a sagitta to the left of the way, its centre on the other side.
    private static (double X, double Z, double Radius) CircleOf(Stroke stroke)
    {
        var (from, to) = (stroke.Points[0].Position, stroke.Points[1].Position);
        double sagitta = stroke.Primitives[0].SagittaMm;
        var (dx, dz) = ((double)(to.X - from.X), (double)(to.Z - from.Z));
        var chord = Distance(dx, dz);
        var radius = ((chord * chord / 4) + (sagitta * sagitta)) / (2 * Math.Abs(sagitta));
        var back = Math.Sign(sagitta) * (radius - Math.Abs(sagitta));

        return (((from.X + to.X) / 2.0) - (dz / chord * back), ((from.Z + to.Z) / 2.0) + (dx / chord * back), radius);
    }
}
