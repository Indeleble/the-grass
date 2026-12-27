using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 079b-4: a branch that ends loose before its cut is part of the platform up to its end, so
// that deleting the road that follows never leaves a crossing without one.
public sealed partial class CurveNodeBesideACrossingTests
{
    // CA-H079b4-1 and 2: the line from X to N left alone, or with the arc after it.
    [Theory]
    [InlineData(90, 2_000, false)]
    [InlineData(35, 2_700, false)]
    [InlineData(25, 3_700, false)]
    [InlineData(22, 4_400, false)]
    [InlineData(35, 2_700, true)]
    [InlineData(25, 3_700, true)]
    public void DeletingWhatFollowsTheNode_KeepsThePlatformOfTheCrossing(double degrees, int nodeMm, bool keepsTheArc)
    {
        var plan = Crossing(degrees, nodeMm, AwayFromB);
        var game = GameWith(plan);
        AssertEveryJunctionIsDrawn(game);

        foreach (var section in plan.Sections.Skip(keepsTheArc ? 3 : 2))
        {
            Delete(game, section);
        }

        AssertDrawnAsItIs(game);
    }

    // CA-H079b4-2 on the geometry alone: any angle, length and pair of widths the rules allow, beside a road that ends at
    // the node, one that goes on past it or two that cross.
    [Fact]
    public void AnyLooseEnd_IsPartOfThePlatform()
    {
        foreach (var degrees in Enumerable.Range(0, 27).Select(step => 25 + (step * 5)))
        {
            foreach (var lengthMm in new[] { 2_000, 2_300, 2_700, 3_500, 5_000, 9_000 })
            {
                foreach (var (street, stub) in new[] { (Narrowest, Narrowest), (Widest, Widest), (Widest, Narrowest), (Narrowest, Widest) })
                {
                    foreach (var others in new[] { 1, 2, 3 })
                    {
                        var end = At(X, Direction(-degrees), lengthMm);
                        JunctionBranch[] roads =
                        [
                            new(1, At(X, Direction(0), 20_000), street), new(2, At(X, Direction(180), 20_000), street),
                            new(4, At(X, Direction(180 - degrees), 20_000), stub),
                        ];
                        JunctionBranch[] branches = [new(3, end, stub) { EndsLoose = true }, .. roads[..others]];
                        var pieces = JunctionBuilder.Build(100, X, branches, Rules.JunctionShape);
                        branches[0] = new(3, At(X, Direction(-degrees), 20_000), stub);
                        var whole = JunctionBuilder.Build(100, X, branches, Rules.JunctionShape)!;

                        var label = $"{degrees} {lengthMm} {street} {stub} {others}";
                        Assert.True(pieces is not null, label);
                        AssertCovers(pieces, whole, (Direction(-degrees), lengthMm, stub), label);
                    }
                }
            }
        }
    }

    // CA-H079b4-2: two loose ends side by side, each shorter than the corner between them. The tip of each one goes past
    // the end of the other.
    [Fact]
    public void TwoLooseEndsSideBySide_ArePartOfThePlatform()
    {
        foreach (var (width, nextWidth) in new[] { (Narrowest, Narrowest), (Widest, Widest), (Widest, Narrowest), (Narrowest, Widest) })
        {
            // Two narrow roads may leave a node from 20 degrees; with a wide one, from 30.
            var sharpest = width == Narrowest && nextWidth == Narrowest ? 20 : 30;
            foreach (var degrees in Enumerable.Range(0, 18).Select(step => step * 5).Where(degrees => degrees >= sharpest))
            {
                foreach (var (first, second) in new[] { (2_000, 2_000), (2_000, 2_400), (2_600, 2_000), (3_000, 3_000), (2_000, 9_000), (4_000, 4_100) })
                {
                    AssertStubsAreCovered(
                        [(-90 - (degrees / 2.0), first, width), (-90 + (degrees / 2.0), second, nextWidth)],
                        new(1, At(X, Direction(90), 20_000), width));
                }
            }
        }
    }

    // CA-H079b4-2: the road left alone with loose ends that it covers whole still has its junction.
    [Theory]
    [InlineData(35)]
    [InlineData(-35)]
    [InlineData(35, -35)]
    [InlineData(30, -45)]
    public void LooseEndsInsideTheOnlyRoadLeft_ArePartOfThePlatform(params int[] degrees) => AssertStubsAreCovered(
        [.. degrees.Select(way => ((double)way, 2_000, Narrowest))], new(1, At(X, Direction(0), 20_000), Widest));

    // CA-H079b4-1: whatever section is deleted, and then whatever other one, every junction left has its platform.
    [Fact]
    public void DeletingAnySection_LeavesEveryJunctionDrawn()
    {
        RoadPlan[] plans =
        [
            Crossing(35, OutOfTouchMm, AwayFromB), Crossing(90, Spacing, AwayFromB, tee: true), BothRounded(Widest, 90, 4_500),
            Joined((int)TwoMetres, 60), Ring(),
        ];
        foreach (var plan in plans)
        {
            var count = GameWith(plan).Live.Count();
            for (var first = 0; first < count; first++)
            {
                // Fewer than one less where the deletion merges the two sections left at a node (story 143).
                var left = AfterDeleting(plan, first).Live.Count();
                for (var second = 0; second < left; second++)
                {
                    var game = AfterDeleting(plan, first);
                    Assert.True(game.Delete(game.Live.ElementAt(second).Id).Applied);
                    AssertEveryJunctionIsDrawn(game);
                }
            }
        }
    }

    private static CurveNodeGame AfterDeleting(RoadPlan plan, int section)
    {
        var game = GameWith(plan);
        Assert.True(game.Delete(game.Live.ElementAt(section).Id).Applied);
        AssertEveryJunctionIsDrawn(game);

        return game;
    }

    // CA-H079b4-3: a corner drawn at the loose end leaves the crossing with no room, and a road in line with it does not.
    [Theory]
    [InlineData(0, false)]
    [InlineData(-80, true)]
    public void RoadThatJoinsTheLooseEnd_IsBuiltOnlyIfTheCrossingIsStillDrawn(double turnDegrees, bool overlaps)
    {
        var (game, end) = GameWithALooseEnd(25, 3_700);
        var road = new RoadPlan([Section(Narrowest, end, At(end, Direction(-25 + turnDegrees), 12_000))]);

        if (overlaps)
        {
            AssertOverlap(game.Preview(road));
            return;
        }

        Assert.True(game.Build(road).Applied);
        AssertDrawnAsItIs(game);
    }

    // CA-H079b4-4: the loose end does not close the crossing to other roads.
    [Fact]
    public void RoadThatJoinsACrossingWithALooseEnd_IsBuilt()
    {
        var (game, _) = GameWithALooseEnd(35, 2_700, tee: true);

        Assert.True(game.Build(new([Section(Narrowest, X, At(X, Direction(100), 12_000))])).Applied);
        AssertDrawnAsItIs(game);
    }

    // CA-H079b4-5 (guard): a plan does not draw a new branch shorter than its cut.
    [Fact]
    public void NewRoadShorterThanItsCut_StillOverlaps() =>
        AssertOverlap(Preview(new([RoadB(Narrowest), Section(Narrowest, X, At(X, Direction(-25), 3_700))])));

    // CA-H079b4-6: moving a node of the chain, or its end, never leaves the crossing without a platform.
    [Fact]
    public void MovingANodeOfTheChain_NeverLeavesTheCrossingUndrawn()
    {
        var applied = 0;
        foreach (var (degrees, nodeMm) in new[] { (90, 2_000), (25, 3_700) })
        {
            var plan = Crossing(degrees, nodeMm, path => path.Line(6_000));
            var (node, end) = (plan.Sections[^1].Stroke.Points[0].Position, plan.Sections[^1].Stroke.Points[^1].Position);
            foreach (var moved in new[] { node, end })
            {
                foreach (var fromXMm in Enumerable.Range(4, 12).Select(step => step * 500))
                {
                    var game = GameWith(plan);
                    applied += game.Move(game.NodeAt(moved), At(X, Direction(-degrees), fromXMm)).Applied ? 1 : 0;

                    // Until its works are over the road it replaces is still there, beside the new one.
                    game.FinishAll();
                    AssertDrawnAsItIs(game);
                }
            }
        }

        Assert.True(applied > 0);
    }

    private static (CurveNodeGame Game, Mm2 End) GameWithALooseEnd(double degrees, int nodeMm, bool tee = false)
    {
        var plan = Crossing(degrees, nodeMm, path => path.Line(LastLineMm), tee);
        var game = GameWith(plan);
        Delete(game, plan.Sections[^1]);

        return (game, plan.Sections[^1].Stroke.Points[0].Position);
    }

    private static void Delete(CurveNodeGame game, RoadPlanSection section)
    {
        var (from, to) = (section.Stroke.Points[0].Position, section.Stroke.Points[^1].Position);
        var built = game.Live.Single(live =>
            new[] { game.Network.Node(live.Start).Position, game.Network.Node(live.End).Position }.Order(ByPlace).SequenceEqual(
                new[] { from, to }.Order(ByPlace)));

        Assert.True(game.Delete(built.Id).Applied);
    }

    private static readonly Comparer<Mm2> ByPlace = Comparer<Mm2>.Create((one, other) => (one.X, one.Z).CompareTo((other.X, other.Z)));

    private static void AssertDrawnAsItIs(CurveNodeGame game)
    {
        AssertEveryJunctionIsDrawn(game);
        RoadPieceChecks.AssertPartition(
            game.Pieces(), [.. game.Live.Select(section => new DrawnRoad(game.Network.Axis(section.Id).ToArray(), section.WidthMm))]);
    }

    private const int MarginMm = 20;

    private static void AssertStubsAreCovered((double Degrees, int LengthMm, int WidthMm)[] stubs, JunctionBranch road)
    {
        JunctionPieces? Built(Func<int, int> lengthOf, bool endsLoose) => JunctionBuilder.Build(
            100,
            X,
            [
                road,
                .. stubs.Select((stub, i) =>
                    new JunctionBranch(2 + i, At(X, Direction(stub.Degrees), lengthOf(stub.LengthMm)), stub.WidthMm) { EndsLoose = endsLoose }),
            ],
            Rules.JunctionShape);

        var label = string.Join(", ", stubs);
        var pieces = Built(length => length, endsLoose: true);
        var whole = Built(_ => 20_000, endsLoose: false)!;
        Assert.True(pieces is not null, label);
        foreach (var (degrees, length, width) in stubs)
        {
            AssertCovers(pieces, whole, (Direction(degrees), length, width), label);
        }
    }

    private static void AssertCovers(
        JunctionPieces pieces, JunctionPieces whole, ((double X, double Z) Way, int LengthMm, int WidthMm) road, string label)
    {
        var point = FirstPointLeftOut(pieces, whole, X, road);

        Assert.True(point is null, $"{label}: {point}");
    }

    // Every point of the band of the loose road that a longer one would cover, but for its very edges, is on a piece.
    private static string? FirstPointLeftOut(
        JunctionPieces pieces, JunctionPieces whole, Mm2 node, ((double X, double Z) Way, int LengthMm, int WidthMm) road)
    {
        const int StepMm = 100;
        for (var along = MarginMm; along <= road.LengthMm - MarginMm; along += StepMm)
        {
            foreach (var side in Enumerable.Range(-4, 9).Select(step => step * ((road.WidthMm / 2.0) - MarginMm) / 4))
            {
                var point = new Mm2(
                    (int)Math.Round(node.X + (road.Way.X * along) - (road.Way.Z * side)),
                    (int)Math.Round(node.Z + (road.Way.Z * along) + (road.Way.X * side)));
                if (!JunctionOverlap.Contains(pieces.Vertices, pieces.Outline, point)
                    && JunctionOverlap.Contains(whole.Vertices, whole.Outline, point))
                {
                    return $"{along} mm along, {side} mm beside";
                }
            }
        }

        return null;
    }
}
