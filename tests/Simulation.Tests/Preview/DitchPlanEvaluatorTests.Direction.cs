using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 015g: the ground decides where the bed of a ditch starts, not the way it was
/// drawn. The straight trace runs over cells 0 to 8 of its row.</summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int HalfMetre = 5_000;
    private const int Raised = 1_000;

    // A shore at 10.00 and another at 10.50, half a metre deep.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_DrawnEitherWayOnASlope_TheBedFallsFromTheHighSide(bool isBackwards)
    {
        var world = new World(height: cell => cell.Value % Side >= 4 ? Ground + HalfMetre : Ground);
        var drawn = Drawn(Straight(), isBackwards);

        var plan = world.EvaluatePlan(Trace(drawn, Standard with { DepthUnits = HalfMetre }) with { Slope = Flat });

        var preview = Assert.Single(plan.Traces);
        Assert.Equal((Ground, Ground - HalfMetre), (preview.Levels[0].Bed.Units, preview.Levels[^1].Bed.Units));
        Assert.Equal(17_000, plan.Command!.Value.Traces[0].Points[0].Position.X);
        Assert.True(world.Send(plan.Command.Value).Applied);
    }

    /// <summary>What a trace is drawn over.</summary>
    public enum Drawing
    {
        ALine,
        AnArc,
        AnArcUnderTheRadius,
        IntoTheWater,
        AcrossAHole,
    }

    // CA-69. With the slope of the data, whose lengths are shared from the start of the trace.
    [Theory]
    [InlineData(Drawing.ALine)]
    [InlineData(Drawing.AnArc)]
    [InlineData(Drawing.AnArcUnderTheRadius)]
    [InlineData(Drawing.IntoTheWater)]
    [InlineData(Drawing.AcrossAHole)]
    public void Evaluate_DrawnFromAToBOrFromBToA_IsTheSameDitch(Drawing drawing)
    {
        var (world, stroke) = DrawingOf(drawing);
        var pinned = Trace(stroke) with { IntakeDepthUnits = 2_000 };
        var mouth = drawing is Drawing.IntoTheWater or Drawing.AcrossAHole;

        var there = world.EvaluatePlan(pinned);
        var back = world.EvaluatePlan(pinned with { Stroke = Drawn(stroke, isBackwards: true) });

        AssertSameDitches(there, back);
        Assert.Equal(mouth, there.Traces.Any(each => each.Order!.Value.Profile is { OpensAtStart: true }
            or { OpensAtEnd: true }));
        Assert.True(world.Send(back.Command!.Value).Applied);
    }

    // A hollow nearer the west end: from there the bed would stay low for most of the trace.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_EndsAtTheSameHeight_StartsAtTheOneThatDigsLess(bool isBackwards)
    {
        var world = new World(height: cell => cell == Cell(2, 5) ? Ground - 4_000 : Ground);

        var plan = world.EvaluatePlan(Trace(Drawn(Straight(), isBackwards)) with { Slope = Flat });

        Assert.Equal(17_000, plan.Command!.Value.Traces[0].Points[0].Position.X);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_OnTheFlat_StartsAtTheCellOfTheLowerIndex(bool isBackwards)
    {
        var plan = new World().EvaluatePlan(Trace(Drawn(Straight(), isBackwards)));

        Assert.Equal(1_000, plan.Command!.Value.Traces[0].Points[0].Position.X);
    }

    // The east end runs into the water: its shore is the high side, though the hole is lower than all.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_AMouthOnTheHighSide_IsMeasuredAtTheShoreAndGoesWithItsEnd(bool isBackwards)
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            < 2 => Ground - 2_000,
            < 6 => Ground,
            _ => Ground - HoleDepth,
        });
        world.Water.UnionWith([Cell(6, 5), Cell(7, 5), Cell(8, 5)]);

        var plan = world.EvaluatePlan(Trace(Drawn(Straight(), isBackwards)));

        var order = Assert.Single(plan.Command!.Value.Traces);
        Assert.InRange(order.Points[0].Position.X, 12_000 - LengthToleranceMm, 12_000 + LengthToleranceMm);
        Assert.Equal((true, false), (order.Profile.OpensAtStart, order.Profile.OpensAtEnd));
        Assert.True(world.Send(plan.Command.Value).Applied);
    }

    // CA-56: one end 0.1 m above the rest, which is flat; the intake raised to 0.1 m or lowered to 0.8 m.
    [Theory]
    [InlineData(false, 1_000, Ground, Ground - DepthUnits)]
    [InlineData(true, 1_000, Ground, Ground - DepthUnits)]
    [InlineData(false, 8_000, Ground - 7_000, Ground - 7_000)]
    [InlineData(true, 8_000, Ground - 7_000, Ground - 7_000)]
    public void Evaluate_AnIntake_IsThatOfTheHighSide(bool isBackwards, int intake, int high, int rest)
    {
        var world = new World(height: cell => cell.Value % Side >= 7 ? Ground + Raised : Ground);
        var pinned = Trace(Drawn(Straight(), isBackwards)) with { Slope = Flat, IntakeDepthUnits = intake };

        var preview = Assert.Single(world.Evaluate(pinned));

        AssertBeds(preview, first: high, rest);
        Assert.Equal(17_000, preview.Stroke.Points[0].Position.X);
    }

    // The high end of the trace is the east one; the west ditch is higher at its mouth than at its end.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_CrossingAHole_GivesTheIntakeToTheHighEndAndEachDitchItsHighSide(bool isBackwards)
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            3 => Ground + 2_000,
            4 => Ground - HoleDepth,
            >= 7 => Ground + HalfMetre,
            _ => Ground,
        });
        world.Water.Add(Cell(4, 5));
        var pinned = Trace(Drawn(Straight(), isBackwards)) with { Slope = Flat, IntakeDepthUnits = 2_000 };

        var plan = world.EvaluatePlan(pinned);

        var orders = plan.Command!.Value.Traces.OrderBy(order => order.Points[0].Position.X).ToArray();
        Assert.Equal([0, 1], orders.Select(order => order.Pins.Length));
        Assert.InRange(orders[0].Points[0].Position.X, 8_000 - LengthToleranceMm, 8_000 + LengthToleranceMm);
        Assert.Equal(17_000, orders[1].Points[0].Position.X);
        Assert.True(world.Send(plan.Command.Value).Applied);
    }

    // The trace has a mouth of its own at one end, in a low cell with its shore at 10.00, crosses a hole, and its
    // other end is at 9.80: the high end is the mouth. Mirrored, the mouth is at the east end.
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Evaluate_CrossingAHoleFromAnAskedMouth_MeasuresThatEndAtItsShore(bool isBackwards, bool isMirrored)
    {
        const int LastColumn = 8;
        var world = new World(height: cell => (isMirrored ? LastColumn - (cell.Value % Side) : cell.Value % Side) switch
        {
            0 => Ground - 9_000,
            4 => Ground - HoleDepth,
            LastColumn => Ground - 2_000,
            _ => Ground,
        });
        world.Water.Add(Cell(4, 5));
        var isMouthFirst = isBackwards == isMirrored;
        var profile = Standard with { OpensAtStart = isMouthFirst, OpensAtEnd = !isMouthFirst };
        var pinned = Trace(Drawn(Straight(), isBackwards), profile) with { Slope = Flat, IntakeDepthUnits = 2_000 };

        var plan = world.EvaluatePlan(pinned);

        var orders = plan.Command!.Value.Traces.OrderBy(order => order.Points[0].Position.X);
        Assert.Equal(isMirrored ? [0, 1] : [1, 0], orders.Select(order => order.Pins.Length));
        Assert.True(world.Send(plan.Command.Value).Applied);
    }

    // Both ends as high. From the hollow by the west end the bed is too deep under the ridge; from the east it is not.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_EndsAtTheSameHeight_StartsAtTheOneThatCanBeBuilt(bool isBackwards)
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            2 => Ground - 4_000,
            5 or 6 => Ground + 10_000,
            _ => Ground,
        });

        var preview = Assert.Single(world.Evaluate(Trace(Drawn(Straight(), isBackwards)) with { Slope = Flat }));

        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.Equal(17_000, preview.Stroke.Points[0].Position.X);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // From a mod or already queued: the handler takes the order as it comes.
    [Fact]
    public void Handler_AnOrderTheOtherWay_IsAppliedFromItsFirstFace()
    {
        var world = new World(height: cell => cell.Value % Side >= 4 ? Ground + HalfMetre : Ground);
        var profile = Standard with { DepthUnits = HalfMetre };

        var outcome = world.Send(BuildDitches.TraceOf(Straight(), 0, profile, Flat, [], FacesOf(Straight())));

        Assert.True(outcome.Applied);
        Assert.True(world.Terrain.TryGetChannel(FacesOf(Straight())[0], out var first));
        Assert.Equal(HalfMetre, first.BedUnits);
    }

    [Fact]
    public void Evaluate_AProblemInATraceDrawnBackwards_PointsAtIt()
    {
        var south = Line(new(1_000, 21_000), new(17_000, 21_000));
        var world = new World(occupied: Cell(2, 10));

        var plan = world.EvaluatePlan(Trace(Straight()), Trace(Drawn(south, isBackwards: true)));

        Assert.Equal((PlanPartClass.NotBuildable, 1), (plan.Traces[1].Class, plan.Traces[1].Source));
    }

    private static Ratio Flat => new(0, 1);

    private static Stroke Drawn(Stroke stroke, bool isBackwards) => isBackwards
        ? new(
            [.. stroke.Points.ToArray().Reverse()],
            [.. stroke.Primitives.ToArray().Reverse().Select(part => new Primitive(-part.SagittaMm))])
        : stroke;

    private static (World World, Stroke Stroke) DrawingOf(Drawing drawing) => drawing switch
    {
        Drawing.ALine => (new World(), Straight()),
        Drawing.AnArc => (
            new World(), new Stroke([new(new(1_000, 21_000)), new(new(17_000, 21_000))], [new Primitive(3_000)])),
        Drawing.AnArcUnderTheRadius => (new World(), new Stroke(
            [new(new(11_000, 21_000)), new(new(15_000, 21_000)), new(new(15_000, 31_000))],
            [new Primitive(2_000), default])),
        Drawing.IntoTheWater => (WithHoles(6, 7, 8), Straight()),
        _ => (WithHoles(4), Straight()),
    };

    // The same faces, beds and command: with the same strokes, the same volume too.
    private static void AssertSameDitches(DitchPlanPreview expected, DitchPlanPreview actual)
    {
        Assert.Equal(expected.Traces.SelectMany(each => each.Levels), actual.Traces.SelectMany(each => each.Levels));
        Assert.Equal(Told(expected), Told(actual));
    }

    private static IEnumerable<string> Told(DitchPlanPreview plan) => plan.Command!.Value.Traces.Select(order =>
        string.Join(' ', [
            .. order.Points.Select(point => point.ToString()),
            .. order.Primitives.Select(part => part.ToString()),
            order.Profile.ToString(), order.Slope.ToString(),
            .. order.Pins.Select(pin => pin.ToString()),
            .. order.Faces.Select(face => face.ToString()),
        ]));
}
