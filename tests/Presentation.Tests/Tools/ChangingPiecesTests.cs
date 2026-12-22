using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story tools 046b (CA-H046b-2): the pieces of a built road the plan changes are drawn apart, as "existing that
/// changes" (ADR-0017 D9), while they have no class of their own.
/// </summary>
public class ChangingPiecesTests
{
    private const int EdgeMm = 2_000;

    // Three squares of 4 m side by side, west to east, over one list of vertices.
    private static readonly ImmutableArray<PlanPointMm> Vertices =
    [
        new(0, 0), new(4_000, 0), new(8_000, 0), new(12_000, 0),
        new(0, 4_000), new(4_000, 4_000), new(8_000, 4_000), new(12_000, 4_000),
    ];

    private static readonly ImmutableArray<PlanEdge> Border =
    [
        new(0, 1), new(1, 2), new(2, 3), new(3, 7), new(7, 6), new(6, 5), new(5, 4), new(4, 0),
    ];

    // The contours of the squares, anticlockwise seen from above; the same arrays, so they compare equal.
    private static readonly ImmutableArray<int> West = [0, 1, 5, 4];
    private static readonly ImmutableArray<int> Middle = [1, 2, 6, 5];
    private static readonly ImmutableArray<int> East = [2, 3, 7, 6];

    [Fact]
    public void Split_TakesApartThePiecesThatChangeABuiltRoadWithNoClass()
    {
        var pieces = SetOf(
            new PlanPiece(PlanMarkClass.Unknown, West),
            new PlanPiece(PlanMarkClass.Unknown, Middle, ChangesExisting: true),
            new PlanPiece(PlanMarkClass.Buildable, East));

        var (others, changing) = ChangingPieces.Split(pieces);

        Assert.Equal([West, East], others.Pieces.Select(piece => piece.Contour));
        Assert.Equal([Middle], changing.Pieces.Select(piece => piece.Contour));
        Assert.Equal(pieces.Vertices, changing.Vertices);
        Assert.Equal(pieces.Border, changing.Border);
    }

    // [PREGUNTA: aplicada la recomendada] Once the answer gives it a class, the class is what is drawn: validity is
    // never hidden behind "existing that changes".
    [Fact]
    public void Split_APieceThatChangesABuiltRoadWithAClass_StaysWithTheOthers()
    {
        var pieces = SetOf(new PlanPiece(PlanMarkClass.NotBuildable, Middle, ChangesExisting: true));

        var (others, changing) = ChangingPieces.Split(pieces);

        Assert.Single(others.Pieces);
        Assert.Empty(changing.Pieces);
    }

    // Nothing changes a built road: the same set, nothing taken apart.
    [Fact]
    public void Split_WithNothingThatChanges_GivesTheSameSet()
    {
        var pieces = SetOf(new PlanPiece(PlanMarkClass.Unknown, West));

        var (others, changing) = ChangingPieces.Split(pieces);

        Assert.Same(pieces, others);
        Assert.Same(PlanPieceSet.Empty, changing);
    }

    [Fact]
    public void MeshPair_HasTheTrianglesOfEachSet_AndItsBorder()
    {
        var pieces = SetOf(
            new PlanPiece(PlanMarkClass.Unknown, West),
            new PlanPiece(PlanMarkClass.Unknown, Middle, ChangesExisting: true));

        var meshes = new PlanMeshPairCache().OfCancellable(pieces, EdgeMm, CancellationToken.None);

        var (others, changing) = ChangingPieces.Split(pieces);
        Assert.Equal(new PlanMeshCache().Of(others, EdgeMm).Parts, meshes.Others.Parts, new PartComparer());
        Assert.Equal(new PlanMeshCache().Of(changing, EdgeMm).Parts, meshes.Changing.Parts, new PartComparer());
        Assert.NotEmpty(meshes.Changing.Parts.Single().BorderLines);
        Assert.Null(meshes.Failure);
    }

    private static PlanPieceSet SetOf(params PlanPiece[] pieces) => new(Vertices, [.. pieces], Border);

    private sealed class PartComparer : System.Collections.Generic.IEqualityComparer<PlanMeshPart>
    {
        public bool Equals(PlanMeshPart? x, PlanMeshPart? y) =>
            x is not null && y is not null && x.Class == y.Class
            && x.Triangles.SequenceEqual(y.Triangles) && x.BorderLines.SequenceEqual(y.BorderLines);

        public int GetHashCode(PlanMeshPart obj) => obj.Class.GetHashCode();
    }
}
