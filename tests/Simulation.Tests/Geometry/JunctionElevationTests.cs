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

    public static TheoryData<string> CatalogNames() => [.. JunctionCatalog.Names];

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

    private sealed class Profile(Func<long, int> height) : IBranchProfile
    {
        public int HeightAt(long segmentId, long distanceMm) => height(segmentId);
    }
}
