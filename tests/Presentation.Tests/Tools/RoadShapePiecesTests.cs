using System;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 141: the pieces drawn of what is selected, under the cursor, marked or in the queue.</summary>
public class RoadShapePiecesTests
{
    private const int WidthMm = 2_000;

    // A map of 128 m a side.
    private readonly RoadShapePieces _pieces = new(new GridShape(64, 64, 32));

    [Fact]
    public void ASection_IsABandAsWideAsItsRoad_WithItsWholeBorder()
    {
        var set = _pieces.Of([Section((10_000, 50_000), (30_000, 50_000))]);

        Assert.Single(set.Pieces);
        Assert.Equal((10_000, 30_000), (set.Vertices.Min(point => point.X), set.Vertices.Max(point => point.X)));
        Assert.Equal((49_000, 51_000), (set.Vertices.Min(point => point.Z), set.Vertices.Max(point => point.Z)));
        Assert.Equal(set.Pieces[0].Contour.Length, set.Border.Length);
    }

    [Fact]
    public void ANode_IsADiscThatStandsOutOfItsRoad()
    {
        var set = _pieces.Of([Section((40_000, 50_000))]);

        Assert.Single(set.Pieces);
        Assert.All(set.Vertices, point => Assert.InRange(
            Math.Sqrt(Math.Pow(point.X - 40_000, 2) + Math.Pow(point.Z - 50_000, 2)), WidthMm / 2 * 1.5, WidthMm));
        Assert.Equal(40_000, set.Vertices.Average(point => point.X), 1.0);
        Assert.Equal(50_000, set.Vertices.Average(point => point.Z), 1.0);
    }

    // The turn the triangles are cut with (the same as the bands).
    [Fact]
    public void TheDiscTurnsAsTheBands()
    {
        var band = _pieces.Of([Section((10_000, 50_000), (30_000, 50_000))]);
        var disc = _pieces.Of([Section((40_000, 50_000))]);

        Assert.Equal(Math.Sign(TwiceTheAreaOf(band)), Math.Sign(TwiceTheAreaOf(disc)));
    }

    [Fact]
    public void WhereTwoSectionsMeet_ThereIsNoBorder()
    {
        var set = _pieces.Of(
            [Section((10_000, 50_000), (30_000, 50_000)), Section((30_000, 50_000), (50_000, 50_000))]);

        Assert.Equal(2, set.Pieces.Length);
        Assert.DoesNotContain(set.Border, edge => set.Vertices[edge.From].X == 30_000 && set.Vertices[edge.To].X == 30_000);
    }

    [Fact]
    public void WithNothing_ThereAreNoPieces() => Assert.Empty(_pieces.Of([]).Pieces);

    [Theory]
    [InlineData(20, 10_000, 30_000)]
    [InlineData(14, 10_000, 14_000, 30_000)]
    [InlineData(40, 40_000)]
    public void TheTextGoesOverTheMiddleOfTheAxis(float middleM, params int[] eastMm) =>
        Assert.Equal(
            new Vector2(middleM, 50), RoadShapePieces.MiddleOf(Section([.. eastMm.Select(x => (x, 50_000))])));

    private static RoadShape Section(params (int X, int Z)[] axis) =>
        new(axis.Select(point => new Mm2(point.X, point.Z)).ToArray(), WidthMm);

    private static long TwiceTheAreaOf(PlanPieceSet set)
    {
        var ring = set.Pieces[0].Contour.Select(index => set.Vertices[index]).ToList();
        return ring.Select((from, at) => (From: from, To: ring[(at + 1) % ring.Count]))
            .Sum(side => ((long)side.From.X * side.To.Z) - ((long)side.To.X * side.From.Z));
    }
}
