using System;
using System.Collections.Generic;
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

    // Story 039, CA-H039-3: a kink between two lines is a curve of radius 0 (rule 2), unless its point is aligned or
    // turns so little that the arc of the minimum radius would be within the tolerance of it (previa r457 S1).
    [Theory]
    [InlineData(100_000, 100_000, 120_000, true)]
    [InlineData(100_001, 120_000, 100_000, false)]
    [InlineData(100_002, 120_000, 100_000, false)]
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

    // CA-H039-8 and story 068b: two right turns closer than the sum of the reaches of their arcs share the leg between
    // them, with arcs under the minimum radius, and are built.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public void TwoKinksCloserThanTheirCuts_AreBuilt(int offsetMm)
    {
        var apart = (2 * StraightStrokeTests.ReachOfARightTurn()) + offsetMm;
        Mm2[] points = [new(80_000, 100_000), new(100_000, 100_000), new(100_000, 100_000 + apart), new(120_000, 100_000 + apart)];

        var part = Single(new RoadPlanSection(StraightStroke.Round(points, Wide, StrokeLimits)!.Stroke, Wide));

        Assert.Equal(PlanPartClass.Buildable, part.Class);
    }

    // Previa r457 S1: turns of 1.0° to 3.0°, by tenths, between legs of 20 m: what the rounding gives always builds,
    // and no part it marks as adjusted is a line.
    [Fact]
    public void GentleKinks_RoundToWhatTheEvaluatorBuilds()
    {
        for (var tenths = 10; tenths <= 30; tenths++)
        {
            var radians = tenths * Math.PI / 1_800;
            Mm2[] points = [new(0, 0), new(20_000, 0), new(20_000 + (int)Math.Round(20_000 * Math.Cos(radians)), (int)Math.Round(20_000 * Math.Sin(radians)))];
            var rounded = StraightStroke.Round(points, Wide, StrokeLimits)!;

            var part = Single(new RoadPlanSection(rounded.Stroke, Wide));

            var reasons = string.Join(", ", part.Reasons.Select(reason => reason.Code));
            Assert.True(part.Class == PlanPartClass.Buildable, $"{tenths / 10.0}°: {reasons}");
            AssertNoAdjustedLine(rounded, $"{tenths / 10.0}°");
        }
    }

    // Previa r457 M1: the rounding and the evaluator agree. Strokes of 3 to 5 points, legs of 2 to 40 m and turns of
    // any angle to the tenth of a degree (half of them under 5°, to the hundredth: a hand-drawn straight road), with
    // radii of 3 to 15 m. The evaluator rejects with min_radius or junction_angle exactly when the rounding left a
    // kink without its arc; the ends stay and no part marked as adjusted is a line.
    [Fact]
    public void RoundedStrokes_AreRejectedExactlyWhereAKinkKeptNoArc()
    {
        var random = new Random(457);
        int[] radii = [3_000, 5_000, 8_000, 15_000];
        for (var trial = 0; trial < 2_000; trial++)
        {
            var rules = RulesWithRadius(radii[random.Next(radii.Length)]);
            var limits = LimitsOf(rules);
            var points = RandomStroke(random);
            var label = $"R {rules.Types[0].MinCurveRadiusMm}: {string.Join(" → ", points)}";

            var rounded = StraightStroke.Round(points, Wide, limits)!;

            Assert.Equal(points[0], rounded.Stroke.Points[0].Position);
            Assert.Equal(points[^1], rounded.Stroke.Points[^1].Position);
            AssertNoAdjustedLine(rounded, label);
            var part = Assert.Single(Evaluate(new RoadPlan([new RoadPlanSection(rounded.Stroke, Wide)]), rules).Parts);
            var blocking = part.Reasons.Count(reason => reason.Code is RoadPlanReasons.MinRadius or JunctionLimits.AngleReason);
            var unrounded = KinksLeftWithoutAnArc(points, rounded.Stroke, limits);

            // Beside an arc under the radius, a kink may be left as drawn because its part of the leg gives no arc (068b).
            Assert.True(unrounded == blocking || (blocking < unrounded && HasATightArc(rounded.Stroke, limits)), $"{unrounded} kinks without an arc, {blocking} blocking: {label}");
        }
    }

    private static bool HasATightArc(Stroke stroke, StraightStrokeLimits limits) => Enumerable.Range(0, stroke.Primitives.Length)
        .Any(i => !ArcRadius.IsAtLeast(
            stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm, limits.Curve.MinRadiusMm));

    // Previa r457 (decision of the main session): a kink right on a node of the network is rejected like any kink
    // pressed against a junction. As an order of a mod draws it, it is a curve of radius 0; rounded by the tool, it
    // leaves the node and its road overlaps the one there.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KinkOnANodeOfTheNetwork_IsRejected(bool rounded)
    {
        var node = new Mm2(100_000, 100_000);
        var network = new RoadTestNetwork();
        network.AddSection(new(100_000, 60_000), 0, node, 0, Wide, RoadProfileMode.FollowTerrain);
        Mm2[] points = [new(70_000, 100_000), node, new(130_000, 100_000 + 30_000)];
        var section = rounded
            ? new RoadPlanSection(StraightStroke.Round(points, Wide, StrokeLimits)!.Stroke, Wide)
            : Polyline(Wide, points);

        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(new RoadPlan([section]), new RoadTestWorld(network, TestTerrain.Flat), evaluation);

        Assert.Equal(PlanPartClass.NotBuildable, Assert.Single(evaluation.Parts).Class);
    }

    // Found by the property with 20 000 strokes: a gentle point of 1.8° (radius 8 m, sagitta 0.99 mm) between two
    // rounded kinks. The arcs move its neighbours onto the grid and it turns enough to be a kink: it is rounded too.
    [Fact]
    public void GentlePointNextToAnArc_IsMeasuredAgainstTheArc()
    {
        var rules = RulesWithRadius(8_000);
        Mm2[] points = [new(100_000, 100_000), new(107_966, 100_000), new(108_238, 108_213), new(108_282, 133_186), new(110_503, 170_139)];

        var rounded = StraightStroke.Round(points, Wide, LimitsOf(rules))!;

        var part = Assert.Single(Evaluate(new RoadPlan([new RoadPlanSection(rounded.Stroke, Wide)]), rules).Parts);
        Assert.Equal(PlanPartClass.Buildable, part.Class);
    }

    // Previa r457 m4: a rounded kink leaves the axis (CA-H039-6), so a click still in the rounded stroke kept no
    // arc. It is a kink left unrounded if it turns too much against the points it is built with, one per vertex.
    private static int KinksLeftWithoutAnArc(Mm2[] clicks, Stroke rounded, StraightStrokeLimits limits)
    {
        var built = rounded.Points.ToArray().Select(point => point.Position).ToList();
        var count = 0;
        foreach (var click in clicks[1..^1])
        {
            var at = built.IndexOf(click);
            if (at > 0 && at < built.Count - 1
                && StraightStroke.Classify(new(built[at - 1], click, built[at + 1]), Wide, limits) is StraightVertex.Kink or StraightVertex.TooSharp)
            {
                count++;
            }
        }

        return count;
    }

    // Previa r457 m5: a gentle turn needs no arc only while each leg holds half of what the arc of the minimum
    // radius would reach, R·tan(θ/2). Turning (24 990; 1 000), tan(θ/2) = 1/50 and the reach is 60 mm at 3 m: a
    // leg of 120 mm is the threshold, one of 119 mm leaves a kink without room for its arc, rejected.
    [Theory]
    [InlineData(120, PlanPartClass.Buildable)]
    [InlineData(119, PlanPartClass.NotBuildable)]
    public void GentleKink_NeedsHalfALegForWhatItsArcReaches(int legMm, PlanPartClass expected)
    {
        Mm2[] points = [new(100_000 - legMm, 100_000), new(100_000, 100_000), new(124_990, 101_000)];

        var vertex = StraightStroke.Classify(new(points[0], points[1], points[2]), Wide, StrokeLimits);
        var part = Single(new RoadPlanSection(StraightStroke.Round(points, Wide, StrokeLimits)!.Stroke, Wide));

        Assert.Equal(expected == PlanPartClass.Buildable ? StraightVertex.Gentle : StraightVertex.Kink, vertex);
        Assert.Equal(expected, part.Class);
        Assert.All(part.Reasons, reason => Assert.Equal(RoadPlanReasons.MinRadius, reason.Code));
    }

    // Previa r457 m5: legs of 200 mm turning 1° each make a curve of 11.5 m, under a minimum radius of 15 m, though
    // every turn alone is under the tolerance (1.3° at 15 m). The small turns add up, so they are rejected.
    [Fact]
    public void ChainOfGentleKinks_TighterThanTheMinimumRadius_IsRejected()
    {
        var rules = RulesWithRadius(15_000);
        var points = new List<Mm2> { new(100_000, 100_000) };
        for (var leg = 1; leg <= 20; leg++)
        {
            var radians = (leg - 1) * Math.PI / 180;
            var last = points[^1];
            points.Add(new(last.X + (int)Math.Round(200 * Math.Cos(radians)), last.Z + (int)Math.Round(200 * Math.Sin(radians))));
        }

        var rounded = StraightStroke.Round([.. points], Wide, LimitsOf(rules))!;

        var part = Assert.Single(Evaluate(new RoadPlan([new RoadPlanSection(rounded.Stroke, Wide)]), rules).Parts);
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
    }

    private static void AssertNoAdjustedLine(FittedStroke rounded, string label)
    {
        for (var i = 0; i < rounded.Stroke.Primitives.Length; i++)
        {
            Assert.False(rounded.IsAdjusted(i) && rounded.Stroke.Primitives[i].SagittaMm == 0, $"Part {i} is a line marked as adjusted: {label}");
        }
    }

    // Strokes of 3 points turn any way; longer ones keep their heading within a right angle of the first, so that
    // they never cross themselves (a crossing is a junction of its own, with its own angle).
    private static Mm2[] RandomStroke(Random random)
    {
        var count = random.Next(3, 6);
        var points = new List<Mm2> { new(100_000, 100_000) };
        var heading = 0.0;
        while (points.Count < count)
        {
            var turn = random.Next(2) == 0 ? random.Next(-500, 501) / 100.0 : random.Next(-1_800, 1_801) / 10.0;
            if (points.Count > 1 && count > 3)
            {
                turn = Math.Clamp(heading + turn, -89.9, 89.9) - heading;
            }

            heading = points.Count > 1 ? heading + turn : 0;
            var radians = heading * Math.PI / 180;
            var leg = random.Next(2_000, 40_001);
            var last = points[^1];
            points.Add(new(last.X + (int)Math.Round(leg * Math.Cos(radians)), last.Z + (int)Math.Round(leg * Math.Sin(radians))));
        }

        return [.. points];
    }

    private static RoadPlanRules RulesWithRadius(int radiusMm)
    {
        var rules = RoadRulesOfData.Rules;

        return new(
            rules.MaxRoadWidthMm, rules.JunctionShape, rules.JunctionLimits, rules.Elevation,
            [.. rules.Types.Select(type => type with { MinCurveRadiusMm = radiusMm })], rules.SurfaceWorkPerM2);
    }

    private static StraightStrokeLimits LimitsOf(RoadPlanRules rules) => new(
        new CurveLimits(rules.Types[0].MinCurveRadiusMm, rules.JunctionShape.ToleranceMm), rules.JunctionLimits);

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
        Assert.All(part.Reasons, reason => Assert.Equal(JunctionLimits.OverlapReason, reason.Code));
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

    private static PlanEvaluation Evaluate(RoadPlan plan, RoadPlanRules? rules = null)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(rules ?? RoadRulesOfData.Rules).Evaluate(
            plan, new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat), evaluation);

        return evaluation;
    }
}
