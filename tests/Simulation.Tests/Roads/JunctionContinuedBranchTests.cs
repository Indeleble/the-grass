using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 079b-3: a branch of a junction goes on past its first line or arc (rule 11; ADR-0016 D3
// and D4). A straight road B crosses at X another one whose branch is a line, an arc of the minimum radius that turns
// 60° away from B and a line. The width of the roads and the shape of the junction are read from data/.
public sealed class JunctionContinuedBranchTests
{
    private const long Node = 100;
    private const long Continued = 4;
    private const long Bending = 100;
    private const long Unbent = 101;
    private const int FarMm = 20_000;
    private const int FirstLineMm = 2_000;
    private const int LastLineMm = 10_000;
    private const double TurnDegrees = -60;

    // Derived points are rounded to the grid, and the distance to them is measured from a rounded foot.
    private const double RoundingMm = 2;

    private static readonly Mm2 X = new(100_000, 100_000);

    // Read once: each of them loads the whole of data/.
    private static readonly JunctionLimits Limits = CompoundJunctionTests.Limits();
    private static readonly int Width = CurveNodeCrossTests.Narrowest;
    private static readonly int Widest = CurveNodeCrossTests.Widest;

    private static JunctionShape Shape => RoadRulesOfData.Rules.JunctionShape;

    // CA-H079b3-1 and 2: the corner needs 2.8 m at 90° (it ends in the arc) and 6 m at 35° (in the last line).
    [Theory]
    [InlineData(90)]
    [InlineData(35)]
    public void Build_CornerLongerThanTheFirstLine_FitsTheContinuedBranch(double degrees)
    {
        var pieces = Build(Crossing(degrees, Away(degrees).Line(LastLineMm)));

        Assert.NotNull(pieces);
        JunctionShapeTests.AssertPartition(pieces);
    }

    // CA-H079b3-3.
    [Fact]
    public void Build_CutPastTheArc_FollowsTheContinuedAxis()
    {
        var path = Away(35).Line(LastLineMm).Build();

        var pieces = Build(Crossing(35, path));

        Assert.NotNull(pieces);
        Assert.True(CutOf(pieces) > LengthOf(AxisOf(path, upTo: 2)));
        var corners = CutCorners(pieces);
        Assert.Equal(2, corners.Length);
        var half = Width / 2.0;
        var prolonged = new[] { X, At(-35, FirstLineMm + LastLineMm) };
        Assert.All(corners, corner =>
        {
            Assert.InRange(DistanceTo(AxisOf(path), corner), half - RoundingMm, half + RoundingMm);
            Assert.True(DistanceTo(prolonged, corner) > half + RoundingMm);
        });
    }

    // CA-H079b3-4 (guard): the corner at 90° ends inside a first line of 8 m, whatever comes after it: an arc or
    // another line that turns as little as a curve node allows.
    [Theory]
    [InlineData(true, TurnDegrees)]
    [InlineData(true, -TurnDegrees)]
    [InlineData(false, 2)]
    [InlineData(false, -2)]
    [InlineData(false, 3)]
    [InlineData(false, -3)]
    public void Build_CutInsideTheFirstLine_KeepsThePlatformAndTheCut(bool throughAnArc, double turnDegrees)
    {
        const int LongFirstLineMm = 8_000;
        foreach (var width in new[] { Width, Widest })
        {
            var first = PathFrom(-90).Line(LongFirstLineMm).Build();
            var alone = Build(Crossing(90, StretchesOf(first), width));
            var continued = Build(Crossing(90, Bent(-90, LongFirstLineMm, new(turnDegrees, throughAnArc)), width));

            Assert.NotNull(alone);
            Assert.NotNull(continued);
            Assert.True(CutOf(alone) < LongFirstLineMm);
            Assert.Equal(CutOf(alone), CutOf(continued));
            Assert.Equal(
                ContourOf(alone, JunctionPieceKind.Platform, Node), ContourOf(continued, JunctionPieceKind.Platform, Node));
        }
    }

    // Wherever the cut falls round a gentle bend between two lines, the edges do not fold back on themselves.
    [Theory]
    [InlineData(3)]
    [InlineData(-3)]
    public void Build_CutAnywhereRoundAGentleBend_Partitions(double turnDegrees)
    {
        foreach (var width in new[] { Width, Widest })
        {
            var cut = CutOf(Build(Crossing(90, StretchesOf(PathFrom(-90).Line(8_000).Build()), width))!);
            for (var beyond = -150; beyond <= 150; beyond += 5)
            {
                var pieces = Build(Crossing(90, Bent(-90, (int)cut + beyond, new(turnDegrees, ThroughAnArc: false)), width));

                Assert.True(pieces is not null, $"width {width}, bend {beyond} mm past the cut");
                JunctionShapeTests.AssertPartition(pieces);
            }
        }
    }

    // The first stretch may be an arc: into a line, and into the opposite arc.
    [Theory]
    [InlineData(TurnDegrees, 0)]
    [InlineData(-TurnDegrees, 0)]
    [InlineData(TurnDegrees, -TurnDegrees)]
    [InlineData(-TurnDegrees, TurnDegrees)]
    public void Build_FirstStretchAnArc_FollowsTheContinuedAxis(double firstTurn, double secondTurn)
    {
        var path = PathFrom(-90).Arc(firstTurn);
        path = (secondTurn == 0 ? path : path.Arc(secondTurn)).Line(LastLineMm);

        var pieces = Build(Crossing(90, path));

        Assert.NotNull(pieces);
        JunctionShapeTests.AssertPartition(pieces);
        AssertStripFollows(pieces, Continued, AxisOf(path.Build()), Width);
    }

    // The same chain between two junctions, walked from each of its ends: both draw the same edges between the cuts.
    [Theory]
    [InlineData(TurnDegrees)]
    [InlineData(-TurnDegrees)]
    [InlineData(3)]
    public void Merge_ChainWalkedFromEitherEnd_HasTheSameEdges(double turnDegrees)
    {
        var stretches = Math.Abs(turnDegrees) < 10
            ? Bent(-90, 12_000, new(turnDegrees, ThroughAnArc: false), lastMm: 14_000)
            : StretchesOf(PathFrom(-90).Line(12_000).Arc(turnDegrees).Arc(-turnDegrees).Line(12_000).Build());

        AssertSameChainFromBothEnds([TeeAt(10, new(X, 0), stretches, Width), FarTee(12, X, stretches, Width)], X, stretches);
    }

    // Roads 100 and 101 leave two nodes 3 m apart on top of each other and one of them bends: whatever the length
    // before the bend, its way, the side the bent road is on and the length of the other, each strip keeps to its own
    // axis or the junction says overlap. A border along the prolongation of the first line would leave it.
    [Fact]
    public void Merge_ParallelRoadsOneOfWhichBends_KeepsEachStripOnItsAxis()
    {
        var built = 0;
        foreach (var heading in new[] { 0, 37, 180 })
        {
            foreach (var bentIsFirst in new[] { true, false })
            {
                foreach (var firstMm in new[] { FirstLineMm, 4_500, 6_000, 12_000 })
                {
                    foreach (var bend in new Bend[] { new(-60, true), new(60, true), new(3, false), new(-3, false) })
                    {
                        foreach (var straightMm in new[] { 5_500, 10_000, 30_000 })
                        {
                            var bent = Bent(heading - 90, firstMm, bend);
                            var nodes = SideBySide(heading, bentIsFirst, bent, straightMm);
                            var label = $"heading {heading}, bent first {bentIsFirst}, {firstMm} mm, "
                                + $"arc {bend.ThroughAnArc}, {bend.Degrees}°, other {straightMm} mm";
                            built += AssertOnItsAxisFromBothEnds(nodes, label) ? 1 : 0;
                        }
                    }
                }
            }
        }

        Assert.True(built > 30, $"Only {built} were built.");
    }

    // Whether it was built.
    private static bool AssertOnItsAxisFromBothEnds(JunctionNode[] nodes, string label)
    {
        var junction = Assert.Single(CompoundJunction.Merge(nodes, Shape, Limits));
        var built = false;
        var failure = Record.Exception(() => built = AssertOnItsAxisOrOverlaps(junction, nodes));

        Assert.True(failure is null, $"{label}: {failure?.Message}");
        Assert.Equal(Describe(junction), Describe(Assert.Single(Reversed(nodes))));

        return built;
    }

    // The bend comes after the shared border: the border is the one of the same roads without the continuation.
    [Theory]
    [InlineData(TurnDegrees, true)]
    [InlineData(-TurnDegrees, true)]
    [InlineData(TurnDegrees, false)]
    [InlineData(-TurnDegrees, false)]
    public void Merge_BendPastTheSharedBorder_KeepsTheBorder(double turnDegrees, bool bentIsFirst)
    {
        const int OtherMm = 8_000;
        var bent = SideBySide(0, bentIsFirst, Bent(-90, 12_000, new(turnDegrees, ThroughAnArc: true)), OtherMm);
        var alone = SideBySide(0, bentIsFirst, StretchesOf(PathFrom(-90).Line(12_000).Build()), OtherMm);

        Assert.Equal(BorderOf(alone), BorderOf(bent));
    }

    // Two lines of one straight road are one line for the border, however its middle point rounds.
    [Theory]
    [InlineData(0)]
    [InlineData(37)]
    [InlineData(211)]
    public void Merge_ContinuationInLine_SharesTheBorderToItsEnd(double heading)
    {
        var split = Bent(heading - 90, FirstLineMm, new(0, ThroughAnArc: false));
        var junction = Assert.Single(CompoundJunction.Merge(
            SideBySide(heading, bentIsFirst: true, split, 30_000), Shape, Limits));

        Assert.NotNull(junction.Pieces);
        JunctionShapeTests.AssertPartition(junction.Pieces);
    }

    // The bent road ends on another junction: both draw the same strip, bend included, past the shared border.
    [Theory]
    [InlineData(TurnDegrees, true)]
    [InlineData(-TurnDegrees, true)]
    [InlineData(TurnDegrees, false)]
    [InlineData(-TurnDegrees, false)]
    public void Merge_SharedRoadThatBendsToAnotherJunction_HasTheSameEdgesInBoth(double turnDegrees, bool bentIsFirst)
    {
        var stretches = Bent(-90, 12_000, new(turnDegrees, ThroughAnArc: true), lastMm: 14_000);
        var nodes = SideBySide(0, bentIsFirst, stretches, 8_000);
        var start = nodes[bentIsFirst ? 0 : 1].Position;
        var moved = StretchesFrom(start, stretches);

        AssertSameChainFromBothEnds([.. nodes, FarTee(12, start, moved, Widest)], start, moved);
    }

    // CA-H079b3-4 (guard): the vertices of a junction of lines with no continuation, written down before the corners
    // beside an arc kept its width (story 079b).
    [Fact]
    public void Build_WithoutContinuation_GivesTheVerticesOfBeforeTheStory()
    {
        var pieces = Build(Crossing(90, PathFrom(-90).Line(LastLineMm)));

        Assert.NotNull(pieces);
        Assert.Equal(9_882_254_429_106_433_984UL, HashOf(pieces));
    }

    // CA-H079b3-5: the line and the arc are 5.1 m, less than the corner at 35°.
    [Fact]
    public void Build_ContinuedBranchShorterThanTheCorner_Overlaps()
    {
        var branches = Crossing(35, Away(35));

        Assert.Null(Build(branches));
        Assert.Equal(JunctionLimits.OverlapReason, JunctionBuilder.BuildOrReason(Node, X, branches, Shape).Reason);
    }

    // CA-H079b3-6.
    [Fact]
    public void Build_DoesNotDependOnTheOrderOfTheBranches()
    {
        var branches = Crossing(35, Away(35).Line(LastLineMm));
        var expected = Build(branches);
        Assert.NotNull(expected);

        for (var turn = 0; turn < branches.Length; turn++)
        {
            JunctionBranch[] turned = [.. branches[turn..], .. branches[..turn]];

            Assert.Equal(HashOf(expected), HashOf(Build(turned)!));
            Assert.Equal(HashOf(expected), HashOf(Build([.. turned.Reverse()])!));
        }
    }

    // A stretch that goes nowhere has no way to follow, like a branch that ends on its node.
    [Fact]
    public void Build_StretchThatEndsWhereItStarts_Throws()
    {
        var branches = Crossing(90, Away(90).Line(LastLineMm));
        branches[^1] = branches[^1] with { Continuation = new[] { new JunctionStretch(branches[^1].End) } };

        Assert.Throws<ArgumentException>(() => Build(branches));
    }

    // A road of two lines in line that ends on another junction, beside one that ends before it or level with it.
    [Theory]
    [InlineData(8_000, true)]
    [InlineData(26_000, true)]
    [InlineData(8_000, false)]
    [InlineData(26_000, false)]
    public void Merge_ContinuationInLineToAnotherJunction_HasTheSameEdgesInBoth(int otherMm, bool splitIsFirst)
    {
        var stretches = Bent(-90, 12_000, new(0, ThroughAnArc: false), lastMm: 14_000);
        var nodes = SideBySide(0, splitIsFirst, stretches, otherMm);
        var start = nodes[splitIsFirst ? 0 : 1].Position;
        var moved = StretchesFrom(start, stretches);

        AssertSameChainFromBothEnds([.. nodes, FarTee(12, start, moved, Widest)], start, moved);
    }

    // Branches that stop before the other junction do not know how long the road is: they are not joined, though they
    // carry one segment, and each junction is the one it would be alone.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Merge_BranchesThatStopShortOfTheOtherJunction_AreNotJoined(bool bentIsFirst)
    {
        var stretches = Bent(-90, 12_000, new(TurnDegrees, ThroughAnArc: true), lastMm: 14_000);
        var nodes = SideBySide(0, bentIsFirst, stretches[..1], 20_000);
        var start = nodes[bentIsFirst ? 0 : 1].Position;
        var far = FarTee(12, start, StretchesFrom(start, stretches), Widest);
        far.Branches[^1] = far.Branches[^1] with { Continuation = default };

        var junctions = CompoundJunction.Merge([.. nodes, far], Shape, Limits);

        Assert.Equal(2, junctions.Length);
        Assert.NotNull(junctions[0].Pieces);
        Assert.Equal(Describe(Assert.Single(CompoundJunction.Merge(nodes, Shape, Limits))), Describe(junctions[0]));
        Assert.Equal(Describe(Assert.Single(CompoundJunction.Merge([far], Shape, Limits))), Describe(junctions[1]));
    }

    // Two crossings 6.9 m apart, closer than the distance that fuses them, joined by a line, an arc and a line. The road
    // bends between them, so they stay two while both cuts fit in it, and both draw the same chain.
    [Theory]
    [InlineData(TurnDegrees)]
    [InlineData(-TurnDegrees)]
    public void Merge_CloseCrossingsJoinedThroughACurve_StayTwoWithTheSameChain(double turnDegrees)
    {
        var chain = Bent(-90, FirstLineMm, new(turnDegrees, ThroughAnArc: true), lastMm: FirstLineMm);
        JunctionNode[] nodes = [TeeAt(10, new(X, 0), chain, Width), FarTee(12, X, chain, Width)];
        Assert.True(Apart(X, chain) < Limits.MinDistance.Between(Width, Width));

        AssertSameChainFromBothEnds(nodes, X, chain, pastMm: 3_000);
        Assert.Equal(CompoundJunction.Merge(nodes, Shape, Limits).Select(Describe), Reversed(nodes).Select(Describe));
    }

    // The same, with less road between them than the two cuts ask for, though each of them fits alone.
    [Theory]
    [InlineData(TurnDegrees)]
    [InlineData(-TurnDegrees)]
    public void Merge_ChainShorterThanBothCuts_OverlapsInBoth(double turnDegrees)
    {
        var chain = Bent(-90, 1_000, new(turnDegrees, ThroughAnArc: true), lastMm: 1_000);
        JunctionNode[] nodes = [TeeAt(10, new(X, 0), chain, Width), FarTee(12, X, chain, Width)];
        Assert.All(nodes, node => Assert.Null(Assert.Single(CompoundJunction.Merge([node], Shape, Limits)).Cause));

        var junctions = CompoundJunction.Merge(nodes, Shape, Limits);

        Assert.Equal(2, junctions.Length);
        Assert.All(junctions, AssertOverlaps);
        Assert.Equal(junctions.Select(Describe), Reversed(nodes).Select(Describe));
    }

    // CA-H079b3-4 (guard): the same two crossings as in the first test, joined by one line, are one junction.
    [Fact]
    public void Merge_CloseCrossingsJoinedByALine_AreFused()
    {
        var apart = Apart(X, Bent(-90, FirstLineMm, new(TurnDegrees, ThroughAnArc: true), lastMm: FirstLineMm));
        JunctionStretch[] line = [new(At(-90, apart))];

        var junction = Assert.Single(CompoundJunction.Merge(
            [TeeAt(10, new(X, 0), line, Width), TeeAt(12, new(line[0].End, 0), [new(X)], Width)], Shape, Limits));

        Assert.Null(junction.Cause);
    }

    // Two crossings fused by a short road between them, and a chain that goes round from one to the other: the platform
    // does not cover the chain, so it cannot be left out as the road between them is.
    [Fact]
    public void Merge_ChainBetweenNodesFusedByAnotherRoad_Overlaps()
    {
        var chain = StretchesOf(PathFrom(-90).Line(6_000).Arc(90).Arc(90).Line(6_000).Build());
        var other = chain[^1].End;
        JunctionNode[] nodes =
        [
            new(10, X, [new(1, At(180, FarMm), Width), new(2, other, Width), BranchAlong(Bending, chain, Width)]),
            new(11, other,
            [
                new(2, X, Width),
                new(3, Moved(At(0, FarMm), other), Width),
                BranchAlong(Bending, Backwards(X, chain), Width),
            ]),
        ];

        AssertOverlaps(Assert.Single(CompoundJunction.Merge(nodes, Shape, Limits)));
    }

    // A road that leaves a crossing and comes back to it: its two ends are two branches, and one name for both is not
    // valid. With a name each, the crossing is drawn (story 079b, a chain that comes back).
    [Fact]
    public void Merge_ChainBackToItsOwnCrossing_NeedsANameForEachEnd()
    {
        JunctionNode[] Loop(long otherEnd) =>
        [
            new(10, X,
            [
                new(1, At(180, FarMm), Width),
                BranchAlong(Bending, Bent(-45, 20_000, new(90, ThroughAnArc: true)), Width),
                BranchAlong(otherEnd, Bent(45, 20_000, new(-90, ThroughAnArc: true)), Width),
            ]),
        ];

        Assert.Throws<ArgumentException>(() => CompoundJunction.Merge(Loop(Bending), Shape, Limits));
        Assert.Null(Assert.Single(CompoundJunction.Merge(Loop(Unbent), Shape, Limits)).Cause);
    }

    // The same between two fused T: with one name the long way round is taken for a road between them, and overlaps
    // (Merge_ChainBetweenNodesFusedByAnotherRoad_Overlaps); with the name of its own first stretch at each end, it is not.
    [Fact]
    public void Merge_LongWayRoundBetweenFusedNodesWithANameForEachEnd_IsBuilt()
    {
        var other = At(0, 5_000);
        JunctionNode[] nodes =
        [
            new(10, X, [new(1, At(180, FarMm), Width), new(2, other, Width), new(Bending, At(-90, 30_000), Width)]),
            new(11, other,
            [
                new(2, X, Width),
                new(3, Moved(At(0, FarMm), other), Width),
                new(Unbent, Moved(At(-90, 30_000), other), Width),
            ]),
        ];

        var junction = Assert.Single(CompoundJunction.Merge(nodes, Shape, Limits));

        Assert.Null(junction.Cause);
        Assert.NotNull(junction.Pieces);
    }

    // A straight road ends on another junction; the one beside it goes past that junction and then bends. It would run
    // through the platform there without joining it, so the pair cannot be drawn.
    [Theory]
    [InlineData(TurnDegrees, true)]
    [InlineData(-TurnDegrees, true)]
    [InlineData(TurnDegrees, false)]
    [InlineData(-TurnDegrees, false)]
    public void Merge_RoadBesideAnotherThatPassesItsFarJunction_Overlaps(double turnDegrees, bool bentIsFirst)
    {
        const int StraightMm = 20_000;
        var nodes = SideBySide(0, bentIsFirst, Bent(-90, 30_000, new(turnDegrees, ThroughAnArc: true)), StraightMm);
        var start = nodes[bentIsFirst ? 1 : 0].Position;
        var end = Moved(At(-90, StraightMm), start);
        var far = TeeAt(12, new(end, 0), [new(start)], Widest);
        far.Branches[^1] = far.Branches[^1] with { SegmentId = Unbent };

        AssertOverlaps(CompoundJunction.Merge([.. nodes, far], Shape, Limits)[0]);
    }

    private static void AssertOverlaps(CompoundJunction junction)
    {
        Assert.Null(junction.Pieces);
        Assert.Equal(new JunctionCause(JunctionLimits.OverlapReason, 0, 0), junction.Cause);
    }

    private static int Apart(Mm2 start, JunctionStretch[] chain) =>
        (int)Math.Sqrt(StrokeNodesTests.DistanceSquared(start, chain[^1].End));

    private static JunctionPieces? Build(JunctionBranch[] branches) => JunctionBuilder.Build(Node, X, branches, Shape);

    // A positive turn goes towards +Z, towards B.
    private static StrokeNodesTests.Path Away(double degrees) => PathFrom(-degrees).Line(FirstLineMm).Arc(TurnDegrees);

    private static StrokeNodesTests.Path PathFrom(double headingDegrees) => new(X.X, X.Z, headingDegrees);

    private static JunctionBranch[] Crossing(double degrees, StrokeNodesTests.Path path) => Crossing(degrees, path.Build());

    private static JunctionBranch[] Crossing(double degrees, Stroke path) => Crossing(degrees, StretchesOf(path), Width);

    // B runs east through X; the other road comes in straight and leaves along the stretches.
    private static JunctionBranch[] Crossing(double degrees, JunctionStretch[] stretches, int width) =>
    [
        new(1, At(0, FarMm), width),
        new(2, At(180, FarMm), width),
        new(3, At(180 - degrees, FarMm), width),
        BranchAlong(Continued, stretches, width),
    ];

    private static JunctionStretch[] StretchesOf(Stroke path) =>
    [
        .. Enumerable.Range(0, path.Primitives.Length)
            .Select(i => new JunctionStretch(path.Points[i + 1].Position, path.Primitives[i].SagittaMm)),
    ];

    private static JunctionBranch BranchAlong(long id, JunctionStretch[] stretches, int width) =>
        new(id, stretches[0].End, width, stretches[0].SagittaMm) { Continuation = stretches.AsMemory(1) };

    // A turn made by an arc, or by none: the next line just leaves another way.
    private readonly record struct Bend(double Degrees, bool ThroughAnArc);

    // From X: a line, a bend and a line.
    private static JunctionStretch[] Bent(double headingDegrees, int firstMm, Bend bend, int lastMm = LastLineMm)
    {
        var first = PathFrom(headingDegrees).Line(firstMm);
        if (bend.ThroughAnArc)
        {
            return StretchesOf(first.Arc(bend.Degrees).Line(lastMm).Build());
        }

        var corner = first.Build().Points[1].Position;
        var last = new StrokeNodesTests.Path(corner.X, corner.Z, headingDegrees + bend.Degrees).Line(lastMm).Build();

        return [new(corner), new(last.Points[1].Position)];
    }

    private static JunctionStretch[] StretchesFrom(Mm2 start, JunctionStretch[] stretches) =>
        Array.ConvertAll(stretches, stretch => stretch with { End = Moved(stretch.End, start) });

    private static Mm2 Moved(Mm2 point, Mm2 start) => new(point.X + start.X - X.X, point.Z + start.Z - X.Z);

    // The chain walked from its other end.
    private static JunctionStretch[] Backwards(Mm2 start, JunctionStretch[] stretches) =>
    [
        .. Enumerable.Range(0, stretches.Length).Reverse()
            .Select(i => new JunctionStretch(i == 0 ? start : stretches[i - 1].End, -stretches[i].SagittaMm)),
    ];

    // A point of a road and the way the road takes there.
    private readonly record struct RoadPoint(Mm2 Position, double HeadingDegrees);

    // A T on the road, with the chain off it.
    private static JunctionNode TeeAt(long id, RoadPoint road, JunctionStretch[] chain, int width) => new(
        id,
        road.Position,
        [
            new((id * 10) + 1, Moved(At(road.HeadingDegrees, FarMm), road.Position), width),
            new((id * 10) + 2, Moved(At(road.HeadingDegrees + 180, FarMm), road.Position), width),
            BranchAlong(Bending, chain, width),
        ]);

    // The T at the end of a chain that starts there, square to its last line.
    private static JunctionNode FarTee(long id, Mm2 start, JunctionStretch[] chain, int width)
    {
        var (before, end) = (chain[^2].End, chain[^1].End);
        var heading = Math.Atan2(end.Z - before.Z, end.X - before.X) * 180 / Math.PI;

        return TeeAt(id, new(end, heading + 90), Backwards(start, chain), width);
    }

    // A T and an X 3 m apart on a road 4 m wide along the heading: the bent road and a straight one leave them side
    // by side. The stretches are given from X.
    private static JunctionNode[] SideBySide(double heading, bool bentIsFirst, JunctionStretch[] bent, int straightMm)
    {
        var other = At(heading, 3_000);
        JunctionBranch Off(bool isBent, Mm2 from) => isBent
            ? BranchAlong(Bending, StretchesFrom(from, bent), Widest)
            : new(Unbent, Moved(At(heading - 90, straightMm), from), Widest);

        return
        [
            new(10, X, [new(1, At(heading + 180, FarMm), Widest), new(2, other, Widest), Off(bentIsFirst, X)]),
            new(11, other,
            [
                new(2, X, Widest),
                new(3, Moved(At(heading, FarMm), other), Widest),
                Off(!bentIsFirst, other),
                new(102, Moved(At(heading + 90, FarMm), other), Widest),
            ]),
        ];
    }

    private static CompoundJunction[] Reversed(JunctionNode[] nodes) => CompoundJunction.Merge(
        [.. nodes.Reverse().Select(node => node with { Branches = [.. node.Branches.Reverse()] })],
        Shape,
        Limits);

    private static string Describe(CompoundJunction junction) =>
        $"{junction.Id} {junction.Cause} {(junction.Pieces is { } pieces ? HashOf(pieces) : 0)}";

    // Whether it was built.
    private static bool AssertOnItsAxisOrOverlaps(CompoundJunction junction, JunctionNode[] nodes)
    {
        if (junction.Pieces is not { } pieces)
        {
            Assert.Equal(JunctionLimits.OverlapReason, junction.Cause?.Reason);

            return false;
        }

        JunctionShapeTests.AssertPartition(pieces);
        foreach (var id in new[] { Bending, Unbent })
        {
            var node = nodes.Single(node => node.Branches.Any(branch => branch.SegmentId == id));
            var branch = node.Branches.Single(branch => branch.SegmentId == id);
            AssertStripFollows(pieces, id, AxisOf(node.Position, [new(branch.End, branch.SagittaMm), .. branch.Continuation.Span]), Widest);
        }

        return true;
    }

    // Every point of the border of the strip is within half a width of the axis, and the axis past the cut is in it.
    private static void AssertStripFollows(JunctionPieces pieces, long id, Mm2[] axis, int width)
    {
        const int StepMm = 200;
        var contour = ContourOf(pieces, JunctionPieceKind.Strip, id);
        for (var i = 0; i < contour.Length; i++)
        {
            foreach (var point in Along(contour[i], contour[(i + 1) % contour.Length], StepMm))
            {
                Assert.InRange(DistanceTo(axis, point), 0, (width / 2.0) + RoundingMm);
            }
        }

        var cut = pieces.Branches.ToArray().Single(branch => branch.Axis.SegmentId == id).Cut;
        var indices = pieces.Pieces.ToArray().Single(piece => piece.Kind == JunctionPieceKind.Strip && piece.Id == id).Contour;
        double walked = 0;
        for (var i = 1; i < axis.Length; i++)
        {
            foreach (var point in Along(axis[i - 1], axis[i], StepMm))
            {
                var at = walked + Math.Sqrt(StrokeNodesTests.DistanceSquared(axis[i - 1], point));
                if (at > cut + StepMm)
                {
                    Assert.True(JunctionOverlap.Contains(pieces.Vertices, indices, point), $"{point} is not in strip {id}");
                }
            }

            walked += Math.Sqrt(StrokeNodesTests.DistanceSquared(axis[i - 1], axis[i]));
        }
    }

    private static IEnumerable<Mm2> Along(Mm2 from, Mm2 to, int stepMm)
    {
        var length = Math.Sqrt(StrokeNodesTests.DistanceSquared(from, to));
        for (double at = 0; at < length - RoundingMm; at += stepMm)
        {
            yield return new(
                (int)Math.Round(from.X + ((to.X - from.X) * at / length)),
                (int)Math.Round(from.Z + ((to.Z - from.Z) * at / length)));
        }
    }

    // The points the two strips share, in canonical order.
    private static Mm2[] BorderOf(JunctionNode[] nodes)
    {
        var junction = Assert.Single(CompoundJunction.Merge(nodes, Shape, Limits));
        Assert.NotNull(junction.Pieces);
        Assert.True(AssertOnItsAxisOrOverlaps(junction, nodes));
        var shared = ContourOf(junction.Pieces, JunctionPieceKind.Strip, Bending)
            .Intersect(ContourOf(junction.Pieces, JunctionPieceKind.Strip, Unbent));

        return [.. shared.OrderBy(point => point.Z).ThenBy(point => point.X)];
    }

    // The strip of the chain in both junctions follows it and, but for its two square ends, has the same vertices.
    private static void AssertSameChainFromBothEnds(
        JunctionNode[] nodes, Mm2 start, JunctionStretch[] chain, int pastMm = 10_000)
    {
        var junctions = CompoundJunction.Merge(nodes, Shape, Limits);
        Assert.Equal(2, junctions.Length);
        Assert.All(junctions, junction => Assert.Null(junction.Cause));
        var width = nodes[^1].Branches[^1].WidthMm;
        var axis = AxisOf(start, chain);
        Assert.All(junctions, junction => JunctionShapeTests.AssertPartition(junction.Pieces!));
        AssertStripFollows(junctions[0].Pieces!, Bending, axis, width);
        AssertStripFollows(junctions[1].Pieces!, Bending, [.. axis.Reverse()], width);

        // Without a shared border each strip only lists its own cut, so the corners of both cuts are left out too.
        Mm2[] Between(CompoundJunction junction) =>
        [
            .. ContourOf(junction.Pieces!, JunctionPieceKind.Strip, Bending)
                .Where(point => IsPast(start, point, pastMm) && IsPast(chain[^1].End, point, pastMm))
                .OrderBy(point => point.Z).ThenBy(point => point.X),
        ];

        Assert.NotEmpty(Between(junctions[0]));
        Assert.Equal(Between(junctions[0]), Between(junctions[1]));
    }

    // Past any cut or shared border of the test, short of the first bend.
    private static bool IsPast(Mm2 node, Mm2 point, int pastMm) =>
        StrokeNodesTests.DistanceSquared(node, point) > (long)pastMm * pastMm;

    private static Mm2 At(double headingDegrees, int alongMm) =>
        PathFrom(headingDegrees).Line(alongMm).Build().Points[1].Position;

    private static long CutOf(JunctionPieces pieces) =>
        pieces.Branches.ToArray().Single(branch => branch.Axis.SegmentId == Continued).Cut;

    private static Mm2[] CutCorners(JunctionPieces pieces) =>
    [
        .. ContourOf(pieces, JunctionPieceKind.Strip, Continued)
            .Intersect(ContourOf(pieces, JunctionPieceKind.Platform, Node)),
    ];

    private static Mm2[] ContourOf(JunctionPieces pieces, JunctionPieceKind kind, long id)
    {
        var vertices = pieces.Vertices.ToArray();

        return [.. pieces.Pieces.ToArray().Single(piece => piece.Kind == kind && piece.Id == id)
            .Contour.ToArray().Select(index => vertices[index])];
    }

    private static Mm2[] AxisOf(Stroke path, int? upTo = null) =>
        AxisOf(path.Points[0].Position, StretchesOf(path)[..(upTo ?? path.Primitives.Length)]);

    private static Mm2[] AxisOf(Mm2 start, JunctionStretch[] stretches)
    {
        var axis = new List<Mm2> { start };
        foreach (var stretch in stretches)
        {
            var part = new Mm2[ArcSampling.ChordCount(axis[^1], stretch.End, stretch.SagittaMm) + 1];
            ArcSampling.WriteVertices(axis[^1], stretch.End, stretch.SagittaMm, part);
            axis.AddRange(part[1..]);
        }

        return [.. axis];
    }

    private static double LengthOf(Mm2[] axis) =>
        axis.Zip(axis.Skip(1), (from, to) => Math.Sqrt(StrokeNodesTests.DistanceSquared(from, to))).Sum();

    private static double DistanceTo(Mm2[] axis, Mm2 point) =>
        Math.Sqrt(AxisQueries.ClosestPointOnAxis(point, [new(Continued, axis)], int.MaxValue)!.Value.SquaredDistanceMm2);

    private static ulong HashOf(JunctionPieces pieces)
    {
        var writer = new CanonicalWriter();
        foreach (var vertex in pieces.Vertices)
        {
            writer.Write(vertex.X);
            writer.Write(vertex.Z);
        }

        foreach (var piece in pieces.Pieces)
        {
            writer.Write(piece.Id);
            writer.WriteCount(piece.Contour.Length);
            foreach (var index in piece.Contour)
            {
                writer.Write(index);
            }
        }

        return writer.ComputeHash();
    }
}
