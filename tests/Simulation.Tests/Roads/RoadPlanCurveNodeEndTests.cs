using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 079, CA-H079-7b: where a section of the plan goes on smoothly from another is a node of
// the plan, not the end of a stroke. It is never moved onto a road it touches, and the ends that reach for it go to it.
// The plans are written by hand; north is −Z.
public sealed class RoadPlanCurveNodeEndTests
{
    private static readonly Mm2 P = new(100_000, 100_000);

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    private static int Spacing => Rules.MinNodeSpacingMm;

    private static int Path => Rules.Types[0].MinWidthMm;

    // The trace comes from the south, and turns a quarter towards the west from P on, with the minimum radius.
    private static readonly RoadPlanSection Before = Line(new(P.X, P.Z + 15_000), P);

    private static readonly RoadPlanSection Curve = new(
        new Stroke([new(P), new(new Mm2(P.X - 3_000, P.Z - 3_000))], [new Primitive(-878)]), Path);

    private static readonly RoadPlanSection After = Line(new(P.X - 3_000, P.Z - 3_000), new(P.X - 15_000, P.Z - 3_000));

    // (a): a node of a curve 1 mm under the spacing from a built one, on the surface of its road.
    [Fact]
    public void NodeOfACurveBesideABuiltNodeWhoseRoadItTouches_IsNodeSpacing_AndTheNetworkDoesNotChange()
    {
        var built = new Mm2(P.X + Spacing - 1, P.Z);
        var game = GameWith(Line(built, new(P.X - 12_000, P.Z - 4_000)));
        Assert.True(DistanceTo(game, P) < Path / 2);
        var before = game.StateHash();
        RoadPlan plan = new([Before, Curve, After]);

        Assert.Contains(RoadPlanReasons.NodeSpacing, CodesOf(game.Preview(plan)));
        Assert.False(game.Build(plan).Applied);
        Assert.Equal(before, game.StateHash());
    }

    // (b): a curve that passes 1 m from a built road overlaps it, and makes no T at its node.
    [Fact]
    public void CurveThatPassesBesideABuiltRoad_OverlapsIt()
    {
        // The arc turns 60° and its ends are 0.4 m further from the road than its middle.
        var sagitta = 402;
        var (start, end) = (new Mm2(P.X - 1_500, P.Z), new Mm2(P.X + 1_500, P.Z));
        var game = GameWith(Line(new(P.X - 20_000, P.Z - sagitta - 1_000), new(P.X + 20_000, P.Z - sagitta - 1_000)));
        RoadPlan plan = new([
            Line(new(start.X - 8_660, start.Z + 5_000), start),
            new(new Stroke([new(start), new(end)], [new Primitive(sagitta)]), Path),
            Line(end, new(end.X + 8_660, end.Z + 5_000))]);

        var topology = RoadPlanTopology.Resolve(plan, game.Network, Rules);

        Assert.All(topology.SelectMany(section => section.Stops), stop => Assert.Equal(RoadStopKind.NewNode, stop.Kind));
        Assert.Contains(RoadPlanReasons.Overlap, CodesOf(game.Preview(plan)));
    }

    // (c): exactly on the axis of a road, it is the crossing of the two.
    [Fact]
    public void NodeOfACurveOnTheAxisOfABuiltRoad_IsTheirCrossing()
    {
        var game = GameWith(Line(new(P.X - 10_000, P.Z), new(P.X + 10_000, P.Z)));
        RoadPlan plan = new([Before, Curve, After]);

        AssertBuildable(game.Preview(plan));
        Assert.True(game.Build(plan).Applied);
        Assert.Equal(4, game.BranchesAt(P));
    }

    [Fact]
    public void NodeOfACurveOnTheAxisOfABuiltRoad_AtTheSpacingFromItsNode_IsOnThatRoad()
    {
        var game = GameWith(Line(new(P.X - 10_000, P.Z), new(P.X + Spacing, P.Z)));
        RoadPlan plan = new([Before, Curve, After]);

        var topology = RoadPlanTopology.Resolve(plan, game.Network, Rules);

        Assert.Equal((RoadStopKind.OnSection, P), (topology[0].Stops[^1].Kind, topology[0].Stops[^1].Position));
        Assert.DoesNotContain(RoadPlanReasons.NodeSpacing, CodesOf(game.Preview(plan)));
    }

    [Fact]
    public void NodeOfACurveOnTheAxisOfABuiltRoad_UnderTheSpacingFromItsNode_IsNodeSpacing()
    {
        var game = GameWith(Line(new(P.X - 10_000, P.Z), new(P.X + Spacing - 1, P.Z)));
        RoadPlan plan = new([Before, Curve, After]);

        var topology = RoadPlanTopology.Resolve(plan, game.Network, Rules);

        Assert.Equal((RoadStopKind.NewNode, P), (topology[0].Stops[^1].Kind, topology[0].Stops[^1].Position));
        Assert.Contains(RoadPlanReasons.NodeSpacing, CodesOf(game.Preview(plan)));
    }

    // (d) and (d2): the free end of a third section goes to P, wherever P is beside a built road and whatever the order.
    [Theory]
    [InlineData(1_999, true)]
    [InlineData(1_000, true)]
    [InlineData(1_000, false)]
    public void FreeEndThatReachesForANodeOfACurve_GoesToIt(int fromPMm, bool touchesARoad)
    {
        // Beside the line before P, out of touch of the road past P.
        var free = new Mm2(P.X + 600, P.Z + (int)Math.Round(Math.Sqrt(((long)fromPMm * fromPMm) - (600 * 600))));
        var network = new RoadTestNetwork();
        if (touchesARoad)
        {
            network.AddSection(new(P.X - 12_000, P.Z - 1_000), 0, new(P.X + 12_000, P.Z - 1_000), 0, Path, RoadProfileMode.FixedGrade);
        }

        AssertInEveryOrder(network, Line(free, new(P.X + 12_000, free.Z + 3_000)), (atP, third) =>
        {
            Assert.Equal(new(RoadStopKind.NewNode, P, 0, null, false), atP);
            Assert.Equal(atP, third);
        });
    }

    // (d2): one that touches the road too takes its own place there, and does not take P with it.
    [Fact]
    public void FreeEndThatTouchesTheRoadBesideANodeOfACurve_DoesNotMoveIt()
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(P.X - 12_000, P.Z - 1_000), 0, new(P.X + 12_000, P.Z - 1_000), 0, Path, RoadProfileMode.FixedGrade);

        AssertInEveryOrder(network, Line(new(P.X + 1_000, P.Z), new(P.X + 12_000, P.Z + 6_000)), (atP, third) =>
        {
            Assert.Equal(new(RoadStopKind.NewNode, P, 0, null, false), atP);
            Assert.True(third.Kind == RoadStopKind.OnSection || third == atP);
        });
    }

    // On the axis P has a place on the network, and an end close to it on the same road goes to that place.
    [Fact]
    public void FreeEndOnTheRoadANodeOfACurveLiesOn_GoesToThatNode()
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(P.X - 12_000, P.Z), 0, new(P.X + 12_000, P.Z), 0, Path, RoadProfileMode.FixedGrade);

        AssertInEveryOrder(network, Line(new(P.X + 1_000, P.Z + 300), new(P.X + 12_000, P.Z + 6_000)), (atP, third) =>
        {
            Assert.Equal((RoadStopKind.OnSection, P), (atP.Kind, atP.Position));
            Assert.Equal(atP, third);
        });
    }

    // (e) (guard): the end of a stroke that meets another at a corner still joins the road it touches.
    [Fact]
    public void EndsThatMeetAtACorner_StillJoinTheRoadTheyTouch()
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(P.X - 12_000, P.Z - 1_000), 0, new(P.X + 12_000, P.Z - 1_000), 0, Path, RoadProfileMode.FixedGrade);

        var topology = RoadPlanTopology.Resolve(new([Before, Line(P, new(P.X + 9_000, P.Z + 3_000))]), network, Rules);

        Assert.Equal((RoadStopKind.OnSection, new Mm2(P.X, P.Z - 1_000)), (topology[0].Stops[^1].Kind, topology[0].Stops[^1].Position));
        Assert.Equal(topology[0].Stops[^1], topology[1].Stops[0]);
    }

    // A footbridge that goes straight on from a path is on another level: the path ends there, and joins the road it touches.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PathThatGoesOnAsAFootbridge_IsTheEndOfAStroke(bool isAFootbridge)
    {
        const int Deck = 1;
        var rules = new RoadPlanRules(
            Rules.MaxRoadWidthMm, Rules.JunctionShape, Rules.JunctionLimits, Rules.Elevation, Rules.Types, Rules.SurfaceWorkPerM2)
        {
            Footbridge = new(Deck, MaxPierHeightMm: 8_000, MaxPierSpacingMm: 3_000, MinClearanceMm: 2_000, default!),
        };
        var network = new RoadTestNetwork();
        network.AddSection(new(P.X - 12_000, P.Z - 1_000), 0, new(P.X + 12_000, P.Z - 1_000), 0, Path, RoadProfileMode.FixedGrade);
        var next = Line(P, new(P.X, P.Z - 9_000));

        var topology = RoadPlanTopology.Resolve(new([Before, isAFootbridge ? next with { TypeId = Deck } : next]), network, rules);

        Assert.Equal(
            isAFootbridge ? (RoadStopKind.OnSection, new Mm2(P.X, P.Z - 1_000)) : (RoadStopKind.NewNode, P),
            (topology[0].Stops[^1].Kind, topology[0].Stops[^1].Position));
    }

    // CA-H043-5c: a point two strokes go through, each split there, beside a built node whose road it touches.
    [Fact]
    public void PointTwoStrokesGoThrough_BesideABuiltNode_IsNodeSpacing_AndTheNetworkDoesNotChange()
    {
        var node = new Mm2(P.X + Spacing - 1, P.Z);
        var game = GameWith(Line(node, new(P.X - 12_000, P.Z - 4_000)));
        var before = game.StateHash();
        RoadPlan plan = new([
            Line(new(P.X, P.Z + 9_000), P), Line(P, new(P.X, P.Z - 9_000)),
            Line(new(P.X - 7_000, P.Z + 7_000), P), Line(P, new(P.X + 7_000, P.Z - 7_000))]);

        var topology = RoadPlanTopology.Resolve(plan, game.Network, Rules);

        Assert.All(
            [topology[0].Stops[^1], topology[1].Stops[0], topology[2].Stops[^1], topology[3].Stops[0]],
            stop => Assert.Equal((RoadStopKind.NewNode, P), (stop.Kind, stop.Position)));
        Assert.Contains(RoadPlanReasons.NodeSpacing, CodesOf(game.Preview(plan)));
        Assert.False(game.Build(plan).Applied);
        Assert.Equal(before, game.StateHash());
    }

    // The sections in every order, the curve last or first: where P goes, the same from both sides, and the third end.
    private static void AssertInEveryOrder(
        RoadTestNetwork network, RoadPlanSection third, Action<RoadStop, RoadStop> assert)
    {
        RoadPlanSection[] sections = [Before, Curve, third];
        foreach (var order in new int[][] { [0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0] })
        {
            var topology = RoadPlanTopology.Resolve(new([.. order.Select(i => sections[i])]), network, Rules);
            var (line, curve, free) = (topology[Array.IndexOf(order, 0)], topology[Array.IndexOf(order, 1)], topology[Array.IndexOf(order, 2)]);

            Assert.Equal(line.Stops[^1], curve.Stops[0]);
            assert(curve.Stops[0], free.Stops[0]);
        }
    }

    private static CurveNodeGame GameWith(RoadPlanSection built)
    {
        var game = new CurveNodeGame();
        Assert.True(game.Build(new([built])).Applied);
        game.FinishAll();

        return game;
    }

    private static double DistanceTo(CurveNodeGame game, Mm2 point) =>
        Math.Sqrt(RoadPlanTopology.ClosestOn(game.Network.Axis(game.Live.Single().Id), point).SquaredDistanceMm2);

    private static RoadPlanSection Line(Mm2 from, Mm2 to) => new(new Stroke([new(from), new(to)], [new Primitive(0)]), Path);

    private static void AssertBuildable(PlanEvaluation evaluation) =>
        Assert.True(evaluation.Parts.All(part => part.Class != PlanPartClass.NotBuildable), string.Join(", ", CodesOf(evaluation)));

    private static SortedSet<string> CodesOf(PlanEvaluation evaluation) =>
        new(evaluation.Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code), StringComparer.Ordinal);
}
