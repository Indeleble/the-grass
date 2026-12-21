using System.Linq;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 065b (CA-H065b-1): a cut into triangles that stops before the end is told, not kept silent.</summary>
public class PlanMeshFailureTests
{
    private const int CellMm = 1_000;

    // An eight crossing at (10 000, 10 000) with no vertex there: the big left loop of two vertices turns
    // anticlockwise and the small right loop of four clockwise. The cut takes the left loop and one corner more, and
    // then the four corners left all turn clockwise: none is an ear. (An eight whose clockwise loop has fewer
    // vertices is cut to the end, with triangles that overlap: the ears look at the corners, not at the crossings.)
    private static readonly PlanPointMm[] Eight =
    [
        new(0, 20_000), new(0, 0), new(12_000, 12_000), new(14_000, 11_000), new(14_000, 9_000), new(12_000, 8_000),
    ];

    private static readonly PlanPointMm[] L =
        [new(0, 0), new(6_000, 0), new(6_000, 2_000), new(2_000, 2_000), new(2_000, 6_000), new(0, 6_000)];

    [Fact]
    public void ARingThatIsNotSimple_GivesAFailure()
    {
        var mesh = new PlanMeshCache().OfCancellable(PiecesOf(Eight), int.MaxValue, TestContext.Current.CancellationToken);

        Assert.NotNull(mesh.Failure);
        Assert.True(TriangleCount(mesh) < Eight.Length - 2);
    }

    // The ears of the ring come from the cache the second time, and they are still incomplete.
    [Fact]
    public void ARingThatIsNotSimple_GivesAFailure_AlsoFromTheCache()
    {
        var cache = new PlanMeshCache();
        cache.Of(PiecesOf(Eight), int.MaxValue);

        var again = cache.Of(PiecesOf(Eight), int.MaxValue);

        Assert.Equal(1, cache.Triangulations);
        Assert.NotNull(again.Failure);
    }

    [Fact]
    public void ARingThatIsNotSimple_GivesAFailure_WithoutTheCache()
    {
        Assert.NotNull(PlanPieceMesh.Of(PiecesOf(Eight), CellMm).Failure);
    }

    // No regression: a simple ring of six vertices gives its four triangles and no failure.
    [Fact]
    public void ASimpleRing_GivesAllItsTriangles_AndNoFailure()
    {
        var mesh = new PlanMeshCache().OfCancellable(PiecesOf(L), int.MaxValue, TestContext.Current.CancellationToken);

        Assert.Equal(L.Length - 2, TriangleCount(mesh));
        Assert.Null(mesh.Failure);
    }

    private static PlanPieceSet PiecesOf(PlanPointMm[] ring) =>
        new([.. ring], [new PlanPiece(PlanMarkClass.Buildable, [.. Enumerable.Range(0, ring.Length)])], []);

    private static int TriangleCount(PlanMesh mesh) => mesh.Parts.Sum(part => part.Triangles.Length) / 3;
}
