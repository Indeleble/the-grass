using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 079b: the branch of a junction goes on through the nodes of curves until its cut fits
// (rule 11; ADR-0016 D4 and D8). The plans are written by hand and already split, one section per pair of nodes; the
// widths, the spacing and the shape of the junctions are read from data/. North is −Z, and headings turn from east to
// south.
// A node of a curve that touches the road it crosses beside is taken today for a loose end and moved onto that road
// («Unión de extremos», SectionEnds): CA-H079-7b of story 079 lets it stay. Until then those plans never reach the
// junctions as drawn, so their tests through the evaluator wait for it, and the same plans are looked at here on the
// junctions alone (OnTheJunctions).
public sealed partial class CurveNodeBesideACrossingTests
{
    private const string WaitsFor079 =
        "CA-H079-7b (story 079, SectionEnds): a node of a curve that touches a road is still moved onto it as a loose end.";

    private static readonly Mm2 X = new(100_000, 100_000);

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    private static int Spacing => Rules.MinNodeSpacingMm;

    // Each of them reads data/ again.
    private static readonly int Narrowest = CurveNodeCrossTests.Narrowest;

    private static readonly int Widest = CurveNodeCrossTests.Widest;

    // The positions of N are rounded to the millimetre and the crossing is found on the rounded axes: "2 m" is the
    // spacing and three millimetres, so that the rounding never puts N under the spacing.
    private static double TwoMetres => Spacing + 3;

    // CA-H079b-1 and 1b: what the plans ask of the junctions: a platform, no gaps nor overlaps, and no contact between
    // two roads with no common node.
    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 600)]
    [InlineData(true, 0)]
    [InlineData(true, 600)]
    public void OnTheJunctions_NodeOfACurveBesideACrossing_At35Degrees_Fits(bool tee, int beyondTwoMetresMm)
    {
        AssertFits(Crossing(35, TwoMetres + beyondTwoMetresMm, AwayFromB, tee));
    }

    [Theory]
    [InlineData(true, 90, 2_500)]
    [InlineData(false, 35, 2_003)]
    public void OnTheJunctions_BothBranchesRounded_Fit(bool wide, double degrees, int nodeMm)
    {
        AssertFits(BothRounded(wide ? Widest : Narrowest, degrees, nodeMm));
    }

    // CA-H079b-5b: the corner beside a road that starts in an arc: the rounding takes nothing off its width.
    [Theory]
    [InlineData(-90, -60)]
    [InlineData(-90, 60)]
    [InlineData(-90, 90)]
    [InlineData(-60, -90)]
    public void CornerBesideARoadThatStartsInAnArc_KeepsItsWidth(double headingDegrees, double turnDegrees)
    {
        AssertFits(new([RoadB(Narrowest), .. SectionsOf(PathFrom(headingDegrees).Arc(turnDegrees).Line(LastLineMm).Build(), Narrowest)]));
    }

    // CA-H079b-1 out of the reach of B, where the evaluator takes the plan as drawn: the cut is still past N.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NodeOfACurveBesideACrossing_JustOutOfTouch_IsBuildable(bool tee)
    {
        AssertBuildable(Preview(Crossing(35, OutOfTouchMm, AwayFromB, tee)));
    }

    [Theory(Skip = WaitsFor079)]
    [InlineData(false, 0)]
    [InlineData(false, 600)]
    [InlineData(true, 0)]
    [InlineData(true, 600)]
    public void NodeOfACurveBesideACrossing_At35Degrees_IsBuildable(bool tee, int beyondTwoMetresMm)
    {
        AssertBuildable(Preview(Crossing(35, TwoMetres + beyondTwoMetresMm, AwayFromB, tee)));
    }

    [Fact(Skip = WaitsFor079)]
    public void BothBranchesRounded_AtRightAngles_IsBuildable()
    {
        AssertBuildable(Preview(BothRounded(Widest, 90, 2_500)));
    }

    [Fact(Skip = WaitsFor079)]
    public void BothBranchesRounded_At35Degrees_DoesNotOverlap()
    {
        AssertNoOverlap(Preview(BothRounded(Narrowest, 35, TwoMetres)));
    }

    // CA-H079b-2.
    [Fact]
    public void NodeOfACurve_AtTheSpacing_IsBuildable()
    {
        AssertBuildable(Preview(Crossing(90, Spacing, AwayFromB)));
    }

    [Fact]
    public void NodeOfACurve_UnderTheSpacing_IsNodeSpacingAndNotOverlap()
    {
        var evaluation = Preview(Crossing(90, Spacing - 1, AwayFromB));

        Assert.Contains(RoadPlanReasons.NodeSpacing, CodesOf(evaluation));
        AssertNoOverlap(evaluation);
    }

    // CA-H079b-3.
    [Fact]
    public void NodeOfACurveBesideABuiltRoad_IsBuilt() => AssertBuiltOverR(OutOfReuseMm);

    [Fact(Skip = WaitsFor079)]
    public void NodeOfACurveTwoMetresAlongABuiltRoad_IsBuilt() => AssertBuiltOverR(TwoMetres);

    private static void AssertBuiltOverR(double nodeMm)
    {
        var game = GameWith(new([RoadB(Narrowest)]));
        var trace = new RoadPlan([.. Trace(-35, nodeMm, AwayFromB, tee: false, Narrowest)]);
        var node = trace.Sections[1].Stroke.Points[0].Position;

        AssertBuildable(game.Preview(trace));
        Assert.True(game.Build(trace).Applied);
        Assert.Contains(node, game.Nodes);
        var crossing = Assert.Single(game.Nodes, position => StrokeNodesTests.DistanceSquared(position, X) <= 4);
        Assert.Equal(4, game.BranchesAt(crossing));
    }

    // CA-H079b5-1 and 2: a branch of a junction is not along the road it leaves, however close to it its node stays.
    [Theory]
    [InlineData(2_700, false, false)]
    [InlineData(3_000, false, false)]
    [InlineData(2_700, true, false)]
    [InlineData(3_000, true, false)]
    [InlineData(2_700, false, true)]
    [InlineData(3_000, false, true)]
    [InlineData(2_700, true, true)]
    [InlineData(3_000, true, true)]
    public void ShortPieceThatLeavesAJunctionOnABuiltRoad_IsBuiltAndNotReused(int nodeMm, bool tee, bool drawnBackwards)
    {
        var game = GameWith(new([RoadB(Narrowest)]));
        var trace = new RoadPlan([.. Trace(-35, nodeMm, AwayFromB, tee, Narrowest)]);
        var node = trace.Sections[1].Stroke.Points[0].Position;
        var plan = drawnBackwards ? FromItsEnd(trace) : trace;

        AssertBuildable(game.Preview(plan));
        Assert.DoesNotContain(RoadPlanReasons.ReusedRoad, CodesOf(game.Preview(plan)));
        Assert.True(game.Build(plan).Applied);
        Assert.Contains(node, game.Nodes);
        var crossing = Assert.Single(game.Nodes, position => StrokeNodesTests.DistanceSquared(position, X) <= 4);
        Assert.Equal(tee ? 3 : 4, game.BranchesAt(crossing));
    }

    // CA-H079b5-1 where the built road already has a node at the crossing, and its two sections end there.
    [Fact]
    public void ShortPieceThatLeavesANodeOfABuiltRoad_IsNotReused()
    {
        var game = GameWith(new([Section(Narrowest, new(X.X - 25_000, X.Z), X), Section(Narrowest, X, new(X.X + 25_000, X.Z))]));
        var evaluation = game.Preview(new([.. Trace(-35, 2_700, AwayFromB, tee: true, Narrowest)]));

        AssertBuildable(evaluation);
        Assert.DoesNotContain(RoadPlanReasons.ReusedRoad, CodesOf(evaluation));
    }

    // CA-H079b5-3 (guard): beside the road with no junction on it, and from one point of it to another.
    [Theory]
    [InlineData(1_900, 1_900)]
    [InlineData(0, 0)]
    public void PieceAlongABuiltRoad_IsStillReused(int startOffMm, int endOffMm)
    {
        var game = GameWith(new([RoadB(Narrowest)]));
        var evaluation = game.Preview(new([
            Section(Narrowest, new(X.X - 5_000, X.Z - startOffMm), new(X.X + 5_000, X.Z - endOffMm))]));

        Assert.Equal([RoadPlanReasons.ReusedRoad], CodesOf(evaluation));
    }

    // CA-H079b5-3 (guard): both ends on the road and a bow between them that leaves it at a wide angle.
    [Fact]
    public void BowWithBothEndsOnABuiltRoad_IsStillReused()
    {
        var game = GameWith(new([RoadB(Narrowest)]));
        var bow = new Stroke([new(new Mm2(X.X - 2_500, X.Z)), new(new Mm2(X.X + 2_500, X.Z))], [new Primitive(1_000)]);
        var evaluation = game.Preview(new([new RoadPlanSection(bow, Narrowest)]));

        Assert.Equal([RoadPlanReasons.ReusedRoad], CodesOf(evaluation));
    }

    // CA-H079b5-4: at the least angle of a junction it is a branch. Under it, it goes along the road, but what goes on
    // from its node leaves the road: taken for it, that rest would be built loose, so the angle is what is wrong.
    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, true)]
    public void ShortPieceThatLeavesAtTheLeastAngle_IsNotReused(int overTheLeastDegrees, bool isTooSharp)
    {
        // Out of touch of the road and closer to it than the spacing, at both angles.
        const int NodeMm = 5_000;
        var game = GameWith(new([RoadB(Narrowest)]));
        var degrees = LeastNarrowDegrees + overTheLeastDegrees;
        var evaluation = game.Preview(new([.. Trace(-degrees, NodeMm, AwayFromB, tee: true, Narrowest)]));

        Assert.DoesNotContain(RoadPlanReasons.ReusedRoad, CodesOf(evaluation));
        if (isTooSharp)
        {
            Assert.Equal([RoadPlanReasons.JunctionAngle], CodesOf(evaluation));
        }
        else
        {
            AssertBuildable(evaluation);
        }
    }

    // CA-H079b-4 (caminos 034): the road already built has its node of a curve beside X, and a straight road crosses it
    // there. On 1.5 m that road would pass closer than the spacing to the node, and join it (rule 1).
    [Theory]
    [InlineData(90, 2_500)]
    [InlineData(45, 3_000)]
    public void CrossingBesideTheNodeOfABuiltRoad_IsBuilt(double degrees, int nodeMm)
    {
        var game = GameWith(new([.. Trace(0, nodeMm, TowardsSouth, tee: false, Widest)]));
        var trace = new RoadPlan([Across(X, 90 - degrees, Widest, halfMm: 12_000)]);

        AssertBuildable(game.Preview(trace));
        Assert.True(game.Build(trace).Applied);
        AssertPartitionOf(game.Pieces(), new([.. Trace(0, nodeMm, TowardsSouth, tee: false, Widest), .. trace.Sections]));
    }

    // CA-H079b-17: a road born on the one that follows N, so close that the cut of X no longer fits.
    [Theory]
    [InlineData(25, 3_700, 2_050)]
    [InlineData(25, 3_700, 2_200)]
    [InlineData(25, 3_700, 2_500)]
    [InlineData(22, 4_400, 2_050)]
    [InlineData(22, 4_400, 2_200)]
    [InlineData(30, 3_200, 2_050)]
    public void RoadBornPastTheNode_WithNoRoomForTheCutOfTheCrossing_Overlaps(double degrees, int nodeMm, int pastMm)
    {
        var game = GameWith(Crossing(degrees, nodeMm, path => path.Line(LastLineMm)));
        AssertEveryJunctionIsDrawn(game);

        AssertOverlap(game.Preview(BornPast(degrees, nodeMm + pastMm)));
    }

    // CA-H079b-17 (guard): farther on both platforms fit.
    [Fact]
    public void RoadBornPastTheNode_WithRoomForBothCuts_IsBuiltAndDrawn()
    {
        var game = GameWith(Crossing(25, 3_700, path => path.Line(LastLineMm)));

        Assert.True(game.Build(BornPast(25, 3_700 + 7_000)).Applied);
        AssertEveryJunctionIsDrawn(game);
    }

    // CA-H079b-17: a road that joins the second node of the rounding makes a junction of it, where the branch of X ends.
    [Theory]
    [InlineData(25, 3_700)]
    [InlineData(22, 4_400)]
    public void RoadThatJoinsTheSecondNodeOfTheCurve_WithNoRoomForTheCutOfTheCrossing_Overlaps(double degrees, int nodeMm)
    {
        var crossing = Crossing(degrees, nodeMm, path => path.Arc(-45).Line(LastLineMm));
        var game = GameWith(crossing);
        AssertEveryJunctionIsDrawn(game);
        var second = crossing.Sections[^1].Stroke.Points[0].Position;

        AssertOverlap(game.Preview(new([Section(Narrowest, second, At(second, Direction(-degrees - 45 + 70), 12_000))])));
    }

    // CA-H079b-5: the cut at 90° falls in the arc past N, and at 35° past both nodes of the rounding.
    [Theory]
    [InlineData(90, 2_000, 2)]
    [InlineData(35, 2_700, 3)]
    public void PiecesPastTheNode_StartAtTheCut(double degrees, int nodeMm, int firstWithAStrip)
    {
        var plan = Crossing(degrees, nodeMm, path => path.Arc(-40).Line(LastLineMm));
        var pieces = RoadPlanPiecesTests.Of(plan);

        AssertPartitionOf(pieces, plan);
        var platform = Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);

        // Section 0 is B and section 1 crosses it: only its part before X has a strip.
        Assert.Single(pieces.Pieces, piece => piece.Section == 1 && piece.Kind == RoadPieceKind.Strip);
        for (var section = 2; section < plan.Sections.Length; section++)
        {
            Assert.Equal(section >= firstWithAStrip ? 1 : 0, pieces.Pieces.Count(piece => piece.Section == section));
        }

        var first = pieces.Pieces.Single(piece => piece.Section == firstWithAStrip);
        Assert.Equal(2, first.Contour.Intersect(platform.Contour).Count());
    }

    // CA-H079b-5 on the network: whole and section by section, the pieces are those of the plan.
    [Theory]
    [InlineData(90, 2_000)]
    [InlineData(35, 2_700)]
    public void PiecesOfTheNetwork_AreThoseOfThePlan(double degrees, int nodeMm)
    {
        var plan = Crossing(degrees, nodeMm, path => path.Arc(-40).Line(LastLineMm));
        var game = new CurveNodeGame();
        Assert.True(game.Build(plan).Applied);
        var bySection = game.Live.Select(section => RoadPlanPieces.OfNetwork(game.Network, [section.Id], Rules)).ToArray();

        Assert.Equal(CurveNodeCrossTests.Hash(RoadPlanPiecesTests.Of(plan)), game.PiecesHash());
        Assert.Equal(game.PiecesHash(), CurveNodeCrossTests.Hash(bySection));
    }

    // CA-H079b-5 and 4: a built road whose cut moves past its node is drawn again by the plan that moves it.
    [Fact]
    public void PiecesOfAPlanOverABuiltCurve_TakeTheRoadPastItsNode()
    {
        var first = Trace(0, 2_500, TowardsSouth, tee: false, Widest);
        var game = GameWith(new([.. first]));
        var pieces = RoadPlanPieces.Of(
            new([Across(X, 0, Widest, halfMm: 12_000)]), game.Network, Rules);

        var past = pieces.Pieces.Where(piece => piece.Kind == RoadPieceKind.Strip && piece.ChangesExisting).ToList();
        var arc = RoadPlanTopology.SampleAxis(first[1].Stroke);

        Assert.Contains(past, piece => JunctionOverlap.Contains(pieces.Vertices.AsSpan(), piece.Contour.AsSpan(), arc[^2]));
    }

    // CA-H079b-6 (a): the rounding turns towards B and comes back beside it past the cut.
    [Fact]
    public void RoundingThatComesBackToB_Overlaps()
    {
        AssertOverlap(Preview(Crossing(35, OutOfTouchMm, path => path.Line(700).Arc(70).Arc(-75).Line(10_000))));
        AssertOverlap(Preview(Crossing(35, OutOfTouchMm, path => path.Arc(70).Arc(-75).Line(10_000))));
    }

    // CA-H079b-6 (b): a road that is no branch of X touches A only under the platform, or only past it.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RoadOfNoBranchThatTouchesTheBranch_Overlaps(bool underThePlatform)
    {
        var crossing = Crossing(90, Spacing, TowardsEast).Sections;
        var other = underThePlatform
            ? RoadPlanPiecesTests.Road(Narrowest, new(98_280, 98_450), new(98_600, 97_700), new(94_000, 93_000))
            : RoadPlanPiecesTests.Road(Narrowest, new(98_400, 97_000), new(101_400, 92_500));

        AssertBuildable(Preview(new([.. crossing])));
        AssertOverlap(Preview(new([.. crossing, other])));
    }

    // CA-H079b-6 (c): N is a corner and not a node of a curve.
    [Fact]
    public void CornerBesideACrossing_Overlaps()
    {
        var before = Trace(-35, OutOfTouchMm, path => path.Line(10_000), tee: false, Narrowest)[0];
        var node = before.Stroke.Points[^1].Position;
        var corner = Section(Narrowest, node, At(node, Direction(-35 - 40), 10_000));

        AssertOverlap(Preview(new([RoadB(Narrowest), before, corner])));
    }

    // CA-H079b-7: 2 m, an arc of 60° and 2 m leave room for both cuts, and 1.8 m, an arc of 20° and 1.8 m do not.
    [Theory]
    [InlineData(60)]
    [InlineData(-60)]
    public void CrossingsJoinedThroughACurve_WithRoomForBothCuts_AreBuildable(double turnDegrees)
    {
        var plan = Joined((int)TwoMetres, turnDegrees);

        AssertBuildable(Preview(plan));
        AssertPartitionOf(RoadPlanPiecesTests.Of(plan), plan);
        Assert.Equal(Hash(plan), Hash(Backwards(plan)));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(-20)]
    public void CrossingsJoinedThroughACurve_WithoutRoomForBothCuts_Overlap(double turnDegrees)
    {
        AssertOverlap(Preview(Joined(1_800, turnDegrees)));
        AssertOverlap(Preview(Backwards(Joined(1_800, turnDegrees))));
    }

    // CA-H079b-7: two crossings closer than the distance that fuses them, joined by a long way round in a U.
    [Fact]
    public void CloseCrossingsJoinedByALongWayRound_AreNotBuildable()
    {
        var below = new Mm2(X.X, X.Z + 1_900);
        var evaluation = Preview(new(
        [
            Section(Narrowest, new(X.X - 6_000, X.Z), new(X.X + 6_000, X.Z)),
            Section(Narrowest, new(below.X - 6_000, below.Z), new(below.X + 6_000, below.Z)),
            .. Closed(PathFrom(-90).Line(Spacing).Arc(90).Line(8_000).Arc(90).Line(5_900).Arc(90).Line(8_000).Arc(90).Line(Spacing), below),
        ]));

        Assert.NotEmpty(CodesOf(evaluation).Intersect([RoadPlanReasons.Overlap, RoadPlanReasons.NodeSpacing]));
    }

    // CA-H079b-8: ground that rises 5 % towards the north-east. Up to the cut the levels are those of the platform.
    [Fact]
    public void OnASlope_TheSurfaceUnderTheCutIsOnThePlatform()
    {
        var plan = Crossing(35, OutOfTouchMm, AwayFromB);
        var game = new CurveNodeGame((x, z) => (int)((x - (long)z) * Elevation.UnitsPerMetre / 20_000));
        var checks = game.Checks(plan);
        var cut = CutOf(plan);
        var checkedPastTheNode = 0;
        AssertBuildable(game.Preview(plan));

        // The sections past X: how far from it each of them starts.
        double start = OutOfTouchMm;
        for (var section = 2; section < plan.Sections.Length && start < cut; section++)
        {
            var axis = RoadPlanTopology.SampleAxis(plan.Sections[section].Stroke);
            var surface = checks.SurfaceOf(section);
            var platform = Assert.Single(surface.Platforms);
            foreach (var cell in surface.Strip)
            {
                var centre = CentreOf(cell.Cell);
                if (start + RoadPlanTopology.ClosestOn(axis, centre).LengthAlongMm < cut - 10)
                {
                    Assert.Equal(platform.Plane.HeightAt(centre), cell.Target.Units);
                    checkedPastTheNode++;
                }
            }

            start += AxisWalk.LengthOf(axis);
        }

        Assert.True(checkedPastTheNode > 0);
    }

    // CA-H079b-9 (guard): nodes of curves out of the reach of a junction. The hash was written down before the story.
    [Fact]
    public void NodeOfACurveOutOfReach_GivesWhatItGaveBefore()
    {
        var plan = Crossing(90, 6_000, AwayFromB);

        AssertBuildable(Preview(plan));
        Assert.All(Preview(plan).Parts, part => Assert.Empty(part.Reasons));
        Assert.Equal(2_545_799_822_026_609_588UL, Hash(plan));
    }

    // CA-H079b-10.
    [Fact]
    public void OrderOfTheSections_DoesNotChangeTheClassNorTheReasons()
    {
        RoadPlan[] plans =
        [
            Crossing(35, OutOfTouchMm, AwayFromB), Crossing(90, Spacing, AwayFromB), BothRounded(Widest, 90, 2_500),
            Joined((int)TwoMetres, 60), Joined(1_800, 20), Ring(),
        ];

        foreach (var plan in plans)
        {
            foreach (var other in new[] { Backwards(plan), new([.. plan.Sections.Skip(2), .. plan.Sections.Take(2)]) })
            {
                Assert.True(Summary(Preview(plan)) == Summary(Preview(other)), $"{Describe(Preview(plan))} / {Describe(Preview(other))}");
                Assert.Equal(Hash(plan), Hash(other));
            }
        }
    }

    // CA-H079b-10: nor where an end that touches a road is joined to it (story 074).
    [Fact]
    public void OrderOfTheSections_WithEndsThatAreJoined_DoesNotChangeTheClassNorTheReasons()
    {
        foreach (var degrees in new[] { 25, 30, 35, 40, 45, 60, 90 })
        {
            foreach (var nodeMm in new[] { 2_003, 2_300, 2_600, 3_000 })
            {
                foreach (var plan in new[]
                {
                    Crossing(degrees, nodeMm, AwayFromB), Crossing(degrees, nodeMm, AwayFromB, tee: true),
                    BothRounded(Narrowest, degrees, nodeMm), BothRounded(Widest, degrees, nodeMm),
                })
                {
                    var expected = Summary(Preview(plan));
                    Assert.Equal(expected, Summary(Preview(Backwards(plan))));
                    for (var first = 1; first < plan.Sections.Length; first++)
                    {
                        RoadPlan turned = new([.. plan.Sections.Skip(first), .. plan.Sections.Take(first)]);
                        Assert.Equal(expected, Summary(Preview(turned)));
                    }
                }
            }
        }
    }

    // CA-H079b-12: what each junction draws does not grow with the nodes of the road between them.
    [Fact]
    public void LongRoadOfCurveNodes_GivesEachJunctionOnlyWhatItsCutAsks()
    {
        Assert.Equal(EdgesOfTheJunctions(Snake(nodes: 5)), EdgesOfTheJunctions(Snake(nodes: 200)));
    }

    // CA-H079b-13.
    [Fact]
    public void RingBackToItsOwnCrossing_IsBuildableWithANameForEachEnd()
    {
        var plan = Ring();

        AssertBuildable(Preview(plan));
        AssertPartitionOf(RoadPlanPiecesTests.Of(plan), plan);
        var branches = Assert.Single(JunctionsOf(plan)).Pieces!.Branches.ToArray();
        Assert.Equal(4, branches.Select(branch => branch.Axis.SegmentId).Distinct().Count());
    }

    // CA-H079b-14: a drop 19 m round whose two cuts, at 30° of B on 4 m, ask for 21 m.
    [Fact]
    public void RingShorterThanItsTwoCuts_Overlaps()
    {
        AssertOverlap(Preview(ShortRing()));
        var junction = Assert.Single(OnTheJunctions(ShortRing()).Junctions, junction => junction.BranchCount > 2);
        Assert.Equal(new JunctionCause(JunctionLimits.OverlapReason, 0, 0), junction.Cause);
    }

    // CA-H079b-15 (guard): two T 5 m apart fused by the road between them, and 100 m round from one to the other.
    [Fact]
    public void LongWayRoundBetweenFusedNodes_IsBuildable()
    {
        var other = new Mm2(X.X + 5_000, X.Z);
        var plan = new RoadPlan(
        [
            RoadB(Narrowest),
            .. Closed(
                PathFrom(-90).Line(15_000).Arc(-60).Line(10_000).Arc(60).Arc(90).Line(22_320).Arc(90).Arc(60).Line(10_000).Arc(-60).Line(15_000),
                other),
        ]);

        AssertBuildable(Preview(plan));
        Assert.Equal(2, Assert.Single(JunctionsOf(plan)).NodeIds.Length);
    }

    // CA-H079b-14, far under the spacing: a way round of an arc of few chords and a line of millimetres, where neither
    // of its two branches has room for a whole chord.
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(100)]
    public void WayRoundShorterThanAChord_DoesNotThrow(int lineMm)
    {
        foreach (var turnDegrees in Enumerable.Range(4, 40))
        {
            Assert.NotEmpty(OnTheJunctions(WayRound(turnDegrees, lineMm)).Junctions);
        }
    }

    // The line runs due east, so that the grid does not turn it and the node before it is that of a curve.
    private static RoadPlan WayRound(double turnDegrees, int lineMm)
    {
        var round = PathFrom(-turnDegrees).Arc(turnDegrees).Line(lineMm).Build();
        var end = round.Points[^1].Position;

        return new(
        [
            Section(Narrowest, new(X.X - 20_000, X.Z), X), Section(Narrowest, X, end),
            Section(Narrowest, end, new(X.X + 20_000, X.Z)), .. SectionsOf(round, Narrowest),
        ]);
    }

    // CA-H079b-11 and 16: two roads side by side out of a fused junction, one of them past a node of a curve: the pieces
    // are a partition or the plan overlaps, whatever way they run and however the sections are numbered.
    [Fact]
    public void ParallelRoadsOneOfWhichBends_ArePartitionedOrOverlap()
    {
        foreach (var heading in Enumerable.Range(0, 12).Select(step => step * 31.0))
        {
            foreach (var (degrees, nodeMm) in new[] { (50, 6_000), (50, 12_000), (130, 6_000), (130, 12_000) })
            {
                foreach (var bentIsFirst in new[] { true, false })
                {
                    var plan = SideBySide(heading, degrees, nodeMm, bentIsFirst);
                    var overlaps = OverlapsOnTheJunctions(plan);
                    if (!overlaps)
                    {
                        AssertPartitionOf(RoadPlanPieces.Of(OnTheJunctions(plan), plan.Sections), plan);
                    }

                    Assert.True(
                        overlaps == OverlapsOnTheJunctions(Backwards(plan)), $"{heading} {degrees} {nodeMm} {bentIsFirst}: {overlaps}");
                }
            }
        }
    }
}
