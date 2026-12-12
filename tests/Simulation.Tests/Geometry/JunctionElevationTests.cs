using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Heights are in tenths of a millimetre and rises in millionths: east is +X and south is +Z.
public class JunctionElevationTests
{
    private const int GroundHeight = 1_000_000;
    private const int ProfileHeight = 1_005_000;

    // union_rampa_m = 8; the maximum rise is only a limit well over the slopes of these tests.
    private static readonly JunctionGrade Grade = new(RampMm: 8_000, MaxRisePpm: 300_000);

    private static readonly TerrainAtNode Flat = new(GroundHeight, 0, 0);
    private static readonly TerrainAtNode Hillside = new(GroundHeight, 60_000, 80_000);

    [Fact]
    public void Of_FlatGround_GivesALevelPlatform()
    {
        var pieces = JunctionCatalog.Build("T");

        var elevation = Elevate(pieces, Flat);

        Assert.All(PlatformVertices(pieces), i => Assert.Equal(GroundHeight, elevation.VertexHeights[i]));
    }

    [Theory]
    [MemberData(nameof(CatalogNames))]
    public void Of_Hillside_PutsThePlatformOnAPlaneSlopingWithTheGround(string name)
    {
        var pieces = JunctionCatalog.Build(name);

        var elevation = Elevate(pieces, Hillside);

        foreach (var i in PlatformVertices(pieces))
        {
            Assert.Equal(OnHillside(pieces.Vertices[i]), elevation.VertexHeights[i]);
        }
    }

    [Fact]
    public void HeightAt_AcrossTheSlope_IsLevel()
    {
        var elevation = Elevate(JunctionCatalog.Build("X"), Hillside);
        var node = JunctionCatalog.Node;

        var across = elevation.Platform.HeightAt(new(node.X - 4_000, node.Z + 3_000));

        Assert.Equal(GroundHeight, across);
    }

    [Theory]
    [InlineData(600_000, 800_000, 180_000, 240_000)]
    [InlineData(-500_000, 0, -300_000, 0)]
    [InlineData(180_000, -240_000, 180_000, -240_000)]
    public void Of_SteeperThanTheMaximum_LimitsTheRiseKeepingItsDirection(
        int east, int south, int expectedEast, int expectedSouth)
    {
        var elevation = Elevate(JunctionCatalog.Build("X"), new TerrainAtNode(GroundHeight, east, south));

        Assert.Equal(expectedEast, elevation.Platform.RiseEastPpm);
        Assert.Equal(expectedSouth, elevation.Platform.RiseSouthPpm);
    }

    [Theory]
    [MemberData(nameof(CatalogNames))]
    public void Of_AnyJunction_GivesOneHeightPerSharedVertex(string name)
    {
        var pieces = JunctionCatalog.Build(name);

        var elevation = Elevate(pieces, Hillside);

        Assert.Equal(pieces.Vertices.Length, elevation.VertexHeights.Length);
        foreach (var piece in pieces.Pieces.ToArray().Where(p => p.Kind == JunctionPieceKind.Strip))
        {
            var atProfile = 0;
            foreach (var i in piece.Contour)
            {
                var plane = elevation.Platform.HeightAt(pieces.Vertices[i]);
                var height = elevation.VertexHeights[i];
                Assert.InRange(height, Math.Min(plane, ProfileHeight), Math.Max(plane, ProfileHeight));
                atProfile += height == ProfileHeight ? 1 : 0;
            }

            // The two corners of the far end of the strip.
            Assert.True(atProfile >= 2, $"Strip {piece.Id} of {name} does not reach its profile.");
        }
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 90)]
    [InlineData(3, 180)]
    [InlineData(4, 270)]
    public void HeightOnStrip_AlongTheRamp_GoesFromThePlatformToTheProfileWithoutAJump(long id, double bearing)
    {
        var elevation = Elevate(JunctionCatalog.Build("X"), Hillside);
        var start = elevation.RampStartMm(id);

        int At(long distance, out Mm2 point)
        {
            point = JunctionCatalog.At(bearing, (int)distance);

            return elevation.HeightOnStrip(id, distance, point);
        }

        var atStart = At(start, out var startPoint);
        var justAfter = At(start + 1, out _);
        var halfway = At(start + (Grade.RampMm / 2), out var middlePoint);
        var atEnd = At(start + Grade.RampMm, out _);

        Assert.True(start > 0);
        Assert.Equal(OnHillside(startPoint), atStart);
        Assert.InRange(justAfter - atStart, -2, 2);
        Assert.InRange(halfway - ((OnHillside(middlePoint) + ProfileHeight) / 2), -1, 1);
        Assert.Equal(ProfileHeight, atEnd);
    }

    [Fact]
    public void HeightOnStrip_BeforeTheRamp_IsThePlatformPlane()
    {
        var elevation = Elevate(JunctionCatalog.Build("X"), Hillside);
        var point = JunctionCatalog.At(0, 500);

        var height = elevation.HeightOnStrip(1, 500, point);

        Assert.Equal(OnHillside(point), height);
    }

    [Fact]
    public void Of_BranchShorterThanTheRamp_StillReachesItsProfileAtTheEnd()
    {
        JunctionBranch[] branches =
        [
            JunctionCatalog.Straight(1, 0, 2_000, lengthMm: 6_000),
            JunctionCatalog.Straight(2, 90, 2_000),
            JunctionCatalog.Straight(3, 180, 2_000),
        ];
        var pieces = JunctionCatalog.Build(branches);

        var elevation = Elevate(pieces, Flat);

        var end = Array.FindIndex(pieces.Vertices.ToArray(), v => v.X == JunctionCatalog.Node.X + 6_000);
        Assert.Equal(ProfileHeight, elevation.VertexHeights[end]);
    }

    [Fact]
    public void Of_TheProfile_IsAskedByBranch()
    {
        var pieces = JunctionCatalog.Build("T");

        var elevation = JunctionElevation.Of(
            pieces, new(JunctionCatalog.Node, Flat), Grade, new Profile(id => GroundHeight + (int)(1_000 * id)));

        var south = Array.FindIndex(pieces.Vertices.ToArray(), v => v.Z == JunctionCatalog.Node.Z - 20_000);
        Assert.Equal(GroundHeight + 3_000, elevation.VertexHeights[south]);
    }

    [Fact]
    public void Of_RoadsOnTopOfEachOther_KeepsThePlatformOnThePlane()
    {
        var node = JunctionCatalog.Node;
        var other = new Mm2(node.X, node.Z + 3_000);
        JunctionNode[] nodes =
        [
            new(1, node, [new(10, new(node.X + 20_000, node.Z), 4_000), new(11, other, 2_000),
                new(12, new(node.X, node.Z - 20_000), 2_000)]),
            new(2, other, [new(11, node, 2_000), new(13, new(other.X + 20_000, other.Z), 4_000),
                new(14, new(other.X, other.Z + 20_000), 2_000)]),
        ];
        var junction = Assert.Single(CompoundJunction.Merge(nodes, JunctionCatalog.Shape, Limits()));
        var pieces = Assert.IsType<JunctionPieces>(junction.Pieces);

        var elevation = Elevate(pieces, Hillside);

        Assert.Equal(pieces.Vertices.Length, elevation.VertexHeights.Length);
        foreach (var i in PlatformVertices(pieces))
        {
            Assert.Equal(OnHillside(pieces.Vertices[i]), elevation.VertexHeights[i]);
        }
    }

    [Fact]
    public void Of_JunctionWithAnExistingRoad_TakesItsHeightAndSaysSo()
    {
        var site = new JunctionSite(
            JunctionCatalog.Node,
            Flat,
            ExistingRoadHeightTenthMm: 1_010_000,
            WrittenHeightTenthMm: 1_030_000);

        var elevation = JunctionElevation.Of(JunctionCatalog.Build("T"), site, Grade, ConstantProfile);

        Assert.Equal(1_010_000, elevation.Platform.HeightTenthMm);
        Assert.Equal("existing_road_prevails", elevation.Reason);
    }

    [Theory]
    [InlineData(1_030_000, 1_030_000)]
    [InlineData(null, GroundHeight)]
    public void Of_NoExistingRoad_TakesTheWrittenHeightOrTheGroundOne(int? written, int expected)
    {
        var site = new JunctionSite(JunctionCatalog.Node, Flat, WrittenHeightTenthMm: written);

        var elevation = JunctionElevation.Of(JunctionCatalog.Build("T"), site, Grade, ConstantProfile);

        Assert.Equal(expected, elevation.Platform.HeightTenthMm);
        Assert.Null(elevation.Reason);
    }

    [Theory]
    [InlineData(0, 300_000)]
    [InlineData(-1, 300_000)]
    [InlineData(8_000, -1)]
    public void Of_RampNotPositiveOrNegativeMaximumRise_Throws(int rampMm, int maxRisePpm)
    {
        var pieces = JunctionCatalog.Build("T");

        Assert.Throws<ArgumentOutOfRangeException>(() => JunctionElevation.Of(
            pieces, new(JunctionCatalog.Node, Flat), new(rampMm, maxRisePpm), ConstantProfile));
    }

    [Theory]
    [MemberData(nameof(CatalogNames))]
    public void Of_Twice_GivesTheSameHeights(string name)
    {
        var first = Elevate(JunctionCatalog.Build(name), Hillside);
        var second = Elevate(JunctionCatalog.Build(name), Hillside);

        Assert.Equal(first.VertexHeights.ToArray(), second.VertexHeights.ToArray());
    }

    // CA-GEO019-1. Segments 100 and 101 run north on top of each other out of two nodes 2 m apart.
    [Theory]
    [InlineData(20_000, 20_000)]
    [InlineData(20_000, 14_000)]
    [InlineData(14_000, 20_000)]
    public void HeightOnStrip_AtEverySharedVertex_IsTheHeightOfTheVertex(int firstMm, int secondMm)
    {
        var pieces = SideBySide(firstMm, secondMm, 100, 101);
        var elevation = JunctionElevation.Of(
            pieces, new(JunctionCatalog.Node, Hillside), Grade, Sloping(100, 101));

        var all = pieces.Pieces.ToArray();
        var shared = 0;
        foreach (var strip in all.Where(piece => piece.Kind == JunctionPieceKind.Strip))
        {
            var others = all.Where(piece => piece != strip)
                .SelectMany(piece => piece.Contour.ToArray())
                .ToHashSet();
            foreach (var i in strip.Contour.ToArray().Where(others.Contains))
            {
                var vertex = pieces.Vertices[i];
                Assert.Equal(
                    elevation.VertexHeights[i],
                    elevation.HeightOnStrip(strip.Id, AlongSideBySide(strip.Id, vertex), vertex));
                shared++;
            }
        }

        Assert.True(shared > 4);
    }

    // CA-GEO019-1 over runs of up to three roads, of any widths and lengths, where the outer two may not touch.
    [Fact]
    public void HeightOnStrip_AnyRunOfRoadsOnTopOfEachOther_AgreesWithEverySharedVertex()
    {
        int[] widths = [1_500, 2_000, 3_000, 4_000];
        var node = JunctionCatalog.Node;
        var random = new Random(19_019);
        var shared = 0;

        for (var round = 0; round < 1_500; round++)
        {
            var mainWidth = widths[random.Next(widths.Length)];
            int[] at = [0, random.Next(2_000, 3_000), random.Next(4_000, 6_000)];
            var nodes = at.Select((x, i) => new JunctionNode(10 + i, new(node.X + x, node.Z),
            [
                new(i + 1, new(node.X + (i == 0 ? -20_000 : at[i - 1]), node.Z), mainWidth),
                new(i + 2, new(node.X + (i == 2 ? at[i] + 20_000 : at[i + 1]), node.Z), mainWidth),
                new(100 + i, new(node.X + x, node.Z - random.Next(8_000, 30_000)),
                    widths[random.Next(widths.Length)]),
            ])).ToArray();
            var junctions = CompoundJunction.Merge(nodes, JunctionCatalog.Shape, Limits());
            if (junctions.Length != 1 || junctions[0].Pieces is not { } pieces)
            {
                continue;
            }

            var elevation = JunctionElevation.Of(pieces, new(node, Hillside), Grade, Sloping(100, 101));
            var all = pieces.Pieces.ToArray();
            foreach (var strip in all.Where(p => p.Kind == JunctionPieceKind.Strip && p.Id >= 100))
            {
                var others = all.Where(piece => piece != strip)
                    .SelectMany(piece => piece.Contour.ToArray())
                    .ToHashSet();
                foreach (var i in strip.Contour.ToArray().Where(others.Contains))
                {
                    var vertex = pieces.Vertices[i];
                    var height = elevation.HeightOnStrip(strip.Id, Math.Max(node.Z - vertex.Z, 0), vertex);
                    Assert.True(
                        height == elevation.VertexHeights[i],
                        $"round {round}, strip {strip.Id}, {vertex}: {height} != {elevation.VertexHeights[i]}");
                    shared++;
                }
            }
        }

        Assert.True(shared > 1_000, $"Only {shared} shared vertices were checked.");
    }

    // CA-GEO019-2: at the far end of the shared border the two profiles are 200 and 400 tenths over the base.
    [Theory]
    [InlineData(100, 101)]
    [InlineData(101, 100)]
    public void HeightOnStrip_AtTheSharedBorder_IsTheMeanOfBothRoadsWhicheverComesFirst(long west, long east)
    {
        var pieces = SideBySide(20_000, 20_000, west, east);
        var elevation = JunctionElevation.Of(
            pieces, new(JunctionCatalog.Node, Flat), Grade, Sloping(west, east));
        var end = new Mm2(JunctionCatalog.Node.X + 1_000, JunctionCatalog.Node.Z - 20_000);

        var index = Array.IndexOf(pieces.Vertices.ToArray(), end);

        Assert.Equal(GroundHeight + 3_000, elevation.VertexHeights[index]);
        Assert.Equal(GroundHeight + 3_000, elevation.HeightOnStrip(west, 20_000, end));
        Assert.Equal(GroundHeight + 3_000, elevation.HeightOnStrip(east, 20_000, end));
    }

    [Theory]
    [InlineData(5_000)]
    [InlineData(10_000)]
    [InlineData(17_000)]
    public void HeightOnStrip_AlongTheSharedBorder_IsTheSameFromBothStrips(int distanceMm)
    {
        var pieces = SideBySide(20_000, 20_000, 100, 101);
        var elevation = JunctionElevation.Of(
            pieces, new(JunctionCatalog.Node, Hillside), Grade, Sloping(100, 101));
        var point = new Mm2(JunctionCatalog.Node.X + 1_000, JunctionCatalog.Node.Z - distanceMm);

        Assert.Equal(
            elevation.HeightOnStrip(100, distanceMm, point),
            elevation.HeightOnStrip(101, distanceMm, point));
    }

    // The road that carries on leaves the shared height for its own profile without a step.
    [Fact]
    public void HeightOnStrip_PastTheSharedBorder_ReturnsToTheOwnProfileWithoutAJump()
    {
        var pieces = SideBySide(20_000, 14_000, 100, 101);
        var elevation = JunctionElevation.Of(
            pieces, new(JunctionCatalog.Node, Flat), Grade, Sloping(100, 101));
        int At(int distanceMm) => elevation.HeightOnStrip(
            100, distanceMm, new(JunctionCatalog.Node.X, JunctionCatalog.Node.Z - distanceMm));

        Assert.InRange(At(14_001) - At(14_000), -2, 2);
        Assert.Equal(GroundHeight + 2_000, At(20_000));
    }

    // CA-GEO019-3: the distance of a vertex of the axis is the one the cut and the ramp measure with.
    [Fact]
    public void DistanceAlong_OnACurveOfEightChords_AddsTheWholeChordLengths()
    {
        var node = JunctionCatalog.Node;
        var end = new Mm2(node.X + 17_003, node.Z - 9_001);
        var sagitta = Enumerable.Range(100, 8_000).First(s => ArcSampling.ChordCount(node, end, s) == 8);
        var axis = new BranchAxis(node, new(1, end, 2_000, sagitta));
        var vertices = new Mm2[9];
        ArcSampling.WriteVertices(node, end, sagitta, vertices);

        long expected = 0;
        for (var i = 1; i < vertices.Length; i++)
        {
            expected += BranchAxis.LengthBetween(vertices[i - 1], vertices[i]);

            Assert.Equal(expected, axis.DistanceAlong(vertices[i]));
        }
    }

    [Fact]
    public void Of_NodesAndBranchesInAnotherOrder_GivesTheSameHeights()
    {
        var nodes = SideBySideNodes(20_000, 14_000, 100, 101);
        var reversed = nodes.Reverse()
            .Select(node => node with { Branches = [.. node.Branches.Reverse()] })
            .ToArray();

        int[] Heights(JunctionNode[] of) => JunctionElevation
            .Of(Merged(of), new(JunctionCatalog.Node, Hillside), Grade, Sloping(100, 101))
            .VertexHeights.ToArray();

        Assert.Equal(Heights(nodes), Heights(reversed));
    }

    public static TheoryData<string> CatalogNames() => [.. JunctionCatalog.Names];

    // A main road with a T at the node and an X 2 m east: their northward roads, 4 m wide, overlap.
    private static JunctionNode[] SideBySideNodes(int firstMm, int secondMm, long west, long east)
    {
        var node = JunctionCatalog.Node;
        var other = new Mm2(node.X + 2_000, node.Z);

        return
        [
            new(1, node,
            [
                new(1, new(node.X - 20_000, node.Z), 4_000),
                new(2, other, 4_000),
                new(west, new(node.X, node.Z - firstMm), 4_000),
            ]),
            new(2, other,
            [
                new(2, node, 4_000),
                new(3, new(other.X + 20_000, other.Z), 4_000),
                new(east, new(other.X, other.Z - secondMm), 4_000),
                new(4, new(other.X, other.Z + 20_000), 4_000),
            ]),
        ];
    }

    private static JunctionPieces Merged(JunctionNode[] nodes) => Assert.IsType<JunctionPieces>(
        Assert.Single(CompoundJunction.Merge(nodes, JunctionCatalog.Shape, Limits())).Pieces);

    private static JunctionPieces SideBySide(int firstMm, int secondMm, long west, long east) =>
        Merged(SideBySideNodes(firstMm, secondMm, west, east));

    private static long AlongSideBySide(long id, Mm2 point)
    {
        var node = JunctionCatalog.Node;
        var along = id switch
        {
            1 => node.X - point.X,
            3 => point.X - (node.X + 2_000),
            4 => point.Z - node.Z,
            _ => node.Z - point.Z,
        };

        return Math.Max(along, 0);
    }

    // The western road climbs 1 % and the eastern one 2 %, so that the two never agree on their own.
    private static Profile Sloping(long west, long east) => new((id, distance) =>
        GroundHeight + (int)(distance / (id == west ? 10 : id == east ? 5 : 20)));

    private static Profile ConstantProfile => new(_ => ProfileHeight);

    private static JunctionElevation Elevate(JunctionPieces pieces, TerrainAtNode ground) =>
        JunctionElevation.Of(pieces, new(JunctionCatalog.Node, ground), Grade, ConstantProfile);

    // The plane of Hillside, worked out apart from the code under test.
    private static int OnHillside(Mm2 point)
    {
        var rise = (60_000m * (point.X - JunctionCatalog.Node.X)) + (80_000m * (point.Z - JunctionCatalog.Node.Z));

        return GroundHeight + (int)Math.Round(rise / 100_000m, MidpointRounding.AwayFromZero);
    }

    private static IEnumerable<int> PlatformVertices(JunctionPieces pieces) =>
        pieces.Pieces.ToArray()
            .Where(piece => piece.Kind == JunctionPieceKind.Platform)
            .SelectMany(piece => piece.Contour.ToArray());

    private static JunctionLimits Limits() => new(
        new(
            IntegerAngle.FromDegrees(new Ratio(30, 1)),
            IntegerAngle.FromDegrees(new Ratio(20, 1)),
            NarrowRoadMaxWidthMm: 3_000,
            ToleranceMm: 1),
        MaxBranches: 5,
        MinNodeSpacingMm: 2_000,
        new([new(1_500, 8_000), new(4_000, 10_000)]));

    private sealed class Profile(Func<long, long, int> height) : IBranchProfile
    {
        public Profile(Func<long, int> level)
            : this((id, _) => level(id))
        {
        }

        public int HeightAt(long segmentId, long distanceMm) => height(segmentId, distanceMm);
    }
}
