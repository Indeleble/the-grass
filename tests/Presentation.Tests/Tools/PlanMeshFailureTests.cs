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
    // then the four corners left all turn clockwise: none is an ear.
    private static readonly PlanPointMm[] Eight =
    [
        new(0, 20_000), new(0, 0), new(12_000, 12_000), new(14_000, 11_000), new(14_000, 9_000), new(12_000, 8_000),
    ];

    // An eight whose clockwise loop has fewer vertices: the cut goes on to its last three corners, and they turn
    // clockwise, so that last triangle is left out too.
    private static readonly PlanPointMm[] ShortEight =
        [new(0, 0), new(4_000, 0), new(8_000, 4_000), new(8_000, 0), new(4_000, 4_000), new(0, 4_000)];

    // The simplest ring that is not simple: one ear, and then three corners that turn clockwise.
    private static readonly PlanPointMm[] BowTie = [new(0, 0), new(10_000, 10_000), new(10_000, 0), new(0, 10_000)];

    private static readonly PlanPointMm[] L =
        [new(0, 0), new(6_000, 0), new(6_000, 2_000), new(2_000, 2_000), new(2_000, 6_000), new(0, 6_000)];

    public static TheoryData<string> SimpleRings => ["L", "Comb", "Arrow", "SquareWithMidpoints", "Triangle"];

    private static PlanPointMm[] SimpleRing(string name) => name switch
    {
        "L" => L,
        "Comb" =>
        [
            new(0, 0), new(10_000, 0), new(10_000, 6_000), new(8_000, 6_000), new(8_000, 2_000), new(6_000, 2_000),
            new(6_000, 6_000), new(4_000, 6_000), new(4_000, 2_000), new(2_000, 2_000), new(2_000, 6_000),
            new(0, 6_000),
        ],
        "Arrow" => [new(0, 0), new(5_000, 2_000), new(10_000, 0), new(5_000, 8_000)],
        // Vertices in line along the sides: the last three corners left may lie in line, a flat triangle, not a fault.
        "SquareWithMidpoints" =>
        [
            new(0, 0), new(2_000, 0), new(4_000, 0), new(4_000, 2_000), new(4_000, 4_000), new(2_000, 4_000),
            new(0, 4_000), new(0, 2_000),
        ],
        _ => [new(0, 0), new(4_000, 0), new(0, 4_000)],
    };

    [Fact]
    public void ARingThatIsNotSimple_GivesAFailure()
    {
        var mesh = new PlanMeshCache().OfCancellable(PiecesOf(Eight), int.MaxValue, TestContext.Current.CancellationToken);

        Assert.NotNull(mesh.Failure);
        Assert.True(TriangleCount(mesh) < Eight.Length - 2);
    }

    [Theory]
    [InlineData("BowTie")]
    [InlineData("ShortEight")]
    public void ARingThatIsNotSimple_EndingOnAClockwiseTriangle_GivesAFailure(string name)
    {
        var ring = name == "BowTie" ? BowTie : ShortEight;

        var mesh = new PlanMeshCache().OfCancellable(PiecesOf(ring), int.MaxValue, TestContext.Current.CancellationToken);

        Assert.NotNull(mesh.Failure);
        Assert.True(TriangleCount(mesh) < ring.Length - 2);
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

    // No regression: a simple ring, concave or with vertices in line, never ends on a clockwise triangle and is not
    // told as a failure.
    [Theory]
    [MemberData(nameof(SimpleRings))]
    public void ASimpleRing_GivesNoFailure(string name)
    {
        var ring = SimpleRing(name);

        var mesh = new PlanMeshCache().OfCancellable(PiecesOf(ring), int.MaxValue, TestContext.Current.CancellationToken);

        Assert.Null(mesh.Failure);
    }

    [Fact]
    public void ASimpleRing_GivesAllItsTriangles()
    {
        var mesh = new PlanMeshCache().OfCancellable(PiecesOf(L), int.MaxValue, TestContext.Current.CancellationToken);

        Assert.Equal(L.Length - 2, TriangleCount(mesh));
    }

    private static PlanPieceSet PiecesOf(PlanPointMm[] ring) =>
        new([.. ring], [new PlanPiece(PlanMarkClass.Buildable, [.. Enumerable.Range(0, ring.Length)])], []);

    private static int TriangleCount(PlanMesh mesh) => mesh.Parts.Sum(part => part.Triangles.Length) / 3;
}
