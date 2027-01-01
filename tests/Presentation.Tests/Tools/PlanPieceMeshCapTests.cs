using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 101b: no case can make the refinement of a piece exhaust the memory, and it can be left halfway.</summary>
public class PlanPieceMeshCapTests
{
    private const int CellMm = 1_000;
    private const int SideMm = 10_000;

    // The contour as the mesh gives it, a point each cell, fanned from its first corner: no ear is flat.
    private static List<PlanPointMm> SplitSquare() =>
    [
        .. Enumerable.Range(0, 10).Select(step => new PlanPointMm(step * CellMm, 0)),
        .. Enumerable.Range(0, 10).Select(step => new PlanPointMm(SideMm, step * CellMm)),
        .. Enumerable.Range(0, 10).Select(step => new PlanPointMm(SideMm - (step * CellMm), SideMm)),
        .. Enumerable.Range(0, 10).Select(step => new PlanPointMm(0, SideMm - (step * CellMm))),
    ];

    private static int[] EarsOfSplitSquare()
    {
        var vertices = SplitSquare();
        var ears = PlanPieceMesh.EarsOnly(
            new PlanPieceSet([.. vertices], [new PlanPiece(PlanMarkClass.Buildable, [.. Enumerable.Range(0, 40)])], []),
            SideMm);
        return [.. ears.Parts[0].Triangles];
    }

    [Fact]
    public void PastItsCap_ThePieceIsLeftAsItsEars()
    {
        var (vertices, ears, triangles) = (SplitSquare(), EarsOfSplitSquare(), new List<int>());

        var refined = new PlanRefinement(vertices, CellMm)
            .Refine(ears, triangles, mostNewPoints: 5, TestContext.Current.CancellationToken);

        Assert.False(refined);
        Assert.Equal(SplitSquare(), vertices);
        Assert.Equal(ears, triangles);
    }

    [Fact]
    public void ACancelledRefinement_StopsInsideThePiece()
    {
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(
            () => new PlanRefinement(SplitSquare(), CellMm).Refine(EarsOfSplitSquare(), [], cancel: cancel.Token));
    }

    // A case the mesh never gives, a contour with long sides: halving towards them never ends, so only the cap does.
    [Fact]
    public void ARefinementThatWouldNeverEnd_StopsAtItsOwnCap()
    {
        List<PlanPointMm> vertices = [new(0, 0), new(SideMm, 0), new(SideMm, SideMm), new(0, SideMm)];
        var triangles = new List<int>();

        var refined = new PlanRefinement(vertices, CellMm)
            .Refine([0, 1, 2, 0, 2, 3], triangles, cancel: TestContext.Current.CancellationToken);

        Assert.False(refined);
        Assert.Equal(4, vertices.Count);
        Assert.Equal([0, 1, 2, 0, 2, 3], triangles);
    }
}
