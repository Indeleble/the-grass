using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using Xunit;
using static TheGrass.Simulation.Tests.Geometry.JunctionCatalog;

namespace TheGrass.Simulation.Tests.Geometry;

// Story geometria-compartida 010: the junction of one node.
public class JunctionShapeTests
{
    public static TheoryData<string> CaseNames => new(Names);

    // CA-GEO010-1 (I9): simple anticlockwise pieces inside a simple border of the very same area.
    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Build_PiecesPartitionTheOutline(string name)
    {
        AssertPartition(Build(name));
    }

    // CA-GEO010-2.
    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Build_UsesEachInteriorEdgeTwiceInOppositeWays(string name)
    {
        var junction = Build(name);
        var edges = EdgesOf(junction);
        var outline = Edges(junction.Outline.ToArray()).ToHashSet();

        Assert.Equal(edges.Count, edges.Distinct().Count());
        Assert.All(edges, edge => Assert.NotEqual(outline.Contains(edge), edges.Contains((edge.To, edge.From))));
        Assert.All(outline, edge => Assert.Contains(edge, edges));
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Build_HasOneStripPerBranch_InIdentifierOrder(string name)
    {
        var pieces = Build(name).Pieces.ToArray();

        Assert.Equal(
            Get(name).Select(branch => branch.SegmentId).Order(),
            pieces.Where(piece => piece.Kind == JunctionPieceKind.Strip).Select(piece => piece.Id));
        Assert.All(
            pieces.Where(piece => piece.Kind == JunctionPieceKind.Platform),
            piece => Assert.Equal(NodeId, piece.Id));
        Assert.Equal(pieces.OrderBy(piece => piece.Id).ThenBy(piece => piece.Kind), pieces);
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Build_StartsEachContourAtItsLowestVertex(string name)
    {
        var junction = Build(name);
        var vertices = junction.Vertices.ToArray();
        var contours = junction.Pieces.ToArray().Select(piece => piece.Contour.ToArray())
            .Append(junction.Outline.ToArray());

        Assert.All(contours, contour => Assert.Equal(
            contour.Select(index => vertices[index]).OrderBy(v => v.Z).ThenBy(v => v.X).First(),
            vertices[contour[0]]));
    }

    // CA-GEO010-3.
    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Build_DoesNotDependOnTheOrderOfTheBranches(string name)
    {
        var branches = Get(name);
        var expected = Serialise(Build(branches));

        for (var turn = 0; turn < branches.Length; turn++)
        {
            JunctionBranch[] turned = [.. branches[turn..], .. branches[..turn]];

            Assert.Equal(expected, Serialise(Build(turned)));
            Assert.Equal(expected, Serialise(Build([.. turned.Reverse()])));
        }
    }

    // Determinism: the same hash of the pieces from two constructions.
    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Build_Twice_GivesTheSameHash(string name)
    {
        Assert.Equal(HashOf(Build(name)), HashOf(Build(name)));
    }

    // A crossing of two 2 m roads: the corner starts 1 m out and its tangent adds the 2 m radius.
    [Fact]
    public void Build_Crossing_CutsEachStripWhereItsCornersEnd()
    {
        var junction = Build("X");

        Assert.Equal(
            [new(3_000, -1_000), new(3_000, 1_000), new(LengthMm, -1_000), new(LengthMm, 1_000)],
            StripVertices(junction, 1));
    }

    // At 45 degrees the radius would need a 4.83 m tangent: it stops at 3 m past the corner, 2.414 m out.
    [Fact]
    public void Build_SharpCorner_KeepsTheTangentWithinItsMaximum()
    {
        var junction = Build("X at 45");
        var nearest = StripVertices(junction, 1).Min(vertex => vertex.X);

        Assert.InRange(nearest, 5_413, 5_415);
    }

    [Fact]
    public void Build_StraightRoadOfOneWidth_HasNoPlatform()
    {
        var pieces = Build("line").Pieces.ToArray();

        Assert.Equal([JunctionPieceKind.Strip, JunctionPieceKind.Strip], pieces.Select(piece => piece.Kind));
    }

    [Theory]
    [InlineData(2_000, 2_000)]
    [InlineData(4_000, 1_500)]
    [InlineData(1_500, 4_000)]
    [InlineData(4_000, 4_000)]
    public void Build_SideRoadAtAnyAllowedAngle_StillPartitions(int mainWidthMm, int sideWidthMm)
    {
        for (var bearing = 30; bearing <= 150; bearing++)
        {
            AssertPartition(Build(
            [
                Straight(1, 0, mainWidthMm),
                Straight(2, 180, mainWidthMm),
                Straight(3, bearing, sideWidthMm),
            ]));
        }
    }

    [Theory]
    [InlineData(2_000, 2_000)]
    [InlineData(4_000, 1_500)]
    public void Build_BendAtAnyAllowedAngle_StillPartitions(int firstWidthMm, int secondWidthMm)
    {
        for (var bearing = 30; bearing <= 330; bearing++)
        {
            AssertPartition(Build([Straight(1, 0, firstWidthMm), Straight(2, bearing, secondWidthMm)]));
        }
    }

    // Any junction within the limits of the specification: up to five branches, 30 degrees or more apart
    // (20 between narrow roads), of any width from 1.5 to 4 m.
    [Trait("Category", "Slow")]
    [Fact]
    public void Build_AnyJunctionWithinTheLimits_Partitions()
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var random = new Random(20_261_208);
        var built = 0;

        while (built < 500)
        {
            var branches = RandomBranches(random, widths);
            if (Limits().CheckAngles(Node, branches) is not null)
            {
                continue;
            }

            built++;
            try
            {
                AssertPartition(Build(branches));
            }
            catch (Exception failure)
            {
                Assert.Fail($"{string.Join("; ", branches)}: {failure.Message}");
            }
        }
    }

    private static JunctionBranch[] RandomBranches(Random random, int[] widths)
    {
        var branches = new JunctionBranch[random.Next(2, 6)];
        for (var i = 0; i < branches.Length; i++)
        {
            var id = random.Next(1, 1_000) * 10 + i;
            branches[i] = Straight(id, random.Next(0, 360), widths[random.Next(widths.Length)], 40_000);
        }

        return branches;
    }

    // 345 and 165 degrees on the grid are in line but for the rounding of their ends.
    [Fact]
    public void Build_RoadInLineButForTheRounding_HasNoPlatform()
    {
        var junction = Build([Straight(1, 345, 1_500, 35_127), Straight(2, 165, 1_500, 18_210)]);

        Assert.Equal(
            [JunctionPieceKind.Strip, JunctionPieceKind.Strip],
            junction.Pieces.ToArray().Select(piece => piece.Kind));
        AssertPartition(junction);
    }

    // Bends too slight for a corner, and slight ones that still have one, down to widths a millimetre apart.
    [Theory]
    [InlineData(1_500, 1_500)]
    [InlineData(4_000, 4_000)]
    [InlineData(2_000, 2_001)]
    [InlineData(4_000, 1_500)]
    public void Build_AlmostStraightRoad_Partitions(int firstWidthMm, int secondWidthMm)
    {
        for (var offMm = -400; offMm <= 400; offMm++)
        {
            foreach (var lengthMm in (int[])[3_700, 35_000])
            {
                var behind = At(196, lengthMm);

                AssertPartition(Build(
                [
                    Straight(1, 16, firstWidthMm, 30_000),
                    new JunctionBranch(2, new(behind.X, behind.Z + offMm), secondWidthMm),
                ]));
            }
        }
    }

    // I1: the ghost also draws junctions over the limits, which must never throw.
    [Trait("Category", "Slow")]
    [Fact]
    public void Build_AnyJunctionAtAll_NeverThrows()
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var random = new Random(1_208);

        var cases = new JunctionBranch[3_000][];
        for (var round = 0; round < cases.Length; round++)
        {
            var branches = cases[round] = new JunctionBranch[random.Next(2, 6)];
            for (var i = 0; i < branches.Length; i++)
            {
                branches[i] = Straight(
                    i + 1, random.Next(0, 360), widths[random.Next(widths.Length)], random.Next(1_000, 40_000));
            }
        }

        Sweep.Check(cases, (branches, _) => FailureOfBuilding(branches));
    }

    // Null when the junction is not built, or its pieces are a partition.
    private static string? FailureOfBuilding(JunctionBranch[] branches)
    {
        var failure = Record.Exception(() =>
        {
            if (JunctionBuilder.Build(NodeId, Node, branches, Shape) is { } junction)
            {
                AssertPartition(junction);
            }
        });

        return failure is null ? null : $"{string.Join("; ", branches)}: {failure}";
    }

    // A road across a gentle curve at an angle, on either side of it. Tight curves are only covered at the
    // right angle of CU-03.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(20_000, 2_000, 2_000)]
    [InlineData(20_000, 4_000, 1_500)]
    [InlineData(50_000, 2_000, 1_500)]
    [InlineData(50_000, 4_000, 4_000)]
    public void Build_ObliqueRoadOnAGentleCurve_Partitions(int radiusMm, int curveWidthMm, int sideWidthMm)
    {
        var turn = 10_000.0 / radiusMm;
        var sagitta = (int)Math.Round(radiusMm * (1 - Math.Cos(turn / 2)));
        var east = (int)Math.Round(radiusMm * Math.Sin(turn));
        var north = (int)Math.Round(radiusMm * (1 - Math.Cos(turn)));

        foreach (var bearing in Enumerable.Range(40, 101).Concat(Enumerable.Range(220, 101)))
        {
            AssertPartition(Build(
            [
                new(1, new(Node.X + east, Node.Z - north), curveWidthMm, -sagitta),
                new(2, new(Node.X - east, Node.Z - north), curveWidthMm, sagitta),
                Straight(3, bearing, sideWidthMm, 10_000),
            ]));
        }
    }

    // TD-210: a road at an angle inside or outside a tight curve may run back into it further out. Then there
    // are no pieces and the reason is overlap; when the two surfaces part within 6 m there are always pieces.
    [Trait("Category", "Slow")]
    [Fact]
    public void Build_RoadAtAnAngleOnATightCurve_PartitionsOrSaysOverlap()
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var random = new Random(210);

        var cases = new (int RadiusMm, int CurveWidthMm, int SideWidthMm, int Bearing, int LengthMm)[900];
        for (var round = 0; round < cases.Length; round++)
        {
            var radiusMm = random.Next(5_500, 10_001);
            var curveWidthMm = widths[random.Next(widths.Length)];
            var sideWidthMm = widths[random.Next(widths.Length)];
            var bearing = random.Next(30, 151) + (random.Next(2) * 180);
            cases[round] = (radiusMm, curveWidthMm, sideWidthMm, bearing, random.Next(8_000, 20_000));
        }

        Sweep.Check(cases, (drawn, _) =>
        {
            var (radiusMm, curveWidthMm, sideWidthMm, bearing, lengthMm) = drawn;
            var branches = OnQuarterCircles(radiusMm, curveWidthMm, Straight(3, bearing, sideWidthMm, lengthMm));
            var parts = LastTouchMm(radiusMm, (curveWidthMm + sideWidthMm) / 2, bearing, lengthMm) < 6_000;

            var failure = Record.Exception(() =>
            {
                var (junction, reason) = JunctionBuilder.BuildOrReason(NodeId, Node, branches, Shape);
                AssertPartitionOrOverlap(junction, reason, parts);
            });

            return failure is null
                ? null
                : $"r={radiusMm} curve={curveWidthMm} side={sideWidthMm} at {bearing}, {lengthMm}: {failure.Message}";
        });
    }

    private static void AssertPartitionOrOverlap(JunctionPieces? junction, string? reason, bool parts)
    {
        if (junction is null)
        {
            Assert.False(parts, "The surfaces part early, so the platform fits.");
            Assert.Equal("overlap", reason);

            return;
        }

        Assert.Null(reason);
        AssertPartition(junction);
    }

    // TD-211.
    [Theory]
    [InlineData(0, "junction_angle")]
    [InlineData(5, "overlap")]
    public void Build_PlatformThatDoesNotFit_SaysWhy(double second, string expected)
    {
        JunctionBranch[] branches = [Straight(1, 0, 2_000), Straight(2, second, 2_000), Straight(3, 180, 2_000)];

        var (junction, reason) = JunctionBuilder.BuildOrReason(NodeId, Node, branches, Shape);
        Assert.Null(junction);
        Assert.Equal(expected, reason);
    }

    // I1 with curves, which may even cross each other further out: never an exception nor overlapping pieces.
    [Trait("Category", "Slow")]
    [Fact]
    public void Build_AnyCurvedJunction_NeverThrowsNorOverlaps()
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var random = new Random(812);

        var cases = new JunctionBranch[3_000][];
        for (var round = 0; round < cases.Length; round++)
        {
            var branches = cases[round] = new JunctionBranch[random.Next(2, 6)];
            for (var i = 0; i < branches.Length; i++)
            {
                var length = random.Next(3_000, 30_000);
                branches[i] = new(
                    i + 1,
                    At(random.Next(0, 360), length),
                    widths[random.Next(widths.Length)],
                    random.Next(-length / 5, length / 5));
            }
        }

        Sweep.Check(cases, (branches, _) => FailureOfBuilding(branches));
    }

    // I1: never an exception nor a degenerate shape.
    [Theory]
    [InlineData(0, 90, 2_000)]
    [InlineData(0, 5, LengthMm)]
    [InlineData(0, 0, LengthMm)]
    public void Build_PlatformThatDoesNotFit_GivesNothing(double first, double second, int lengthMm)
    {
        JunctionBranch[] branches =
        [
            Straight(1, first, 2_000, lengthMm),
            Straight(2, second, 2_000, lengthMm + 1_000),
            Straight(3, 180, 2_000),
        ];

        Assert.Null(JunctionBuilder.Build(NodeId, Node, branches, Shape));
    }

    // CA-GEO010-4.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Build_FewerThanTwoBranches_Throws(int count)
    {
        var branches = Get("T")[..count];

        Assert.Throws<ArgumentException>(() => JunctionBuilder.Build(NodeId, Node, branches, Shape));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2_000)]
    public void Build_WidthNotPositive_Throws(int widthMm)
    {
        JunctionBranch[] branches = [Straight(1, 0, 2_000), Straight(2, 90, widthMm)];

        Assert.Throws<ArgumentException>(() => JunctionBuilder.Build(NodeId, Node, branches, Shape));
    }

    [Fact]
    public void Build_TwoBranchesOfOneSegment_Throws()
    {
        JunctionBranch[] branches = [Straight(1, 0, 2_000), Straight(1, 90, 2_000)];

        Assert.Throws<ArgumentException>(() => JunctionBuilder.Build(NodeId, Node, branches, Shape));
    }

    // TD-156: no branch end on the millimetre grid is at exactly the limit, so the limit allows for it.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(30, 4_000, 2_000)]
    [InlineData(30, 4_000, LengthMm)]
    [InlineData(20, 3_000, 2_000)]
    [InlineData(20, 3_000, LengthMm)]
    public void CheckAngles_BranchesPlacedAtTheLimit_AreAllowedAtAnyBearing(
        int degrees, int widthMm, int lengthMm)
    {
        for (var bearing = 0; bearing < 360; bearing++)
        {
            JunctionBranch[] branches =
            [
                Straight(1, bearing, widthMm, lengthMm),
                Straight(2, bearing + degrees, widthMm, lengthMm),
            ];

            Assert.Null(Limits().CheckAngles(Node, branches));
        }
    }

    [Theory]
    [InlineData(29.8, 4_000, 4_000)]
    [InlineData(19.8, 3_000, 3_000)]
    [InlineData(25, 3_001, 2_000)]
    [InlineData(25, 2_000, 3_001)]
    [InlineData(0, 2_000, 2_000)]
    public void CheckAngles_BelowTheLimit_GivesThePair(double degrees, int firstWidthMm, int secondWidthMm)
    {
        JunctionBranch[] branches =
        [
            Straight(7, degrees, secondWidthMm),
            Straight(5, 180, 2_000),
            Straight(3, 0, firstWidthMm),
        ];

        Assert.Equal(new JunctionCause("junction_angle", 3, 7), Limits().CheckAngles(Node, branches));
    }

    // CU-08: the limits take the tangent of the curve at the node, 0 degrees here, not its chord at 45.
    [Fact]
    public void CheckAngles_CurvedBranch_IsMeasuredAlongItsTangent()
    {
        var curve = Get("CU-03 radius 10 inside")[0];

        Assert.Null(Limits().CheckAngles(Node, [curve, Straight(2, 60, 4_000)]));
        Assert.Equal(
            new JunctionCause("junction_angle", 1, 2),
            Limits().CheckAngles(Node, [curve, Straight(2, 25, 4_000)]));
    }

    private static JunctionLimits Limits() => CompoundJunctionTests.Limits();

    // The road along a circle of the catalogue, a quarter of a turn each way, and one more branch.
    private static JunctionBranch[] OnQuarterCircles(int radiusMm, int widthMm, JunctionBranch side)
    {
        var sagitta = (int)Math.Round(radiusMm * (1 - Math.Cos(Math.PI / 4)));

        return
        [
            new(1, new(Node.X + radiusMm, Node.Z - radiusMm), widthMm, -sagitta),
            new(2, new(Node.X - radiusMm, Node.Z - radiusMm), widthMm, sagitta),
            side,
        ];
    }

    // How far along the straight road its axis is still closer than separationMm to the curved one.
    private static int LastTouchMm(int radiusMm, int separationMm, int bearing, int lengthMm)
    {
        var radians = bearing * Math.PI / 180;
        var last = 0;
        for (var along = 0; along <= lengthMm; along += 50)
        {
            // North of the node, and mirrored to the eastern quarter whose centre is (0, radius).
            var east = Math.Abs(along * Math.Cos(radians));
            var north = (along * Math.Sin(radians)) - radiusMm;
            var distance = north <= 0
                ? Math.Abs(Math.Sqrt((east * east) + (north * north)) - radiusMm)
                : Math.Sqrt(((east - radiusMm) * (east - radiusMm)) + (north * north));
            if (distance < separationMm)
            {
                last = along;
            }
        }

        return last;
    }

    private static List<(int From, int To)> Edges(int[] contour) =>
        contour.Select((from, i) => (from, contour[(i + 1) % contour.Length])).ToList();

    private static List<(int From, int To)> EdgesOf(JunctionPieces junction) =>
        junction.Pieces.ToArray().SelectMany(piece => Edges(piece.Contour.ToArray())).ToList();

    private static Mm2[] StripVertices(JunctionPieces junction, long segmentId)
    {
        var vertices = junction.Vertices.ToArray();
        var strip = junction.Pieces.ToArray()
            .Single(piece => piece.Kind == JunctionPieceKind.Strip && piece.Id == segmentId);

        return strip.Contour.ToArray()
            .Select(index => new Mm2(vertices[index].X - Node.X, vertices[index].Z - Node.Z))
            .OrderBy(v => v.X).ThenBy(v => v.Z)
            .ToArray();
    }

    internal static void AssertPartition(JunctionPieces junction)
    {
        var vertices = junction.Vertices.ToArray();
        var outline = junction.Outline.ToArray().Select(index => vertices[index]).ToArray();
        long sum = 0;

        Assert.Equal(vertices.Length, vertices.Distinct().Count());
        foreach (var piece in junction.Pieces)
        {
            var polygon = piece.Contour.ToArray().Select(index => vertices[index]).ToArray();
            AssertSimpleAndAnticlockwise(polygon);
            sum += TwiceArea(polygon);
        }

        // One single loop: a border in two would repeat the vertices of one of them.
        Assert.Equal(outline.Length, outline.Distinct().Count());
        AssertSimpleAndAnticlockwise(outline);
        Assert.Equal(TwiceArea(outline), sum);
    }

    // Positive when the contour goes anticlockwise on the map, where south is +Z.
    private static long TwiceArea(Mm2[] polygon)
    {
        long twice = 0;
        for (var i = 1; i < polygon.Length - 1; i++)
        {
            twice -= (((long)polygon[i].X - polygon[0].X) * ((long)polygon[i + 1].Z - polygon[0].Z))
                - (((long)polygon[i].Z - polygon[0].Z) * ((long)polygon[i + 1].X - polygon[0].X));
        }

        return twice;
    }

    private static void AssertSimpleAndAnticlockwise(Mm2[] polygon)
    {
        Assert.True(polygon.Length >= 3, "A polygon has at least three vertices.");
        Assert.True(TwiceArea(polygon) > 0, "The contour must go anticlockwise round some area.");

        var count = polygon.Length;
        for (var i = 0; i < count; i++)
        {
            // Every vertex is clear of every edge it does not end, and no two edges cross.
            var (a, b) = (polygon[i], polygon[(i + 1) % count]);
            for (var j = 0; j < count; j++)
            {
                var (c, d) = (polygon[j], polygon[(j + 1) % count]);
                if (c != a && c != b)
                {
                    Assert.False(IsOnSegment(c, a, b), $"{c} touches the edge {a}-{b}.");
                }

                Assert.False(Cross(a, b, c, d), $"The edges {a}-{b} and {c}-{d} cross.");
            }
        }
    }

    private static bool IsOnSegment(Mm2 point, Mm2 a, Mm2 b) =>
        Predicates.Orientation(a, b, point) == 0
        && point.X >= Math.Min(a.X, b.X) && point.X <= Math.Max(a.X, b.X)
        && point.Z >= Math.Min(a.Z, b.Z) && point.Z <= Math.Max(a.Z, b.Z);

    private static bool Cross(Mm2 a, Mm2 b, Mm2 c, Mm2 d) =>
        Predicates.Orientation(a, b, c) * Predicates.Orientation(a, b, d) < 0
        && Predicates.Orientation(c, d, a) * Predicates.Orientation(c, d, b) < 0;

    private static byte[] Serialise(JunctionPieces junction)
    {
        var writer = new CanonicalWriter();
        writer.WriteCount(junction.Vertices.Length);
        foreach (var vertex in junction.Vertices)
        {
            writer.Write(vertex.X);
            writer.Write(vertex.Z);
        }

        writer.WriteCount(junction.Pieces.Length);
        foreach (var piece in junction.Pieces)
        {
            writer.Write(piece.Id);
            writer.Write((int)piece.Kind);
            writer.WriteCount(piece.Contour.Length);
            foreach (var index in piece.Contour)
            {
                writer.Write(index);
            }
        }

        writer.WriteCount(junction.Outline.Length);
        foreach (var index in junction.Outline)
        {
            writer.Write(index);
        }

        return writer.WrittenBytes.ToArray();
    }

    private static ulong HashOf(JunctionPieces junction)
    {
        var writer = new CanonicalWriter();
        writer.Write(Serialise(junction));

        return writer.ComputeHash();
    }
}
