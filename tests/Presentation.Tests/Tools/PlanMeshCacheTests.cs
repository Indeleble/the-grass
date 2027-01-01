using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 059 (CA-H059-2): the triangles of a piece are kept while its geometry does not change.</summary>
public class PlanMeshCacheTests
{
    private const int CellMm = 1_000;
    private const int WideMm = 4_000;

    // The second drawing of a click (the answer of the preview gives the classes) cuts no piece into ears again.
    [Fact]
    public void TheSamePieces_WithOtherClasses_AreNotTriangulatedAgain()
    {
        var cache = new PlanMeshCache();
        var pieces = PlanPieceMeshTests.PiecesOf(WideMm, PlanPieceMeshTests.Scenario("crossing"));
        Assert.True(pieces.Pieces.Length > 1);

        var first = cache.Of(pieces, CellMm);
        var classed = pieces with { Pieces = [.. pieces.Pieces.Select(piece => piece with { Class = PlanMarkClass.Buildable })] };
        var second = cache.Of(classed, CellMm);

        Assert.Equal(pieces.Pieces.Length, cache.Triangulations);
        Assert.Equal(first.Parts.Sum(part => part.Triangles.Length), second.Parts.Sum(part => part.Triangles.Length));
        Assert.Equal([PlanMarkClass.Buildable], second.Parts.Select(part => part.Class));
    }

    // A click that changes one piece triangulates that piece only, wherever its vertices are in the list.
    [Fact]
    public void OneChangedPiece_IsTheOnlyOneTriangulatedAgain()
    {
        var cache = new PlanMeshCache();
        var pieces = PlanPieceMeshTests.PiecesOf(WideMm, PlanPieceMeshTests.Scenario("crossing"));
        cache.Of(pieces, CellMm);

        var moved = ImmutableArray.CreateRange(pieces.Vertices);
        var last = pieces.Pieces[^1];
        var far = moved[last.Contour[0]];
        var changed = pieces with
        {
            Vertices = [new PlanPointMm(-1, -1), .. moved, new PlanPointMm(far.X + 500, far.Z + 500)],
            Pieces = [.. pieces.Pieces.Select(piece => Shifted(piece, piece == last, moved.Length + 1))],
            Border = [.. pieces.Border.Select(edge => new PlanEdge(edge.From + 1, edge.To + 1))],
        };
        cache.Of(changed, CellMm);

        Assert.Equal(pieces.Pieces.Length + 1, cache.Triangulations);
    }

    // Story 101b: the inside of a piece depends only on its ring and the step, so it is refined once.
    [Fact]
    public void TheSamePieces_AreNotRefinedAgain()
    {
        var cache = new PlanMeshCache();
        var pieces = PlanPieceMeshTests.PiecesOf(WideMm, PlanPieceMeshTests.Scenario("crossing"));

        cache.Of(pieces, CellMm);
        cache.Of(pieces, CellMm);
        Assert.Equal(pieces.Pieces.Length, cache.Refinements);

        cache.Of(pieces, 2 * CellMm);
        Assert.Equal(2 * pieces.Pieces.Length, cache.Refinements);
    }

    // The mesh through the cache is the one built anew.
    [Theory]
    [InlineData("crossing")]
    [InlineData("caminomal2")]
    public void TheCachedMesh_IsTheMeshBuiltAnew(string name)
    {
        var cache = new PlanMeshCache();
        var pieces = PlanPieceMeshTests.PiecesOf(WideMm, PlanPieceMeshTests.Scenario(name));

        cache.Of(pieces, CellMm);
        var cached = cache.Of(pieces, CellMm);
        var anew = PlanPieceMesh.Of(pieces, CellMm);

        Assert.Equal(anew.Origin, cached.Origin);
        Assert.Equal(anew.VerticesMm, cached.VerticesMm);
        Assert.Equal(anew.Parts.Select(part => (part.Class, part.Triangles.ToArray(), part.BorderLines.ToArray())),
            cached.Parts.Select(part => (part.Class, part.Triangles.ToArray(), part.BorderLines.ToArray())));
    }

    // Each vertex moves one place up for the new first one; the changed piece takes the new last vertex as its first.
    private static PlanPiece Shifted(PlanPiece piece, bool changed, int newVertex)
    {
        var contour = piece.Contour.Select(index => index + 1).ToArray();
        if (changed)
        {
            contour[0] = newVertex;
        }

        return piece with { Contour = [.. contour] };
    }
}
