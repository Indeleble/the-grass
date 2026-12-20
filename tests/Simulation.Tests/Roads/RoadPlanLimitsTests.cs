using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Geometry;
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

    // Story 039, CA-H039-3: a kink between two lines is a curve of radius 0 (rule 2), unless its point is aligned.
    [Theory]
    [InlineData(100_000, 100_000, 120_000, true)]
    [InlineData(100_001, 120_000, 100_000, false)]
    [InlineData(100_002, 120_000, 100_000, true)]
    public void KinkBetweenTwoLines_IsTooTightACurve(int kinkZ, int endX, int endZ, bool isKink)
    {
        var part = Single(Polyline(Width, new(80_000, 100_000), new(100_000, kinkZ), new(endX, endZ)));

        if (isKink)
        {
            Assert.Equal(PlanPartClass.NotBuildable, part.Class);
            var reason = Assert.Single(part.Reasons);
            Assert.Equal(RoadPlanReasons.MinRadius, reason.Code);
            Assert.Equal([0, MinRadiusMm], reason.Parameters);
        }
        else
        {
            Assert.Equal(PlanPartClass.Buildable, part.Class);
        }
    }

    // CA-H039-4 (CU-05): first the angle. A kink of 170° is a junction angle, not a radius; rounded, 90° and 45°
    // have neither.
    [Fact]
    public void KinkOf170Degrees_IsANarrowJunctionAngle()
    {
        var part = Single(Polyline(Wide, StraightStrokeTests.Turning(170, legMm: 60_000)));

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal([JunctionLimits.AngleReason], part.Reasons.Select(reason => reason.Code));
    }

    [Theory]
    [InlineData(90)]
    [InlineData(45)]
    public void RoundedKink_HasNeitherAngleNorRadiusToBlockIt(int turnDegrees)
    {
        var rounded = StraightStroke.Round(StraightStrokeTests.Turning(turnDegrees), Wide, StrokeLimits)!.Stroke;

        var part = Single(new RoadPlanSection(rounded, Wide));

        Assert.Equal(PlanPartClass.Buildable, part.Class);
    }

    // CA-H039-8: two right turns closer than the sum of the reaches of their arcs are left as drawn and rejected.
    [Theory]
    [InlineData(0, PlanPartClass.Buildable)]
    [InlineData(-1, PlanPartClass.NotBuildable)]
    public void TwoKinksCloserThanTheirCuts_AreRejected(int offsetMm, PlanPartClass expected)
    {
        var apart = (2 * StraightStrokeTests.ReachOfARightTurn()) + offsetMm;
        Mm2[] points = [new(80_000, 100_000), new(100_000, 100_000), new(100_000, 100_000 + apart), new(120_000, 100_000 + apart)];

        var part = Single(new RoadPlanSection(StraightStroke.Round(points, Wide, StrokeLimits)!.Stroke, Wide));

        Assert.Equal(expected, part.Class);
        Assert.All(part.Reasons, reason => Assert.Equal(RoadPlanReasons.MinRadius, reason.Code));
    }

    // CA-H039-8: a kink closer to a junction than the cut of the junction plus the reach of its arc is rejected,
    // not absorbed. Its platform has no room before the arc, so the junction itself is not built (`overlap`); the
    // line between them keeps a millimetre at least, so the threshold is a millimetre past the sum.
    [Theory]
    [InlineData(90, 1, false)]
    [InlineData(90, 0, true)]
    [InlineData(90, -1, true)]
    [InlineData(90, -2_000, true)]
    [InlineData(45, 1, false)]
    [InlineData(45, 0, true)]
    [InlineData(45, -1, true)]
    public void KinkCloserToAJunctionThanTheirCuts_IsRejected(int turnDegrees, int offsetMm, bool rejected)
    {
        var node = new Mm2(100_000, 100_000);
        var away = (int)CutOfATee(node) + ReachSouthThen(node, turnDegrees) + offsetMm;
        var road = new RoadPlanSection(StraightStroke.Round(SouthThen(node, away, turnDegrees), Wide, StrokeLimits)!.Stroke, Wide);

        var part = Evaluate(new RoadPlan([Straight(Wide), road])).Parts[1];

        var reasons = string.Join(", ", part.Reasons.Select(reason => reason.Code));
        Assert.True((rejected ? PlanPartClass.NotBuildable : PlanPartClass.Buildable) == part.Class, reasons);
        Assert.All(part.Reasons, reason => Assert.Contains(reason.Code, new[] { JunctionLimits.OverlapReason, RoadPlanReasons.MinRadius }));
    }

    // From the node south for that distance, then turning that many degrees towards the east, for 30 m.
    private static Mm2[] SouthThen(Mm2 node, int awayMm, int turnDegrees)
    {
        var radians = turnDegrees * Math.PI / 180;
        var kink = new Mm2(node.X, node.Z + awayMm);

        return [node, kink, new(kink.X + (int)Math.Round(30_000 * Math.Sin(radians)), kink.Z + (int)Math.Round(30_000 * Math.Cos(radians)))];
    }

    // How far from the kink its arc starts.
    private static int ReachSouthThen(Mm2 node, int turnDegrees)
    {
        const int Far = 50_000;
        var stroke = StraightStroke.Round(SouthThen(node, Far, turnDegrees), Wide, StrokeLimits)!.Stroke;

        return node.Z + Far - stroke.Points[1].Position.Z;
    }

    // The cut of the branch to the south of a T of three wide roads, long and straight.
    private static long CutOfATee(Mm2 node)
    {
        JunctionBranch[] branches =
        [
            new(0, node with { X = node.X - 20_000 }, Wide), new(1, node with { X = node.X + 20_000 }, Wide),
            new(2, node with { Z = node.Z + 20_000 }, Wide),
        ];
        var tee = JunctionBuilder.Build(0, node, branches, RoadRulesOfData.Rules.JunctionShape)!;

        return tee.Branches.ToArray().Single(branch => branch.Axis.SegmentId == 2).Cut;
    }

    private const int Wide = 4_000;

    private static StraightStrokeLimits StrokeLimits => new(
        new CurveLimits(MinRadiusMm, RoadRulesOfData.Rules.JunctionShape.ToleranceMm), RoadRulesOfData.Rules.JunctionLimits);

    private static RoadPlanSection Polyline(int widthMm, params Mm2[] points) => new(
        new Stroke([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]), widthMm);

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
