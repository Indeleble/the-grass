using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 068d: the node between an arc and a line of a few millimetres, which the grid turns more than
// a gentle turn, is a node of a curve all the same, and no junction whose platform overlaps.
public sealed class MillimetreLineBetweenCurvesTests
{
    private const int Trials = 4_000;

    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;

    // Its arcs have the whole radius, with a line of 11 mm between them.
    private static readonly Mm2[] Smallest =
        [new(80_000, 100_000), new(100_000, 100_000), new(101_275, 102_208), new(101_275, 122_208)];

    private static int WidthMm => Rules.Types[0].MinWidthMm;

    private static int MinRadiusMm => Rules.Types[0].MinCurveRadiusMm;

    // CA-H068d-1.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MillimetreLineBetweenTwoCurves_IsBuilt(bool reversed)
    {
        var plan = PlanOf(SplitOf(reversed ? [.. Smallest.Reverse()] : Smallest));
        var game = new CurveNodeGame();

        Assert.Empty(ReasonsOf(plan));
        Assert.True(game.Build(plan).Applied);
    }

    // CA-H068d-2: any two turns, any heading, and a line of 1 to 40 mm between the arcs.
    [Fact]
    public void MillimetreLinesBetweenTwoCurves_AreNeverRejected()
    {
        var random = new Random(684);
        var rejected = new List<string>();
        for (var trial = 0; trial < Trials; trial++)
        {
            var points = RandomStroke(random);
            var reasons = ReasonsOf(PlanOf(SplitOf(points)));
            if (reasons.Length > 0)
            {
                rejected.Add($"{string.Join(" → ", points)}: {string.Join(", ", reasons)}");
            }
        }

        Assert.True(rejected.Count == 0, $"{rejected.Count} of {Trials}:\n{string.Join("\n", rejected.Take(10))}");
    }

    // CA-H068d-3.
    [Fact]
    public void PiecesWithAMillimetreLineBetweenTwoCurves_HaveSimpleContours()
    {
        RoadPlanPiecesTests.AssertContoursSimple(RoadPlanPiecesTests.Of(PlanOf(SplitOf(Smallest))));
        var random = new Random(685);
        for (var trial = 0; trial < 300; trial++)
        {
            RoadPlanPiecesTests.AssertContoursSimple(RoadPlanPiecesTests.Of(PlanOf(SplitOf(RandomStroke(random)))));
        }
    }

    // CA-H068d-4: another road that bends to a metre from the last leg, less than their width, with no node in common.
    [Fact]
    public void RoadBesideTheCurves_StillOverlaps()
    {
        var beside = new Stroke([new(new(105_000, 104_000)), new(new(105_000, 116_000))], [new(-2_725)]);

        Assert.Contains(RoadPlanReasons.Overlap, ReasonsOf(PlanOf([.. SplitOf(Smallest), beside])));
    }

    // CA-H068d-4: the stroke comes back a metre away from its first leg and goes on beside it.
    [Fact]
    public void StrokeThatComesBackBesideItself_StillOverlaps()
    {
        Mm2[] points =
            [.. Smallest[..3], new(101_275, 112_000), new(94_000, 112_000), new(94_000, 101_000), new(84_000, 101_000), new(84_000, 112_000)];

        Assert.Contains(RoadPlanReasons.Overlap, ReasonsOf(PlanOf(SplitOf(points))));
    }

    // CA-H068d-5: 10° between a line and an arc of the radius, far over what the grid turns either of them.
    [Theory]
    [InlineData(20_000, false)]
    [InlineData(500, false)]
    [InlineData(11, true)]
    public void CornerBetweenALineAndAnArc_IsANodeOfACurveOnlyWithinTheRounding(int lineMm, bool isCurveNode)
    {
        var node = new Mm2(100_000, 100_000);
        var turn = 10 * Math.PI / 180;
        var before = new Mm2(node.X - (int)Math.Round(lineMm * Math.Cos(turn)), node.Z - (int)Math.Round(lineMm * Math.Sin(turn)));
        var line = Line(before, node);

        // It leaves to the east and turns right to the south.
        var arc = new Stroke([new(node), new(new(103_000, 103_000))], [new(879)]);

        Assert.Equal(isCurveNode, IsCurveNode(PlanOf(line, arc), node));
    }

    private static bool IsCurveNode(RoadPlan plan, Mm2 position)
    {
        var game = new CurveNodeGame();
        var graph = new RoadPlanGraph(plan, game.Network, Rules);
        var set = new PlanJunctionSet(game.Network, Rules, graph.Stops, graph.Edges);

        return set.IsCurveNode(set.Nodes.Single(node => node.Position == position));
    }

    // Two kinks of 20° to 80° whose arcs of the minimum radius leave a line that long on the leg they share, which is no
    // shorter than the spacing the tool keeps between its clicks.
    private static Mm2[] RandomStroke(Random random)
    {
        while (true)
        {
            var (first, second) = (TurnOf(random), TurnOf(random));
            var reach = MinRadiusMm * (Math.Tan(Math.Abs(first) / 2) + Math.Tan(Math.Abs(second) / 2));
            var leg = reach + 1 + (39 * random.NextDouble());
            if (leg < Rules.MinNodeSpacingMm)
            {
                continue;
            }

            var heading = random.NextDouble() * 2 * Math.PI;
            var kink = new Mm2(100_000, 100_000);
            var next = Towards(kink, heading + first, leg);

            return [Towards(kink, heading, -20_000), kink, next, Towards(next, heading + first + second, 20_000)];
        }
    }

    // Both ways alike; the ends, 20 m long, do not meet.
    private static double TurnOf(Random random) =>
        (random.Next(2) == 0 ? 1 : -1) * (20 + (60 * random.NextDouble())) * Math.PI / 180;

    private static Mm2 Towards(Mm2 from, double heading, double distanceMm) => new(
        from.X + (int)Math.Round(distanceMm * Math.Cos(heading)), from.Z + (int)Math.Round(distanceMm * Math.Sin(heading)));

    private static Stroke Line(Mm2 from, Mm2 to) => new([new(from), new(to)], [default]);

    private static Stroke[] SplitOf(Mm2[] points) =>
    [
        .. StrokeNodes.Split(
            StraightStroke.Round(points, WidthMm, TightKinksTests.Limits)!.Stroke,
            new(Rules.MinNodeSpacingMm, WidthMm, TightKinksTests.Limits)),
    ];

    private static RoadPlan PlanOf(params Stroke[] sections) =>
        new([.. sections.Select(section => new RoadPlanSection(section, WidthMm))]);

    private static string[] ReasonsOf(RoadPlan plan) =>
        [.. new CurveNodeGame().Preview(plan).Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code)];
}
