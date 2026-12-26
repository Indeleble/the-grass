using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Content;
using Xunit;
using static TheGrass.Simulation.Tests.Geometry.JunctionCatalog;

namespace TheGrass.Simulation.Tests.Geometry;

// Story geometria-compartida 011: nearby junctions fused into one, stable identifiers and limits as causes.
// The junctions sit on a straight main road that runs eastwards from the catalogue node.
public class CompoundJunctionTests
{
    // union_ramas_max = 5 and separacion_nodos_min_m = 2, the initial values of the specification.
    private const int MaxBranches = 5;
    private const int MinNodeSpacingMm = 2_000;

    // What rounding both roads of a pair to the grid may add to their length.
    private const int PastMm = 3;

    // Read from data/ only once: the sweeps build thousands of junctions.
    private static readonly JunctionLimits LimitsOfData = ReadLimits();

    // CU-07: two T on opposite sides 3 m apart, 4 m wide.
    [Fact]
    public void Merge_TwoTeesThreeMetresApart_GivesOneJunctionOfFourBranches()
    {
        var junction = Assert.Single(Merge(Road(4_000, (0, [90]), (3_000, [270]))));

        Assert.Equal([10L, 11L], junction.NodeIds.ToArray());
        Assert.Equal(10L, junction.Id);
        Assert.Equal(4, junction.BranchCount);
        Assert.Null(junction.Cause);
        AssertOnePlatform(junction, strips: 4);
    }

    // CU-07: 10 m apart with 1.5 m branches they stay apart.
    [Fact]
    public void Merge_TwoNarrowTeesTenMetresApart_StaySeparate()
    {
        var junctions = Merge(Road(1_500, (0, [90]), (10_000, [270])));

        Assert.Equal([10L, 11L], junctions.Select(junction => junction.Id));
        Assert.All(junctions, junction => Assert.Equal(3, junction.BranchCount));
        Assert.All(junctions, junction => Assert.Null(junction.Cause));
        Assert.All(junctions, junction => AssertOnePlatform(junction, strips: 3));
    }

    // CU-07: a T and an X 2 m apart, all at right angles: two of the 4 m roads run on top of each other and
    // are absorbed into one wider carriageway, still one strip per segment.
    [Theory]
    [InlineData(new double[] { 90 }, new double[] { 90, 270 })]
    [InlineData(new double[] { 270 }, new double[] { 90, 270 })]
    [InlineData(new double[] { 90, 270 }, new double[] { 90 })]
    [InlineData(new double[] { 90, 270 }, new double[] { 270 })]
    public void Merge_TeeAndCrossTwoMetresApart_GivesOneJunctionOfFiveBranches(double[] west, double[] east)
    {
        var junction = Assert.Single(Merge(Road(4_000, (0, west), (2_000, east))));

        Assert.Equal(5, junction.BranchCount);
        Assert.Null(junction.Cause);
        AssertOnePlatform(junction, strips: 5);
    }

    // The two northward roads, 2 m apart, make one 6 m carriageway split down the middle.
    [Fact]
    public void Merge_ParallelRoadsOnTopOfEachOther_ShareTheMiddleLineOfAWiderCarriageway()
    {
        var pieces = Assert.Single(Merge(Road(4_000, (0, [90]), (2_000, [90, 270])))).Pieces;

        Assert.NotNull(pieces);
        var farZ = Node.Z - LengthMm;
        Assert.Equal(
            [Node.X - 2_000, Node.X + 1_000],
            StripPoints(pieces, 100).Where(point => point.Z == farZ).Select(point => point.X).Order());
        Assert.Equal(
            [Node.X + 1_000, Node.X + 4_000],
            StripPoints(pieces, 101).Where(point => point.Z == farZ).Select(point => point.X).Order());
    }

    // Any heading, skew and length: a T and an X whose parallel roads run on top of each other are built.
    [Trait("Category", "Slow")]
    [Fact]
    public void Merge_AnyOverlappingParallelRoads_AreAbsorbedWithoutOverlappingPieces()
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var random = new Random(7_007);
        var cases = new List<(int WidthMm, int ApartMm, int Skew, int Heading, int ShortMm, int LongMm)>();

        for (var round = 0; round < 1_500; round++)
        {
            var widthMm = widths[random.Next(widths.Length)];
            var apartMm = random.Next(MinNodeSpacingMm, 4_000);
            var skew = random.Next(60, 121);
            var offsetMm = apartMm * Math.Sin(skew * Math.PI / 180);
            if (offsetMm > widthMm - 10)
            {
                continue;
            }

            var heading = random.Next(0, 360);
            var shortMm = random.Next(10_000, 30_000);
            var longMm = random.Next(2) == 0 ? shortMm : random.Next(10_000, 30_000);
            cases.Add((widthMm, apartMm, skew, heading, shortMm, longMm));
        }

        Sweep.Check(cases, (drawn, _) =>
        {
            var (widthMm, apartMm, skew, heading, shortMm, longMm) = drawn;
            var nodes = TeeAndCross(heading, widthMm, apartMm, skew, (shortMm, longMm));
            var failure = Record.Exception(() =>
            {
                var junction = Assert.Single(Merge(nodes));
                Assert.Null(junction.Cause);
                AssertOnePlatform(junction, strips: 5);
                AssertCoversItsNodes(junction, nodes);
            });

            return failure is null
                ? null
                : $"width {widthMm}, {apartMm} apart, skew {skew}, heading {heading}, lengths {shortMm} {longMm}: "
                    + failure.Message;
        });

        Assert.True(cases.Count > 300, $"Only {cases.Count} overlapping pairs were tried.");
    }

    // Three T in a row with roads of any widths and lengths: a run of roads on top of each other. Whatever
    // cannot be absorbed says overlap; what is built never overlaps.
    [Trait("Category", "Slow")]
    [Fact]
    public void Merge_AnyRunOfRoadsOfMixedWidths_PartitionsOrSaysOverlap()
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var random = new Random(3_007);
        var absorbed = 0;
        var cases = new JunctionNode[1_500][];

        for (var round = 0; round < cases.Length; round++)
        {
            var nodes = cases[round] = Road(
                widths[random.Next(widths.Length)],
                (0, [90]), (random.Next(2_000, 3_000), [90]), (random.Next(4_000, 6_000), [90]));
            for (var i = 0; i < nodes.Length; i++)
            {
                var spur = nodes[i].Branches[^1];
                nodes[i].Branches[^1] = spur with
                {
                    End = new(spur.End.X, Node.Z - random.Next(8_000, 30_000)),
                    WidthMm = widths[random.Next(widths.Length)],
                };
            }
        }

        Sweep.Check(cases, (nodes, round) =>
        {
            var failure = Record.Exception(() =>
            {
                var junction = Assert.Single(Merge(nodes));
                if (junction.Pieces is not { } pieces)
                {
                    Assert.Equal("overlap", junction.Cause?.Reason);
                    return;
                }

                AssertOnePlatform(junction, strips: 5);
                AssertCoversItsNodes(junction, nodes);
                if (SharesABorder(pieces, 100, 101) || SharesABorder(pieces, 101, 102))
                {
                    Interlocked.Increment(ref absorbed);
                }
            });

            return failure is null ? null : $"round {round}: {failure.Message}";
        });

        Assert.True(absorbed > 200, $"Only {absorbed} runs were absorbed.");
    }

    // Roads that converge, however little, are not parallel: they still cover each other.
    [Trait("Category", "Slow")]
    [Fact]
    public void Merge_AnyConvergingRoads_StillSayOverlap()
    {
        var random = new Random(2_007);

        for (var round = 0; round < 300; round++)
        {
            var apartMm = random.Next(MinNodeSpacingMm, 3_500);
            var lean = random.Next(1, 301) / 10.0;
            var heading = random.Next(0, 360);
            var nodes = TeeAndCross(heading, 4_000, apartMm, 90, (20_000, 20_000), lean);
            var junction = Assert.Single(Merge(nodes));

            Assert.True(
                junction is { Pieces: null, Cause.Reason: "overlap" },
                $"{apartMm} apart, leaning {lean}, heading {heading}: {junction.Cause}");
        }
    }

    // Story herramientas-de-trazado 079b-6 (CA-H079b6-7), with no loose end: rounding both ends may turn two parallel
    // roads by 3 mm in all, and they still have the corner of the parallel ones, opening or closing.
    [Theory]
    [InlineData(4_000, 1)]
    [InlineData(4_000, 3)]
    [InlineData(20_000, 3)]
    public void Merge_RoadsParallelButForTheRounding_HaveTheCornerOfParallelOnes(int lengthMm, int offMm)
    {
        var parallel = PlatformBetween(SideBySide(lengthMm, 0));

        // Each has its own rounded corner with the road between the nodes, and both meet halfway.
        Assert.Contains(new(Node.X + 1_500, parallel.Max(point => point.Z)), parallel);
        foreach (var off in new[] { -offMm, offMm })
        {
            var corner = PlatformBetween(SideBySide(lengthMm, off));

            Assert.Equal(parallel.Length, corner.Length);
            foreach (var (point, expected) in corner.Zip(parallel))
            {
                Assert.InRange(point.X - expected.X, -2, 2);
                Assert.InRange(point.Z - expected.Z, -2, 2);
            }
        }
    }

    // CA-H079b6-8: past that they are two roads at an angle, closing or opening, but the platform still takes the whole
    // road between their nodes.
    [Theory]
    [InlineData(4_000, 4)]
    [InlineData(4_000, -4)]
    [InlineData(20_000, 4)]
    [InlineData(20_000, -4)]
    [InlineData(20_000, 700)]
    [InlineData(20_000, -700)]
    [InlineData(20_000, 3_600)]
    [InlineData(20_000, 7_300)]
    [InlineData(20_000, 11_500)]
    public void Merge_RoadsSideBySideAtAnAngle_CoverTheRoadBetweenTheirNodes(int lengthMm, int offMm)
    {
        var between = PlatformBetween(SideBySide(lengthMm, offMm));

        Assert.True(between.Length >= 2, $"{between.Length} vertices");
        Assert.All(between, point => Assert.InRange(point.Z, Node.Z - 1_500, Node.Z - 749));
    }

    // CU-15: crossroads 6 m apart with 1.5 m branches are one junction, over the maximum of branches.
    [Theory]
    [InlineData(2, 6)]
    [InlineData(3, 8)]
    public void Merge_NarrowCrossroadsSixMetresApart_ExceedTheBranches(int crossings, int branches)
    {
        var junction = Assert.Single(Merge(Crossroads(crossings, 6_000)));

        Assert.Equal(branches, junction.BranchCount);
        Assert.Equal(new JunctionCause("junction_branches", branches, MaxBranches), junction.Cause);
    }

    // CU-15: 10 m and 50 m apart they are three X.
    [Theory]
    [InlineData(10_000)]
    [InlineData(50_000)]
    public void Merge_NarrowCrossroadsFarEnough_StaySeparate(int apartMm)
    {
        var junctions = Merge(Crossroads(3, apartMm));

        Assert.Equal(3, junctions.Length);
        Assert.All(junctions, junction => Assert.Null(junction.Cause));
        Assert.All(junctions, junction => AssertOnePlatform(junction, strips: 4));
    }

    // CU-07: three alternate T within 5 m.
    [Fact]
    public void Merge_ThreeAlternateTeesWithinFiveMetres_GivesFiveBranches()
    {
        var junction = Assert.Single(Merge(Road(4_000, (0, [90]), (2_500, [270]), (5_000, [90]))));

        Assert.Equal(5, junction.BranchCount);
        Assert.Null(junction.Cause);
        AssertOnePlatform(junction, strips: 5);
    }

    // CU-07: four alternate T within 8 m are one junction of six branches.
    [Fact]
    public void Merge_FourAlternateTeesWithinEightMetres_ExceedsTheBranches()
    {
        var junction = Assert.Single(
            Merge(Road(4_000, (0, [90]), (2_667, [270]), (5_333, [90]), (8_000, [270]))));

        Assert.Equal(6, junction.BranchCount);
        Assert.Equal(new JunctionCause("junction_branches", 6, MaxBranches), junction.Cause);
    }

    // union_distancia_min_m: 10 m with 4 m branches and 8 m with 1.5 m ones; CA-95 with 3 m.
    [Theory]
    [InlineData(4_000, 9_999, 1)]
    [InlineData(4_000, 10_000, 2)]
    [InlineData(1_500, 7_999, 1)]
    [InlineData(1_500, 8_000, 2)]
    [InlineData(3_000, 8_000, 1)]
    [InlineData(3_000, 12_000, 2)]
    public void Merge_FusesOnlyBelowTheMinimumJunctionDistance(int widthMm, int apartMm, int expected)
    {
        Assert.Equal(expected, Merge(Road(widthMm, (0, [90]), (apartMm, [270]))).Length);
    }

    // A node of two branches is not a junction: it is never fused.
    [Fact]
    public void Merge_NodeOfTwoBranches_IsNotFused()
    {
        var junctions = Merge(Road(4_000, (0, [90]), (3_000, [])));

        Assert.Equal([10L, 11L], junctions.Select(junction => junction.Id));
    }

    [Fact]
    public void Merge_JunctionsWithoutARoadBetweenThem_AreNotFused()
    {
        var first = Road(4_000, (0, [90]))[0];
        var second = new JunctionNode(
            20,
            new(Node.X, Node.Z + 5_000),
            [.. first.Branches.Select(branch => branch with
            {
                SegmentId = branch.SegmentId + 500,
                End = new(branch.End.X, Node.Z + 5_000 + (Node.Z + 5_000 - branch.End.Z)),
            })]);

        Assert.Equal(2, Merge([first, second]).Length);
    }

    // CA-GEO011-4 across a fused junction: the angle is checked at every node.
    [Fact]
    public void Merge_NarrowAngleAtTheSecondNode_GivesItsCause()
    {
        var junction = Assert.Single(Merge(Road(2_000, (0, [90]), (3_000, [195]))));

        Assert.Equal("junction_angle", junction.Cause?.Reason);
    }

    // CA-GEO011-3.
    [Fact]
    public void Merge_Twice_GivesTheSamePieceIdentifiers()
    {
        var nodes = Road(4_000, (0, [90]), (3_000, [270]));

        Assert.Equal(PieceIds(Merge(nodes)), PieceIds(Merge(nodes)));
    }

    // CA-GEO011-3: provisional identifiers follow the position in the plan and come after every real one, so
    // that a fused junction keeps the identifier of the node that already exists.
    [Fact]
    public void ProvisionalId_FollowsThePositionInThePlan_AfterAnyExistingIdentifier()
    {
        var provisional = CompoundJunction.ProvisionalId(0);
        var nodes = Road(4_000, (0, [90]), (3_000, [270]));
        nodes[0] = nodes[0] with { Id = provisional };

        Assert.Equal(provisional + 1, CompoundJunction.ProvisionalId(1));
        Assert.True(provisional > int.MaxValue);
        Assert.Equal(11L, Assert.Single(Merge(nodes)).Id);
        Assert.Throws<ArgumentOutOfRangeException>(() => CompoundJunction.ProvisionalId(-1));
    }

    // Determinism: the order of the nodes and of their branches does not matter.
    [Fact]
    public void Merge_DoesNotDependOnTheOrderOfTheInput()
    {
        var nodes = Road(4_000, (0, [90]), (2_500, [270]), (5_000, [90]));
        var shuffled = nodes.Reverse()
            .Select(node => node with { Branches = [.. node.Branches.Reverse()] })
            .ToArray();

        Assert.Equal(Describe(Merge(nodes)), Describe(Merge(shuffled)));
    }

    // Any run of T along a road, at any angle and spacing: a partition round every node, or overlap.
    [Trait("Category", "Slow")]
    [Fact]
    public void Merge_AnyRunOfTees_PartitionsOrSaysOverlap()
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var random = new Random(11_011);
        var fused = 0;
        var cases = new (int WidthMm, (int AtMm, double[] Spurs)[] Stops)[600];

        for (var round = 0; round < cases.Length; round++)
        {
            var stops = new (int AtMm, double[] Spurs)[random.Next(2, 4)];
            var atMm = 0;
            for (var i = 0; i < stops.Length; i++)
            {
                var side = random.Next(2) * 180;
                stops[i] = (atMm, [side + random.Next(45, 136)]);
                atMm += random.Next(MinNodeSpacingMm, 9_000);
            }

            cases[round] = (widths[random.Next(widths.Length)], stops);
        }

        Sweep.Check(cases, (drawn, _) =>
        {
            var (widthMm, stops) = drawn;
            var failure = Record.Exception(() =>
            {
                var nodes = Road(widthMm, stops);
                foreach (var junction in Merge(nodes))
                {
                    if (junction.Pieces is not { } pieces)
                    {
                        Assert.Equal("overlap", junction.Cause?.Reason);
                        continue;
                    }

                    JunctionShapeTests.AssertPartition(pieces);
                    AssertCoversItsNodes(junction, nodes);
                    if (junction.NodeIds.Length > 1)
                    {
                        Interlocked.Increment(ref fused);
                    }
                }
            });

            return failure is null ? null : $"width {widthMm}: {Show(stops)}: {failure.Message}";
        });

        Assert.True(fused > 200, $"Only {fused} fused junctions were built.");
    }

    // I1 with two nodes joined by a straight or curved road in any direction, and any other branches: never
    // an exception, overlapping pieces or a node left out of its platform.
    [Trait("Category", "Slow")]
    [Fact]
    public void Merge_AnyTwoNodes_NeverThrowsNorOverlaps()
    {
        var random = new Random(1_111);

        for (var round = 0; round < 1_500; round++)
        {
            var nodes = RandomPair(random);
            var failure = Record.Exception(() =>
            {
                foreach (var junction in Merge(nodes))
                {
                    if (junction.Pieces is { } pieces)
                    {
                        JunctionShapeTests.AssertPartition(pieces);
                        AssertCoversItsNodes(junction, nodes);
                    }
                    else
                    {
                        Assert.NotNull(junction.Cause);
                    }
                }
            });

            Assert.True(failure is null, $"round {round}: {failure}");
        }
    }

    // CA-GEO018-1: segment 100 is absorbed at the junction of nodes 10 and 11 and ends on the T of node 12.
    // Whatever the length of the road it shares with, both junctions draw the same strip between their cuts.
    [Theory]
    [InlineData(20_000)]
    [InlineData(19_500)]
    [InlineData(12_000)]
    public void Merge_AbsorbedRoadToAnotherJunction_HasTheSameContourInBoth(int partnerLengthMm)
    {
        var nodes = Ladder(new(90, 4_000, 3_000, 90, 20_000, partnerLengthMm, PartnerJoins: false));

        AssertSameStretch(nodes, segmentId: 100);
    }

    // The road of the pair goes through the far junction without joining it: that cannot be built (TD-442).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Merge_PartnerPastTheFarJunction_Overlaps(bool mirrored)
    {
        var nodes = Ladder(new(90, 4_000, 3_000, 90, 20_000, 30_000, PartnerJoins: false));
        if (mirrored)
        {
            nodes = [.. nodes.Select(Mirrored)];
        }

        AssertPartnerOverlaps(nodes);
    }

    // CA-GEO018-1: both roads of the pair end on the far junction, which absorbs them too.
    [Fact]
    public void Merge_RoadsAbsorbedAtBothEnds_HaveTheSameContourInBoth()
    {
        var nodes = Ladder(new(90, 4_000, 3_000, 90, 20_000, 20_000, PartnerJoins: true));

        AssertSameStretch(nodes, segmentId: 100);
        AssertSameStretch(nodes, segmentId: 101);
    }

    // CA-GEO018-2: between the two cuts the cells of the strip are the same from either junction, and no cell
    // of the other road of the pair is among them.
    [Theory]
    [InlineData(20_000, false)]
    [InlineData(20_000, true)]
    public void Merge_AbsorbedRoadToAnotherJunction_GivesTheSameCellsInBoth(int partnerLengthMm, bool joins)
    {
        var nodes = Ladder(new(90, 4_000, 3_000, 90, 20_000, partnerLengthMm, joins));
        var junctions = Merge(nodes);
        var near = junctions[0].Pieces!;
        var far = junctions[1].Pieces!;
        var (north, south) = (CutPoints(far, 100).Max(p => p.Z), CutPoints(near, 100).Min(p => p.Z));

        var mine = CellsBetween(near, 100, north, south);

        Assert.NotEmpty(mine);
        Assert.Equal(mine, CellsBetween(far, 100, north, south));
        Assert.Empty(mine.Intersect(CellsBetween(near, 101, north, south)));
    }

    // The two cuts of the road do not fit in it: levelled with the road beside it, the near one goes past the core
    // that fuses crossings, so the far T stays apart and yet the two platforms would meet (TD-442).
    [Theory]
    [InlineData(30_000, false, false)]
    [InlineData(30_000, false, true)]
    [InlineData(17_000, false, false)]
    [InlineData(12_500, false, false)]
    [InlineData(17_000, true, false)]
    [InlineData(17_000, true, true)]
    public void Merge_LineBetweenCrossingsShorterThanBothCuts_OverlapsInBoth(
        int partnerLengthMm, bool joins, bool mirrored)
    {
        const int ApartMm = 17_000;
        var nodes = Ladder(new(90, 4_000, 5_000, 45, ApartMm, partnerLengthMm, joins));
        if (mirrored)
        {
            nodes = [.. nodes.Select(Mirrored)];
        }

        var (near, far) = AloneCuts(nodes)!.Value;
        Assert.InRange(near + far, ApartMm, 2 * ApartMm);

        AssertBothOverlap(nodes);
        AssertBothOverlap([.. nodes.Reverse()]);
    }

    // The far end is a bend, which may come close to a crossing (story herramientas-de-trazado 074), but not when the
    // road beside this one runs on into it: the two would cover each other.
    [Theory]
    [InlineData(30_000)]
    [InlineData(12_500)]
    public void Merge_BendCloserThanBothCutsBesideAnotherRoad_OverlapsInBoth(int partnerLengthMm)
    {
        const int ApartMm = 12_500;
        var nodes = WithABend(Ladder(new(90, 4_000, 5_000, 45, ApartMm, partnerLengthMm, PartnerJoins: false)));
        var (near, far) = AloneCuts(nodes)!.Value;
        Assert.InRange(near + far, ApartMm, 2 * ApartMm);

        AssertBothOverlap(nodes);
    }

    // CA-GEO018-4: any heading, width, skew and length, with the road of the pair ending free, short of or
    // past the far junction, or on it, and that one a crossing or a bend. Without room for the cuts each junction
    // has alone, both overlap; past the far junction there is no strip to draw; otherwise both draw the same one.
    [Trait("Category", "Slow")]
    [Fact]
    public void Merge_AnyTwoJunctionsSharingAnAbsorbedRoad_NeverDisagree()
    {
        const int Count = 600;
        const int Threads = 8;
        var random = new Random(18_018);
        var ladders = Enumerable.Range(0, Count).Select(i =>
        {
            var ladder = RandomLadder(random, joins: i % 3 == 0, sameLength: i % 3 == 1);

            return (Shape: ladder, Bends: !ladder.PartnerJoins && random.Next(4) == 0);
        }).ToArray();

        // Drawn in order before, so the threads change nothing but the time.
        var fits = new LadderFit?[Count];
        var failures = new string?[Count];
        Parallel.For(0, Count, new ParallelOptions { MaxDegreeOfParallelism = Threads }, i =>
        {
            var nodes = ladders[i].Bends ? WithABend(Ladder(ladders[i].Shape)) : Ladder(ladders[i].Shape);
            var junctions = Merge(nodes);
            fits[i] = FitOf(ladders[i].Shape, nodes, junctions);
            var failure = fits[i] is { } fit ? Record.Exception(() => AssertFits(fit, nodes, junctions)) : null;
            failures[i] = failure is null ? null : $"{ladders[i]} {fits[i]}: {failure.Message}";
        });

        var failed = failures.OfType<string>().ToArray();
        Assert.True(failed.Length == 0, $"{failed.Length}: {string.Join(Environment.NewLine, failed.Take(5))}");
        Assert.All(Enum.GetValues<LadderFit>(), fit => Assert.InRange(fits.Count(other => other == fit), 25, Count));
    }

    // Determinism with the far junction.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Merge_AbsorbedRoadToAnotherJunction_DoesNotDependOnTheOrderOfTheInput(bool joins)
    {
        var nodes = Ladder(new(90, 4_000, 3_000, 90, 20_000, 20_000, joins));
        var shuffled = nodes.Reverse()
            .Select(node => node with { Branches = [.. node.Branches.Reverse()] })
            .ToArray();

        Assert.Equal(Describe(Merge(nodes)), Describe(Merge(shuffled)));
    }

    // CU-07: two nodes closer than the minimum spacing are a cause; at exactly the spacing they are not.
    [Theory]
    [InlineData(1_000, true)]
    [InlineData(1_999, true)]
    [InlineData(2_000, false)]
    public void CheckNodeSpacing_CloserThanTheMinimum_GivesThePair(int apartMm, bool tooClose)
    {
        var cause = Limits().CheckNodeSpacing(Road(2_000, (0, [90]), (apartMm, [270])));

        Assert.Equal(tooClose ? new JunctionCause("node_spacing", 10, 11) : null, cause);
    }

    // CA-GEO011-4.
    [Theory]
    [InlineData(MaxBranches, false)]
    [InlineData(MaxBranches + 1, true)]
    public void CheckBranchCount_OverTheMaximum_GivesCountAndMaximum(int count, bool tooMany)
    {
        var cause = Limits().CheckBranchCount(count);

        Assert.Equal(tooMany ? new JunctionCause("junction_branches", count, MaxBranches) : null, cause);
    }

    // The curve of data/: 8 m with 1.5 m roads, 10 m with 4 m ones, level outside and linear between.
    [Theory]
    [InlineData(1_000, 1_000, 8_000)]
    [InlineData(1_500, 1_500, 8_000)]
    [InlineData(3_000, 3_000, 9_200)]
    [InlineData(4_000, 4_000, 10_000)]
    [InlineData(6_000, 6_000, 10_000)]
    [InlineData(1_500, 4_000, 9_000)]
    public void MinDistance_FollowsTheCurveOfData(int firstWidthMm, int secondWidthMm, long expectedMm)
    {
        Assert.Equal(expectedMm, Limits().MinDistance.Between(firstWidthMm, secondWidthMm));
    }

    internal static JunctionLimits Limits() => LimitsOfData;

    private static JunctionLimits ReadLimits() => new(
        new(
            IntegerAngle.FromDegrees(new Ratio(30, 1)),
            IntegerAngle.FromDegrees(new Ratio(20, 1)),
            NarrowRoadMaxWidthMm: 3_000,
            ToleranceMm: 1),
        MaxBranches,
        MinNodeSpacingMm,
        MinDistanceOfData());

    private static JunctionDistanceCurve MinDistanceOfData()
    {
        var table = (IContentTable<RoadJunctionParameters>)DataFolderTests.LoadBaseGame()
            .Tables[RoadJunctionBinding.Name];

        return table.Get(table.IdOf(RoadJunctionBinding.Name)).MinDistance;
    }

    private static CompoundJunction[] Merge(JunctionNode[] nodes) =>
        CompoundJunction.Merge(nodes, Shape, Limits());

    // Nodes 10, 11... eastwards along a main road, segments 1, 2... between them and 100, 101... off it.
    private static JunctionNode[] Road(int widthMm, params (int AtMm, double[] Spurs)[] stops)
    {
        var nodes = new JunctionNode[stops.Length];
        var spurId = 100;
        for (var i = 0; i < stops.Length; i++)
        {
            var position = new Mm2(Node.X + stops[i].AtMm, Node.Z);
            var west = i > 0 ? Node.X + stops[i - 1].AtMm : position.X - LengthMm;
            var east = i < stops.Length - 1 ? Node.X + stops[i + 1].AtMm : position.X + LengthMm;
            List<JunctionBranch> branches =
            [
                new(i + 1, new(west, Node.Z), widthMm),
                new(i + 2, new(east, Node.Z), widthMm),
            ];
            foreach (var bearing in stops[i].Spurs)
            {
                var end = At(bearing);
                branches.Add(new(spurId++, new(end.X + stops[i].AtMm, end.Z), widthMm));
            }

            nodes[i] = new(10 + i, position, [.. branches]);
        }

        return nodes;
    }

    // Two T of 1.5 m, 3 m apart, whose roads run north side by side: the one of the east ends that much farther east.
    private static JunctionNode[] SideBySide(int lengthMm, int offMm)
    {
        var nodes = Road(1_500, (0, [90]), (3_000, [90]));
        for (var i = 0; i < nodes.Length; i++)
        {
            var end = new Mm2(nodes[i].Position.X + (i * offMm), Node.Z - lengthMm);
            nodes[i].Branches[^1] = nodes[i].Branches[^1] with { End = end };
        }

        return nodes;
    }

    // The vertices of the platform between the inner edges of the two roads, from west to east.
    private static Mm2[] PlatformBetween(JunctionNode[] nodes)
    {
        var junction = Assert.Single(Merge(nodes));
        Assert.Null(junction.Cause);
        AssertOnePlatform(junction, strips: 4);
        var pieces = junction.Pieces!;
        var platform = pieces.Pieces.ToArray().Single(piece => piece.Kind == JunctionPieceKind.Platform);

        return [.. platform.Contour.ToArray().Select(index => pieces.Vertices[index])
            .Where(point => point.X >= Node.X + 700 && point.X <= Node.X + 2_800 && point.Z <= Node.Z && point.Z >= Node.Z - 1_500)
            .OrderBy(point => point.X)];
    }

    // A T (node 10) and an X (node 11) further along a main road that runs along the heading, with roads at
    // the skew to it: segment 100 off the T and 101 beside it, 102 on the other side of the X. The lean
    // turns the road of the T towards the one beside it.
    private static JunctionNode[] TeeAndCross(
        int heading, int widthMm, int apartMm, int skew, (int Tee, int Cross) lengths, double lean = 0)
    {
        var other = At(heading, apartMm);

        return
        [
            new(10, Node,
            [
                Straight(1, heading + 180, widthMm),
                new(2, other, widthMm),
                Straight(100, heading + skew - lean, widthMm, lengths.Tee),
            ]),
            new(11, other,
            [
                new(2, Node, widthMm),
                Moved(Straight(3, heading, widthMm), other),
                Moved(Straight(101, heading + skew, widthMm, lengths.Cross), other),
                Moved(Straight(102, heading + skew + 180, widthMm), other),
            ]),
        ];
    }

    // A road of 1.5 m that crosses others of the same width, evenly spaced.
    private static JunctionNode[] Crossroads(int count, int apartMm) => Road(
        1_500,
        Enumerable.Range(0, count).Select(i => (i * apartMm, new double[] { 90, 270 })).ToArray());

    private static JunctionBranch Moved(JunctionBranch branch, Mm2 from) => branch with
    {
        End = new(branch.End.X + from.X - Node.X, branch.End.Z + from.Z - Node.Z),
    };

    private static Mm2[] StripPoints(JunctionPieces pieces, long segmentId)
    {
        var strip = pieces.Pieces.ToArray()
            .Single(piece => piece.Kind == JunctionPieceKind.Strip && piece.Id == segmentId);

        return [.. strip.Contour.ToArray().Select(index => pieces.Vertices[index])];
    }

    private static bool SharesABorder(JunctionPieces pieces, long first, long second) =>
        StripPoints(pieces, first).Intersect(StripPoints(pieces, second)).Count() > 1;

    private static JunctionNode[] RandomPair(Random random)
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var apart = random.Next(MinNodeSpacingMm, 9_000);
        var other = At(random.Next(0, 360), apart);
        var sagitta = random.Next(2) * random.Next(-apart / 6, apart / 6);
        var shared = widths[random.Next(widths.Length)];
        var nodes = new JunctionNode[2];
        for (var n = 0; n < nodes.Length; n++)
        {
            var from = n == 0 ? Node : other;
            var to = n == 0 ? other : Node;
            List<JunctionBranch> branches = [new(1, to, shared, n == 0 ? sagitta : -sagitta)];
            var extra = random.Next(2, 4);
            for (var i = 0; i < extra; i++)
            {
                var end = At(random.Next(0, 360), random.Next(6_000, 30_000));
                var moved = new Mm2(end.X + from.X - Node.X, end.Z + from.Z - Node.Z);
                branches.Add(new((10 * (n + 1)) + i, moved, widths[random.Next(widths.Length)]));
            }

            nodes[n] = new(10 + n, from, [.. branches]);
        }

        return nodes;
    }

    // A node is inside when a ray eastwards from it crosses the outline an odd number of times.
    private static void AssertCoversItsNodes(CompoundJunction junction, JunctionNode[] nodes)
    {
        if (junction.NodeIds.Length < 2)
        {
            return;
        }

        var pieces = junction.Pieces!;
        var outline = pieces.Outline.ToArray().Select(index => pieces.Vertices[index]).ToArray();
        foreach (var node in nodes.Where(node => junction.NodeIds.Contains(node.Id)))
        {
            var point = node.Position;
            var crossings = outline.Where((a, i) =>
            {
                var b = outline[(i + 1) % outline.Length];

                return (a.Z > point.Z) != (b.Z > point.Z)
                    && a.X + ((double)(b.X - a.X) * (point.Z - a.Z) / (b.Z - a.Z)) > point.X;
            }).Count();

            Assert.True(crossings % 2 == 1, $"The platform leaves node {node.Id} out.");
        }
    }

    // One platform named after the junction and one strip per outer branch.
    private static void AssertOnePlatform(CompoundJunction junction, int strips)
    {
        var pieces = Assert.IsType<JunctionPieces>(junction.Pieces);
        var platform = Assert.Single(
            pieces.Pieces.ToArray(), piece => piece.Kind == JunctionPieceKind.Platform);

        Assert.Equal(junction.Id, platform.Id);
        Assert.Equal(strips + 1, pieces.Pieces.Length);
        JunctionShapeTests.AssertPartition(pieces);
    }

    private static (long Id, JunctionPieceKind Kind)[] PieceIds(CompoundJunction[] junctions) => junctions
        .SelectMany(junction => junction.Pieces!.Pieces.ToArray())
        .Select(piece => (piece.Id, piece.Kind))
        .ToArray();

    private static string[] Describe(CompoundJunction[] junctions) => junctions
        .Select(junction => string.Join(
            "|",
            junction.Id,
            junction.BranchCount,
            junction.Cause,
            string.Join(";", junction.Pieces!.Vertices.ToArray()),
            string.Join(
                ";",
                junction.Pieces.Pieces.ToArray()
                    .Select(piece => $"{piece.Id} {piece.Kind} {string.Join(",", piece.Contour.ToArray())}"))))
        .ToArray();

    // Nodes 10 and 11 are fused across the pair of parallel roads 100 and 101, which run along the heading,
    // 101 on the right. Road 100 ends on the T of node 12; 101 ends free or, joining, on node 13 beside it.
    private readonly record struct LadderShape(
        int Heading, int WidthMm, int ApartMm, int Skew, int LengthMm, int PartnerLengthMm, bool PartnerJoins);

    private enum LadderFit
    {
        SameStrip,
        PartnerGoesPast,
        NoRoomForBothCuts,
    }

    // One whose pair of roads touch.
    private static LadderShape RandomLadder(Random random, bool joins, bool sameLength)
    {
        int[] widths = [2_000, 3_000, 4_000];
        while (true)
        {
            var widthMm = widths[random.Next(widths.Length)];
            var apartMm = random.Next(MinNodeSpacingMm, 6_000);
            var skew = random.Next(35, 146);
            if (apartMm * Math.Sin(skew * Math.PI / 180) <= widthMm - 10)
            {
                var length = random.Next(6_000, 30_000);
                var partner = joins || sameLength ? length : random.Next(6_000, 35_000);

                return new(random.Next(0, 360), widthMm, apartMm, skew, length, partner, joins);
            }
        }
    }

    // What a ladder is, from the cuts each of its junctions has alone. Null when the far crossing is fused with the
    // near ones, one of the two cannot be drawn even alone or rounding to the grid decides.
    private static LadderFit? FitOf(LadderShape ladder, JunctionNode[] nodes, CompoundJunction[] junctions)
    {
        if (junctions.Length != 2 || AloneCuts(nodes) is not { } cuts)
        {
            return null;
        }

        var between = ladder.LengthMm - cuts.Near - cuts.Far;
        if (Math.Abs(between - PastMm) <= 1)
        {
            return null;
        }

        var beyondMm = (ladder.ApartMm * Math.Cos(ladder.Skew * Math.PI / 180))
            + ladder.PartnerLengthMm - ladder.LengthMm;

        return between < PastMm ? LadderFit.NoRoomForBothCuts
            : !ladder.PartnerJoins && beyondMm > PastMm ? LadderFit.PartnerGoesPast
            : LadderFit.SameStrip;
    }

    private static void AssertFits(LadderFit fit, JunctionNode[] nodes, CompoundJunction[] junctions)
    {
        switch (fit)
        {
            case LadderFit.NoRoomForBothCuts:
                AssertBothOverlap(junctions);
                break;
            case LadderFit.PartnerGoesPast:
                AssertOverlaps(junctions[0]);
                break;
            default:
                AssertSameStretch(nodes, junctions, segmentId: 100);
                break;
        }
    }

    private static JunctionNode[] Ladder(LadderShape shape)
    {
        var (heading, width) = (shape.Heading, shape.WidthMm);
        var second = At(heading - shape.Skew, shape.ApartMm);
        var third = At(heading, shape.LengthMm);
        var fourth = Moved(Straight(101, heading, width, shape.PartnerLengthMm), second).End;
        List<JunctionNode> nodes =
        [
            new(10, Node,
            [
                Straight(1, heading + 180 - shape.Skew, width),
                new(2, second, width),
                new(100, third, width),
            ]),
            new(11, second,
            [
                new(2, Node, width),
                Moved(Straight(3, heading - shape.Skew, width), second),
                new(101, fourth, width),
            ]),
            new(12, third,
            [
                new(100, Node, width),
                Moved(Straight(200, heading + 180 - shape.Skew, width), third),
                shape.PartnerJoins
                    ? new(4, fourth, width)
                    : Moved(Straight(201, heading - shape.Skew, width), third),
            ]),
        ];
        if (shape.PartnerJoins)
        {
            nodes.Add(new(13, fourth,
            [
                new(4, third, width),
                Moved(Straight(202, heading - shape.Skew, width), fourth),
                new(101, second, width),
            ]));
        }

        return [.. nodes];
    }

    // Only the junction where the pair starts knows that one of its roads goes through the other junction.
    private static void AssertPartnerOverlaps(JunctionNode[] nodes) => AssertOverlaps(Merge(nodes)[0]);

    private static void AssertOverlaps(CompoundJunction junction)
    {
        Assert.Null(junction.Pieces);
        Assert.Equal(new JunctionCause("overlap", 0, 0), junction.Cause);
    }

    private static void AssertBothOverlap(JunctionNode[] nodes) => AssertBothOverlap(Merge(nodes));

    private static void AssertBothOverlap(CompoundJunction[] junctions)
    {
        Assert.Equal(2, junctions.Length);
        Assert.All(junctions, AssertOverlaps);
    }

    // Where each of the two junctions of a ladder cuts segment 100 when the other one is not there. Null when one of
    // them cannot be drawn.
    private static (long Near, long Far)? AloneCuts(JunctionNode[] nodes)
    {
        long? CutOf(JunctionNode[] alone) => Assert.Single(Merge(alone)).Pieces?.Branches.ToArray()
            .Single(branch => branch.Axis.SegmentId == 100).Cut;

        return CutOf([.. nodes.Where(node => node.Id < 12)]) is { } near
            && CutOf([.. nodes.Where(node => node.Id >= 12)]) is { } far
            ? (near, far)
            : null;
    }

    // The T at the far end of segment 100 without the road that leaves it across the one beside it.
    private static JunctionNode[] WithABend(JunctionNode[] ladder) => [.. ladder.Select(node => node.Id == 12
        ? node with { Branches = [.. node.Branches.Where(branch => branch.SegmentId != 201)] }
        : node)];

    // Seen in a mirror along the X axis of the grid: what was on the left is on the right.
    private static JunctionNode Mirrored(JunctionNode node) => node with
    {
        Position = Mirrored(node.Position),
        Branches = [.. node.Branches.Select(branch => branch with
        {
            End = Mirrored(branch.End),
            SagittaMm = -branch.SagittaMm,
        })],
    };

    private static Mm2 Mirrored(Mm2 point) => new((2 * Node.X) - point.X, point.Z);

    // Between the cuts of its two junctions the strip of the segment has the very same vertices in both.
    private static void AssertSameStretch(JunctionNode[] nodes, long segmentId) =>
        AssertSameStretch(nodes, Merge(nodes), segmentId);

    private static void AssertSameStretch(JunctionNode[] nodes, CompoundJunction[] junctions, long segmentId)
    {
        Assert.Equal(2, junctions.Length);
        Assert.All(junctions, junction => Assert.Null(junction.Cause));
        Assert.All(junctions, junction => JunctionShapeTests.AssertPartition(junction.Pieces!));
        var near = junctions[0].Pieces!;
        var far = junctions[1].Pieces!;
        var from = nodes[0].Position;
        var to = nodes[0].Branches.Concat(nodes[1].Branches).First(branch => branch.SegmentId == segmentId).End;

        double Along(Mm2 point) =>
            (((double)(point.X - from.X) * (to.X - from.X)) + ((double)(point.Z - from.Z) * (to.Z - from.Z)))
            / Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Z - from.Z, 2));

        var first = CutPoints(near, segmentId).Min(Along);
        var last = CutPoints(far, segmentId).Max(Along);

        Mm2[] Stretch(JunctionPieces pieces) => StripPoints(pieces, segmentId)
            .Where(point => Along(point) >= first - 2 && Along(point) <= last + 2)
            .OrderBy(point => point.Z)
            .ThenBy(point => point.X)
            .ToArray();

        Assert.Equal(Stretch(near), Stretch(far));
    }

    // Where a strip meets its platform.
    private static Mm2[] CutPoints(JunctionPieces pieces, long segmentId)
    {
        var platform = pieces.Pieces.ToArray().Single(piece => piece.Kind == JunctionPieceKind.Platform);
        var round = platform.Contour.ToArray().Select(index => pieces.Vertices[index]);

        return [.. StripPoints(pieces, segmentId).Intersect(round)];
    }

    // The cells of a strip with their centre from one Z to another.
    private static GridCell[] CellsBetween(JunctionPieces pieces, long segmentId, int north, int south)
    {
        const int Cells = 1_000;
        const int Side = GridResolve.CellSizeMm;

        return GridResolve.ShapeCells(StripPoints(pieces, segmentId), Cells, Cells)
            .Where(run => (run.Row * Side) + (Side / 2) > north && (run.Row * Side) + (Side / 2) < south)
            .SelectMany(run => Enumerable.Range(run.FirstX, run.LastX - run.FirstX + 1)
                .Select(x => new GridCell(x, run.Row)))
            .ToArray();
    }

    private static string Show((int AtMm, double[] Spurs)[] stops) =>
        string.Join("; ", stops.Select(stop => $"{stop.AtMm} at {string.Join(",", stop.Spurs)}"));
}
