using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 008: the minimum radius, the width and what blocks a plan (roads rules 2, 5 and 13; pruebas.md
// CA-08, CA-10 and CA-19). RoadRulesOfData: min_curve_radius_m = 3, min_width_m = 1.5, max_width_m = 4.
public sealed class RoadPlanLimitsTests
{
    private const int MinRadiusMm = 3_000;
    private const int Width = 2_000;

    // A chord of 4 m with a sagitta of 2 m is a radius of 2 m; a semicircle of 6 m of chord, one of 3 m.
    [Theory]
    [InlineData(4_000, 2_000, PlanPartClass.NotBuildable)]
    [InlineData(4_000, -2_000, PlanPartClass.NotBuildable)]
    [InlineData(6_000, 3_000, PlanPartClass.Buildable)]
    [InlineData(5_998, 2_999, PlanPartClass.NotBuildable)]
    public void Arc_TighterThanTheMinimumRadiusOfItsType_IsNotBuildable(
        int chordMm, int sagittaMm, PlanPartClass expected)
    {
        var stroke = new Stroke(
            [new StrokePoint(new(100_000, 100_000)), new StrokePoint(new(100_000 + chordMm, 100_000))],
            [new Primitive(sagittaMm)]);

        var part = Single(new RoadPlanSection(stroke, Width));

        Assert.Equal(expected, part.Class);
        if (expected == PlanPartClass.NotBuildable)
        {
            var reason = Assert.Single(part.Reasons);
            Assert.Equal(RoadPlanReasons.MinRadius, reason.Code);
            Assert.Equal([0, MinRadiusMm], reason.Parameters);
        }
    }

    // CA-08: a corner the player draws tighter than the radius comes out of the fitting within it.
    [Fact]
    public void StrokeFittedByTheGeometry_KeepsTheMinimumRadius()
    {
        var samples = Enumerable.Range(0, 41).Select(i => new Mm2(100_000 + (i * 500), 100_000))
            .Concat(Enumerable.Range(1, 40).Select(i => new Mm2(120_000, 100_000 + (i * 500))))
            .ToArray();

        AssertFittedWithoutTightArcs(samples);
    }

    // CA-10: a freehand stroke with a seeded noise of 0.3 m.
    [Fact]
    public void NoisyFreehandStroke_IsFittedWithinTheMinimumRadius()
    {
        var random = new Random(7);
        var samples = Enumerable.Range(0, 81)
            .Select(i => new Mm2(
                60_000 + (i * 500),
                100_000 + (int)(8_000 * Math.Sin(i / 12.0)) + random.Next(-300, 301)))
            .ToArray();

        AssertFittedWithoutTightArcs(samples);
    }

    // CA-19: the width stays at the limit of the type and is marked.
    [Theory]
    [InlineData(1_490, 1_500, PlanPartClass.Adjusted)]
    [InlineData(1_500, 1_500, PlanPartClass.Buildable)]
    [InlineData(4_000, 4_000, PlanPartClass.Buildable)]
    [InlineData(4_010, 4_000, PlanPartClass.Adjusted)]
    public void Width_StaysWithinTheRangeOfItsType(int asked, int used, PlanPartClass expected)
    {
        var plan = new RoadPlan([Straight(asked)]);

        var part = Single(plan.Sections[0]);

        Assert.Equal(expected, part.Class);
        Assert.Equal(used, RoadPlanLimits.Clamped(plan, RoadRulesOfData.Rules).Sections[0].WidthMm);
        if (expected == PlanPartClass.Adjusted)
        {
            var reason = Assert.Single(part.Reasons);
            Assert.Equal(RoadPlanReasons.AdjustedWidth, reason.Code);
            Assert.Equal([asked, used], reason.Parameters);
        }
    }

    // The checks see the width that would be built: two roads 4.01 m apart do not touch with 4 m each.
    [Fact]
    public void TheChecks_UseTheClampedWidth()
    {
        var plan = new RoadPlan([Straight(6_000), Straight(6_000, z: 104_010)]);

        var parts = Evaluate(plan).Parts;

        Assert.All(parts, part => Assert.Equal(PlanPartClass.Adjusted, part.Class));
    }

    // Rule 5: a blocking reason stops the plan, an adjustment does not.
    [Theory]
    [InlineData(Width, 0, true)]
    [InlineData(5_000, 0, true)]
    [InlineData(Width, 2_000, false)]
    public void PlanWithABlockingReason_CannotBeConfirmed(int widthMm, int sagittaMm, bool confirmable)
    {
        var stroke = new Stroke(
            [new StrokePoint(new(100_000, 100_000)), new StrokePoint(new(104_000, 100_000))],
            [new Primitive(sagittaMm)]);
        var evaluation = Evaluate(new RoadPlan([Straight(Width, z: 130_000), new(stroke, widthMm)]));

        Assert.Equal(confirmable, RoadPlanLimits.IsConfirmable(evaluation));
    }

    private static void AssertFittedWithoutTightArcs(Mm2[] samples)
    {
        var limits = new FreeStrokeLimits(new CurveLimits(MinRadiusMm, ToleranceMm: 1), StrokeToleranceMm: 500);
        var fitted = StrokeFitting.Fit(samples, limits)!.Stroke;
        Assert.Contains(fitted.Primitives.ToArray(), primitive => primitive.SagittaMm != 0);

        var part = Single(new RoadPlanSection(fitted, Width));

        Assert.DoesNotContain(part.Reasons, reason => reason.Code == RoadPlanReasons.MinRadius);
    }

    private static RoadPlanSection Straight(int widthMm, int z = 100_000) => new(
        new Stroke([new StrokePoint(new(80_000, z)), new StrokePoint(new(120_000, z))], [default(Primitive)]),
        widthMm);

    private static PlanPart Single(RoadPlanSection section) => Assert.Single(Evaluate(new([section])).Parts);

    private static PlanEvaluation Evaluate(RoadPlan plan)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(
            plan, new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat), evaluation);

        return evaluation;
    }
}
