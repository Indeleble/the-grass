using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 101b: the inside of a piece follows the relief as closely as its contour does.</summary>
public class PlanPieceMeshInteriorTests
{
    private const int CellMm = 1_000;

    // The split points of a contour edge are rounded to the millimetre, so its parts may pass a cell by this much.
    private const int RoundingMm = 2;

    [Theory]
    [InlineData("square")]
    [InlineData("crossing")]
    [InlineData("caminomal2")]
    [InlineData("kinks")]
    public void NoSideOfATriangle_IsLongerThanACell(string name)
    {
        var pieces = PiecesNamed(name);

        var mesh = PlanPieceMesh.Of(pieces, CellMm);

        Assert.NotEmpty(mesh.Parts);
        Assert.All(Sides(mesh), side => Assert.True(Length(side) <= CellMm + RoundingMm, $"Side {side} is longer than a cell"));
    }

    [Theory]
    [InlineData("square")]
    [InlineData("crossing")]
    [InlineData("caminomal2")]
    [InlineData("kinks")]
    public void TheInside_IsPartitionedWithoutOverlapsNorHangingVertices(string name)
    {
        var pieces = PiecesNamed(name);

        var mesh = PlanPieceMesh.Of(pieces, CellMm);

        PlanPieceMeshTests.AssertPartition(pieces, mesh, exact: false);
        var border = mesh.Parts.SelectMany(part => part.BorderLines.Chunk(2))
            .Select(line => Ordered(line[0], line[1])).ToHashSet();
        var uses = Sides(mesh).Select(side => Ordered(side.From, side.To))
            .GroupBy(side => side)
            .ToDictionary(group => group.Key, group => group.Count());
        Assert.All(uses, side => Assert.Equal(border.Contains(side.Key) ? 1 : 2, side.Value));
        Assert.All(border, segment => Assert.Contains(segment, uses.Keys));
    }

    // The cost of a large fill grows with its area, not faster: a few triangles per square metre.
    [Fact]
    public void ALargeArea_HasAFewTrianglesPerSquareMetre()
    {
        const int sideMm = 100_000;
        var pieces = Square(sideMm);

        var mesh = PlanPieceMesh.Of(pieces, CellMm);

        var triangles = mesh.Parts.Sum(part => part.Triangles.Length / 3);
        var squareMetres = (sideMm / CellMm) * (sideMm / CellMm);
        Assert.InRange(triangles, 2 * squareMetres, 6 * squareMetres);
    }

    // A piece that could not be cut whole has faces that overlap or are missing: halving its sides may never end.
    [Fact]
    public void APieceThatIsNotSimple_IsLeftAsItsEars()
    {
        var bowTie = new PlanPieceSet(
            [new(0, 0), new(10_000, 10_000), new(10_000, 0), new(0, 10_000)],
            [new PlanPiece(PlanMarkClass.Buildable, [0, 1, 2, 3])],
            []);

        var mesh = PlanPieceMesh.Of(bowTie, CellMm);

        Assert.NotNull(mesh.Failure);
        Assert.Equal(PlanPieceMesh.EarsOnly(bowTie, CellMm).Parts[0].Triangles, mesh.Parts[0].Triangles);
    }

    // Narrow and oblique bands give slivers that the rounding of a new point to the millimetre can flatten.
    [Fact]
    public void BandsOfAnyWidth_AreRefinedToTheEnd()
    {
        var random = new Random(39);
        for (var trial = 0; trial < 200; trial++)
        {
            var points = PlanPieceMeshTests.GridStroke(random);
            var pieces = PlanPieceMeshTests.PiecesOf(random.Next(100, 8_000), [points]);

            var mesh = PlanPieceMesh.Of(pieces, CellMm);

            if (mesh.Failure is null)
            {
                Assert.All(Sides(mesh), side => Assert.True(Length(side) <= CellMm + RoundingMm, $"Side {side} is longer than a cell"));
            }
        }
    }

    private static PlanPieceSet PiecesNamed(string name) => name == "square"
        ? Square(10_000)
        : PlanPieceMeshTests.PiecesOf(4_000, PlanPieceMeshTests.Scenario(name));

    private static PlanPieceSet Square(int sideMm) => new(
        [new(0, 0), new(sideMm, 0), new(sideMm, sideMm), new(0, sideMm)],
        [new PlanPiece(PlanMarkClass.Buildable, [0, 1, 2, 3])],
        [new(0, 1), new(1, 2), new(2, 3), new(3, 0)]);

    private static IEnumerable<(PlanPointMm A, PlanPointMm B, int From, int To)> SidesWithPoints(PlanMesh mesh) =>
        from part in mesh.Parts
        from triangle in part.Triangles.Chunk(3)
        from corner in Enumerable.Range(0, 3)
        let start = triangle[corner]
        let end = triangle[(corner + 1) % 3]
        select (mesh.VerticesMm[start], mesh.VerticesMm[end], start, end);

    private static List<(PlanPointMm A, PlanPointMm B, int From, int To)> Sides(PlanMesh mesh) => [.. SidesWithPoints(mesh)];

    private static (int, int) Ordered(int first, int second) => first < second ? (first, second) : (second, first);

    private static double Length((PlanPointMm A, PlanPointMm B, int From, int To) side) =>
        Math.Sqrt(Math.Pow((double)side.A.X - side.B.X, 2) + Math.Pow((double)side.A.Z - side.B.Z, 2));
}
