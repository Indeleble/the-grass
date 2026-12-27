using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 068b: the arcs of two kinks in a row that have no room on the leg they share go under the
// minimum radius, as much as it takes, and the plan can be built; only then (rule 11 of the tool; roads rule 2).
public sealed class TightKinksTests
{
    // The minimum of min_node_spacing_m in limits.schema.json.
    private const int LeastNodeSpacingMm = 500;

    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;

    private static int MinRadiusMm => Rules.Types[0].MinCurveRadiusMm;

    private static int WidthMm => Rules.Types[0].MinWidthMm;

    internal static StraightStrokeLimits Limits => ((IRoadRulesReader)Rules).StrokeLimitsOf(0);

    private static StrokeNodeLimits NodeLimits => new(Rules.MinNodeSpacingMm, WidthMm, Limits);

    // The smallest case of the story, the same turning twice the same way, and three kinks in a row.
    internal static Mm2[] Smallest => [new(100_000, 100_000), new(120_000, 100_000), new(106_000, 110_000), new(126_000, 110_000)];

    private static Mm2[] SameWay => [new(80_000, 100_000), new(100_000, 100_000), new(100_000, 104_000), new(80_000, 104_000)];

    private static Mm2[] ThreeInARow =>
        [new(80_000, 100_000), new(100_000, 100_000), new(100_000, 104_000), new(105_000, 104_000), new(105_000, 130_000)];

    // Its first two kinks are 4 m apart, and it closes at a corner.
    private static Mm2[] Ring =>
        [new(100_000, 100_000), new(120_000, 100_000), new(120_000, 104_000), new(100_000, 120_000), new(100_000, 100_000)];

    private static Mm2[] CaseOf(string name) => name switch
    {
        "smallest" => Smallest,
        "same way" => SameWay,
        "same way, uneven" => [new(80_000, 100_000), new(100_000, 100_000), new(101_000, 104_000), new(80_000, 110_000)],
        "three in a row" => ThreeInARow,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    // CA-H068b-2 and 3.
    [Theory]
    [InlineData("smallest", false)]
    [InlineData("smallest", true)]
    [InlineData("same way", false)]
    [InlineData("same way", true)]
    [InlineData("same way, uneven", false)]
    [InlineData("same way, uneven", true)]
    [InlineData("three in a row", false)]
    [InlineData("three in a row", true)]
    public void KinksWithoutRoomForTheirArcs_AreBuilt(string name, bool reversed)
    {
        var points = CaseOf(name);
        var plan = SplitPlan(Rounded(reversed ? [.. points.Reverse()] : points));
        var game = new CurveNodeGame();

        Assert.Contains(plan.Sections, section => HasATightArc(section.Stroke));
        AssertWithoutReasons(game.Preview(plan));
        Assert.True(game.Build(plan).Applied);
    }

    // The whole stroke in one section, and its sections drawn either way and in any order, say the same.
    [Theory]
    [InlineData("smallest")]
    [InlineData("same way")]
    [InlineData("three in a row")]
    public void KinksWithoutRoomForTheirArcs_AreBuiltHoweverThePlanIsWritten(string name)
    {
        var stroke = Rounded(CaseOf(name));
        var sections = StrokeNodes.Split(stroke, NodeLimits);

        AssertWithoutReasons(Evaluate(PlanOf(stroke)));
        AssertWithoutReasons(Evaluate(PlanOf([.. sections.Reverse()])));
        AssertWithoutReasons(Evaluate(PlanOf([.. sections.Select((section, i) => i % 2 == 0 ? Reversed(section) : section)])));
    }

    // CA-H068b-4: no lower bound: from a leg with no arc in millimetres to one just too short. The turns are given in
    // degrees, positive to the right, and the leg in millimetres.
    [Theory]
    [InlineData(90, -90, 1)]
    [InlineData(90, 90, 1)]
    [InlineData(90, -90, 3)]
    [InlineData(5, 120, 20)]
    [InlineData(120, -5, 200)]
    [InlineData(90, -90, 2_000)]
    [InlineData(60, 60, 2_000)]
    [InlineData(120, -5, 2_000)]
    [InlineData(120, -120, 2_000)]
    [InlineData(4, 140, 5_000)]
    [InlineData(4, -140, 5_000)]
    [InlineData(90, 90, 100)]
    public void NoLegIsTooShort(int firstDegrees, int secondDegrees, int legMm)
    {
        var points = Turning(new(100_000, 100_000), [firstDegrees, secondDegrees], [20_000, legMm, 20_000]);
        var stroke = Rounded(points);

        AssertNoMinRadius(PlanOf(stroke), $"{firstDegrees}°, {secondDegrees}°, {legMm} mm");
        AssertNoMinRadius(SplitPlan(stroke), $"{firstDegrees}°, {secondDegrees}°, {legMm} mm, split");

        // The tool keeps its clicks as far apart as two nodes. Closer ones only come in an order written by hand, and a
        // node may then be too close to its curve: a reason of its own, which the exception does not take away.
        if (legMm >= Rules.MinNodeSpacingMm)
        {
            AssertWithoutReasons(Evaluate(SplitPlan(stroke)));
        }
    }

    // With the nodes as close as the schema of the limits lets them be, a leg that short gives no reason of any other kind,
    // but for a slight turn beside a sharp one: up to 1.95 m it may give overlap (story 068b, «Límites conocidos»).
    [Theory]
    [InlineData(90, -90)]
    [InlineData(60, 60)]
    [InlineData(60, -60)]
    [InlineData(120, -5)]
    [InlineData(120, -120)]
    [InlineData(4, -140)]
    [InlineData(30, 30)]
    public void LegAsShortAsTheDataAllow_IsBuilt(int firstDegrees, int secondDegrees)
    {
        var rules = new RoadPlanRules(
            Rules.MaxRoadWidthMm, Rules.JunctionShape, Rules.JunctionLimits with { MinNodeSpacingMm = LeastNodeSpacingMm },
            Rules.Elevation, Rules.Types, Rules.SurfaceWorkPerM2);
        var stroke = Rounded(Turning(new(100_000, 100_000), [firstDegrees, secondDegrees], [20_000, LeastNodeSpacingMm, 20_000]));
        var plan = PlanOf([.. StrokeNodes.Split(stroke, NodeLimits with { MinNodeSpacingMm = LeastNodeSpacingMm })]);

        AssertWithoutReasons(new CurveNodeGame(rules: rules).Preview(plan));
    }

    // CA-H068b-2 and 3: the ring the magnet closes, whichever of its sections comes first and whichever way it is walked.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RingWithTwoKinksWithoutRoom_IsBuiltWhereverItStarts(bool reversed)
    {
        var stroke = Rounded(reversed ? [.. Ring.Reverse()] : Ring);
        Stroke[] sections = [.. StrokeNodes.Split(stroke, NodeLimits)];

        AssertNoMinRadius(PlanOf(stroke), "whole");
        for (var first = 0; first < sections.Length; first++)
        {
            AssertWithoutReasons(Evaluate(PlanOf([.. sections[first..], .. sections[..first]])));
            AssertWithoutReasons(Evaluate(PlanOf(
                [.. sections[first..].Concat(sections[..first]).Select((section, i) => i % 2 == 0 ? Reversed(section) : section)])));
        }

        Assert.True(new CurveNodeGame().Build(PlanOf(sections)).Applied);
    }

    // CA-H068b-5: where a ring closes is no kink of the row: an arc with no room before it is on its own.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RingWithAKinkWithoutRoomBeforeItsClosingCorner_IsStillRejectedWhereverItStarts(bool reversed)
    {
        // The arc turns right 2 m after the corner where the ring closes.
        var stroke = new Stroke(
            [
                new(new(100_000, 100_000)), new(new(100_500, 100_000)), new(new(102_000, 101_500)), new(new(102_000, 130_000)),
                new(new(80_000, 130_000)), new(new(100_000, 100_000)),
            ],
            [default, new(439), default, default, default]);
        Stroke[] sections = [Part(stroke, 0, 3), Part(stroke, 3, 4), Part(stroke, 4, 5)];
        for (var first = 0; first < sections.Length; first++)
        {
            Stroke[] turned = [.. sections[first..], .. sections[..first]];

            AssertRejected(PlanOf(reversed ? [.. turned.Reverse().Select(Reversed)] : turned));
        }
    }

    // CA-H068b-5 and CU-05: the corner where another section starts has no arc to share the leg with.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ArcUnderTheRadiusBesideACornerBetweenSections_IsStillRejected(bool reversed)
    {
        var bent = new Stroke(
            [new(new(80_000, 100_000)), new(new(97_500, 100_000)), new(new(100_000, 102_500)), new(new(100_000, 105_000))],
            [default, new(732), default]);
        var straight = new Stroke([new(new(100_000, 105_000)), new(new(120_000, 105_000))], [default]);

        AssertRejected(reversed ? PlanOf(Reversed(straight), Reversed(bent)) : PlanOf(bent, straight));
    }

    // CA-H068b-4, written by hand: the arc of the second kink takes the whole leg and reaches the vertex of the first, left
    // as drawn, with no tangent there. In one section and in two.
    [Fact]
    public void ArcThatReachesAKinkLeftAsDrawn_IsBuilt()
    {
        // 20° at (100; 100), then a leg of 40 mm and a right turn, whose arc starts at the vertex.
        var kink = new Mm2(100_000, 100_000);
        var stroke = new Stroke(
            [new(new(80_000, 107_279)), new(kink), new(new(100_040, 100_040)), new(new(100_040, 120_000))], [default, new(12), default]);
        var split = new[] { Part(stroke, 0, 1), Part(stroke, 1, 3) };

        AssertNoMinRadius(PlanOf(stroke), "whole");
        AssertNoMinRadius(PlanOf(split), "split");
    }

    // CA-H068b-5: a kink alone with a short side, and one with no room on a side it does not share.
    [Theory]
    [InlineData(20_000, 0, 2_000, 0)]
    [InlineData(2_000, 0, 20_000, 0)]
    [InlineData(2_000, 4_000, 20_000, -90)]
    [InlineData(20_000, 4_000, 2_000, 90)]
    [InlineData(2_000, 20_000, 20_000, -90)]
    public void KinkWithoutRoomOnASideItDoesNotShare_IsStillRejected(int firstLegMm, int sharedMm, int lastLegMm, int secondDegrees)
    {
        // A right turn, and a second kink if there is a leg between them.
        int[] degrees = sharedMm == 0 ? [90] : [90, secondDegrees];
        int[] legs = sharedMm == 0 ? [firstLegMm, lastLegMm] : [firstLegMm, sharedMm, lastLegMm];
        var stroke = Rounded(Turning(new(100_000, 100_000), degrees, legs));

        AssertRejected(PlanOf(stroke));
        AssertRejected(SplitPlan(stroke));
    }

    // CA-H068b-5: an arc under the radius written by hand, alone: whole, cut in halves by a node as StrokeNodes cuts it, and
    // one whose neighbour of the radius has room for both.
    [Theory]
    [InlineData(2_500)]
    [InlineData(1_000)]
    [InlineData(300)]
    public void ArcUnderTheRadiusOnItsOwn_IsStillRejected(int radiusMm)
    {
        var stroke = LooseArc(radiusMm);

        AssertRejected(PlanOf(stroke));
        AssertRejected(SplitPlan(stroke));
        var halves = ArcSampling.Halve(stroke.Points[1].Position, stroke.Points[2].Position, stroke.Primitives[1].SagittaMm, MinRadiusMm);
        AssertRejected(PlanOf(
            new Stroke([stroke.Points[0], stroke.Points[1], new(halves.Middle)], [default, halves.First]),
            new Stroke([new(halves.Middle), stroke.Points[2], stroke.Points[3]], [halves.Second, default])));
    }

    // Any radius from 100 mm to 2.5 m (closer to the minimum, the halves of a slight arc round to it), any turn from 10° to
    // 145° and any heading, whole and with a node in its middle.
    [Fact]
    public void ArcsUnderTheRadiusOnTheirOwn_AreAlwaysRejected()
    {
        const int LeastSagittaOfAHalfMm = 5;
        var random = new Random(688);
        for (var trial = 0; trial < 3_000; trial++)
        {
            var (radius, turn) = (random.Next(100, 2_500), 10 + (135 * random.NextDouble()));
            var kink = Turning(new(100_000, 100_000), [turn], [40_000, 40_000], random.NextDouble() * 360);
            var arc = Fillet.Within(new(kink[0], kink[1], kink[2]), (long)(radius * Math.Tan(turn * Math.PI / 360)));
            if (arc is not { } alone || ArcRadius.IsAtLeast(alone.Start, alone.Arc.End, alone.Arc.Primitive.SagittaMm, MinRadiusMm))
            {
                continue;
            }

            var halves = ArcSampling.Halve(alone.Start, alone.Arc.End, alone.Arc.Primitive.SagittaMm, MinRadiusMm);
            var label = $"{trial}: {radius} mm, {turn:0.0}°";
            Assert.True(MinRadiusOf(PlanOf(new Stroke(
                [new(kink[0]), new(alone.Start), new(alone.Arc.End), new(kink[2])], [default, alone.Arc.Primitive, default]))) > 0, label);
            if (Math.Min(Math.Abs(halves.First.SagittaMm), Math.Abs(halves.Second.SagittaMm)) >= LeastSagittaOfAHalfMm)
            {
                Assert.True(MinRadiusOf(PlanOf(
                    new Stroke([new(kink[0]), new(alone.Start), new(halves.Middle)], [default, halves.First]),
                    new Stroke([new(halves.Middle), new(alone.Arc.End), new(kink[2])], [halves.Second, default]))) > 0, label + " halved");
            }
        }
    }

    [Fact]
    public void ArcTighterThanTheLegAsksFor_IsStillRejected()
    {
        // Two right turns 4 m apart, with room for 2 m each: one of 1 m and one of 3 m are not what the rule gives.
        var stroke = new Stroke(
            [
                new(new(80_000, 100_000)), new(new(99_000, 100_000)), new(new(100_000, 101_000)), new(new(103_000, 104_000)),
                new(new(120_000, 104_000)),
            ],
            [default, new(293), new(-879), default]);

        AssertRejected(PlanOf(stroke));
    }

    // Edit goes on as it was: moving a node next to a tight curve does not get the exception.
    [Fact]
    public void MovingANodeOfATightCurve_IsStillRejected()
    {
        var plan = SplitPlan(Rounded(Smallest));
        var game = new CurveNodeGame();
        Assert.True(game.Build(plan).Applied);
        game.FinishAll();
        var arc = plan.Sections.First(section => HasATightArc(section.Stroke)).Stroke;
        var node = arc.Points[0].Position;

        Assert.False(game.Move(game.NodeAt(node), new(node.X, node.Z - 50)).Applied);
    }

    // CA-H068b-4 and 5 over the class: kinks of any turn a junction allows, with legs from 1 mm to 15 m between them and
    // long ends, are never rejected for the radius; whole, split and split the other way round.
    [Fact]
    public void KinksInARowWithLongEnds_AreNeverRejectedForTheRadius()
    {
        var random = new Random(68);
        for (var trial = 0; trial < 20_000; trial++)
        {
            var (points, label) = RandomRow(random, trial);
            var stroke = Rounded(points);

            AssertNoMinRadius(PlanOf(stroke), label);
            AssertNoMinRadius(SplitPlan(stroke), label + " split");
            AssertNoMinRadius(SplitPlan(Reversed(stroke)), label + " reversed");
        }
    }

    // The same rows with an end too short for the arc of its kink: rejected.
    [Fact]
    public void KinksInARowWithAShortEnd_AreRejectedForTheRadius()
    {
        var random = new Random(685);
        for (var trial = 0; trial < 5_000; trial++)
        {
            var (points, label) = RandomRow(random, trial);
            var turn = TurnAt(points, 1);
            var needed = MinRadiusMm * Math.Tan(turn / 2);

            // Between a tenth and nine tenths of what the arc needs, where the kink is far from a gentle turn.
            if (needed < 300)
            {
                continue;
            }

            var end = needed * (0.1 + (0.8 * random.NextDouble())) / Math.Sqrt(RoadPlanTopology.SquaredDistance(points[0], points[1]));
            points[0] = new(
                points[1].X + (int)Math.Round((points[0].X - points[1].X) * end), points[1].Z + (int)Math.Round((points[0].Z - points[1].Z) * end));
            var stroke = Rounded(points);

            // The arc of the next kink, with all its radius, may start a few millimetres from this one: a point that near an
            // arc is taken as aligned (what story 084 leaves to the rule of the aligned point).
            var next = stroke.Points.ToArray().Select(point => point.Position).SkipWhile(point => point != points[1]).ElementAtOrDefault(1);
            if (RoadPlanTopology.SquaredDistance(next, points[1]) < 100)
            {
                continue;
            }

            Assert.True(MinRadiusOf(PlanOf(stroke)) > 0, label);
            Assert.True(MinRadiusOf(SplitPlan(stroke)) > 0, label + " split");
        }
    }

    // CA-H068b-6: of the smallest case, and of arcs under half the width of the road.
    [Theory]
    [InlineData(1_500)]
    [InlineData(4_000)]
    public void PiecesOfTightKinks_HaveSimpleContours(int widthMm)
    {
        foreach (var name in new[] { "smallest", "same way", "three in a row" })
        {
            AssertSimple(CaseOf(name), widthMm);
        }

        var random = new Random(686);
        for (var trial = 0; trial < 300; trial++)
        {
            AssertSimple(RandomRow(random, trial).Points, widthMm);
        }
    }

    private static void AssertSimple(Mm2[] points, int widthMm)
    {
        var stroke = StraightStroke.Round(points, widthMm, Limits)!.Stroke;
        var split = StrokeNodes.Split(stroke, NodeLimits with { WidthMm = widthMm });

        RoadPlanPiecesTests.AssertContoursSimple(RoadPlanPiecesTests.Of(new([new RoadPlanSection(stroke, widthMm)])));
        RoadPlanPiecesTests.AssertContoursSimple(RoadPlanPiecesTests.Of(
            new([.. split.Select(section => new RoadPlanSection(section, widthMm))])));
    }

    // Two to four kinks of 3.5° to 145°, half of them under 15°. On legs of a few millimetres the grid turns them: a row is
    // only one whose clicks are all still kinks to round.
    internal static (Mm2[] Points, string Label) RandomRow(Random random, int trial)
    {
        while (true)
        {
            var count = random.Next(2, 5);
            var degrees = Enumerable.Range(0, count)
                .Select(_ => (random.Next(2) == 0 ? 1 : -1) * (random.Next(2) == 0 ? 3.5 + (11.5 * random.NextDouble()) : 15 + (130 * random.NextDouble())))
                .ToArray();
            double[] legs = [40_000, .. Enumerable.Range(1, count - 1).Select(_ => Math.Exp(random.NextDouble() * Math.Log(15_000))), 40_000];
            var points = Turning(new(100_000, 100_000), degrees, legs, random.NextDouble() * 360);
            if (Enumerable.Range(1, count).All(i => IsAKinkToRound(new(points[i - 1], points[i], points[i + 1]))))
            {
                return (points, $"{trial}: {string.Join(" → ", points)}");
            }
        }
    }

    private static bool IsAKinkToRound(StraightCorner corner) => corner.Before != corner.At && corner.At != corner.After
        && StraightStroke.Classify(corner, WidthMm, Limits) == StraightVertex.Kink && !StraightStroke.IsGentleTurn(corner, Limits.Curve);

    private static double TurnAt(Mm2[] points, int i)
    {
        var (before, after) = (
            Math.Atan2(points[i].Z - points[i - 1].Z, points[i].X - points[i - 1].X),
            Math.Atan2(points[i + 1].Z - points[i].Z, points[i + 1].X - points[i].X));

        return Math.Abs(Math.IEEERemainder(after - before, 2 * Math.PI));
    }

    // From the first leg on, with the first kink at that point.
    private static Mm2[] Turning(Mm2 kink, int[] degrees, int[] legsMm) =>
        Turning(kink, [.. degrees.Select(turn => (double)turn)], [.. legsMm.Select(leg => (double)leg)], 0);

    private static Mm2[] Turning(Mm2 kink, double[] degrees, double[] legsMm, double headingDegrees)
    {
        var heading = headingDegrees * Math.PI / 180;
        var points = new List<Mm2> { Towards(kink, heading, -legsMm[0]), kink };
        for (var i = 0; i < degrees.Length; i++)
        {
            heading += degrees[i] * Math.PI / 180;
            points.Add(Towards(points[^1], heading, legsMm[i + 1]));
        }

        return [.. points];
    }

    private static Mm2 Towards(Mm2 from, double heading, double distanceMm) => new(
        from.X + (int)Math.Round(distanceMm * Math.Cos(heading)), from.Z + (int)Math.Round(distanceMm * Math.Sin(heading)));

    // East, a right turn of that radius to the south and on to the south.
    private static Stroke LooseArc(int radiusMm) => new(
        [
            new(new(80_000, 100_000)), new(new(100_000, 100_000)), new(new(100_000 + radiusMm, 100_000 + radiusMm)),
            new(new(100_000 + radiusMm, 130_000)),
        ],
        [default, new((int)Math.Round(radiusMm * (1 - Math.Sqrt(0.5)))), default]);

    private static Stroke Part(Stroke stroke, int from, int to) =>
        new([.. stroke.Points.ToArray()[from..(to + 1)]], [.. stroke.Primitives.ToArray()[from..to]]);

    private static Stroke Reversed(Stroke stroke) => new(
        [.. stroke.Points.ToArray().Reverse()],
        [.. stroke.Primitives.ToArray().Reverse().Select(primitive => new Primitive(-primitive.SagittaMm))]);

    private static Stroke Rounded(Mm2[] points) => StraightStroke.Round(points, WidthMm, Limits)!.Stroke;

    private static RoadPlan PlanOf(params Stroke[] sections) =>
        new([.. sections.Select(section => new RoadPlanSection(section, WidthMm))]);

    private static RoadPlan SplitPlan(Stroke stroke) => PlanOf([.. StrokeNodes.Split(stroke, NodeLimits)]);

    private static bool HasATightArc(Stroke stroke) => Enumerable.Range(0, stroke.Primitives.Length).Any(i => !ArcRadius.IsAtLeast(
        stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm, MinRadiusMm));

    private static PlanEvaluation Evaluate(RoadPlan plan) => new CurveNodeGame().Preview(plan);

    private static void AssertWithoutReasons(PlanEvaluation evaluation)
    {
        Assert.Empty(evaluation.Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code));
        Assert.All(evaluation.Parts, part => Assert.Equal(PlanPartClass.Buildable, part.Class));
    }

    private static void AssertNoMinRadius(RoadPlan plan, string label) => Assert.True(MinRadiusOf(plan) == 0, label);

    private static int MinRadiusOf(RoadPlan plan)
    {
        var used = RoadPlanLimits.Clamped(plan, Rules);

        return Enumerable.Range(0, plan.Sections.Length)
            .Sum(i => RoadPlanLimits.ReasonsOf(plan, used, i, Rules).Count(reason => reason.Reason.Code == RoadPlanReasons.MinRadius));
    }

    private static void AssertRejected(RoadPlan plan) => Assert.Contains(
        RoadPlanReasons.MinRadius, Evaluate(plan).Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code));
}
