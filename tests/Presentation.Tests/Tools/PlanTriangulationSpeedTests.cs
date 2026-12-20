using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story 059 (CA-H059-1 and 3): the ears are found without walking the whole contour for each triangle, and they are
/// the same ears the cut of story 040 found.
/// </summary>
public class PlanTriangulationSpeedTests(ITestOutputHelper output)
{
    private const int Unsplit = int.MaxValue;
    private const int CellMm = 1_000;
    private const int WideMm = 4_000;

    // The budget of ADR-0016 D6, ≤ 2 ms of CPU per frame for the geometry of the plan. Decided by the main session
    // (2026-12-20): it lives here, in the test only, while data/ has no budget for the plan.
    internal const double BudgetMs = 2;

    // Medians of several runs, after a warm one, so one slow run does not decide. The measures of time go with the
    // slow tests, which run alone: under the whole fast suite in parallel a click of 1 ms was measured over 2 ms.
    private const int Runs = 7;

    // Technical tolerance of the measure: a cost that grows linearly stays near 1 (noise and the crossing, which does
    // not double, aside); one that walks the ring for each ear doubles with it.
    private const double GrowthPerVertex = 1.5;

    // CA-H059-1: over the strokes of the property test of story 040 (fixed seed), the ring of every piece, unsplit and
    // split, is cut into the very triangles, in the very order, that the cut of story 040 gave; the tie between two
    // ears as short is explicit.
    [Fact]
    public void GridStrokes_AreCutIntoTheSameEars_AsStory040()
    {
        var random = new Random(39);
        var compared = 0;
        for (var trial = 0; trial < 400; trial++)
        {
            var points = PlanPieceMeshTests.GridStroke(random);
            var pieces = PlanPieceMeshTests.PiecesOf(WideMm, [points]);
            foreach (var piece in pieces.Pieces)
            {
                compared += AssertSameEarsUnsplitAndSplit(RingOf(piece, pieces), string.Join(" → ", points));
            }
        }

        Assert.True(compared > 1_000, $"Only {compared} rings compared");
    }

    // CA-H059-1, rings with a point twice (a piece pinched at a corner, or a spike out and back): the strokes above
    // give none, and a point repeated at another position must still keep a corner from being an ear, as in story 040.
    [Fact]
    public void RingsWithAPointTwice_AreCutIntoTheSameEars_AsStory040()
    {
        PlanPointMm[] pinched = [new(0, 0), new(4_000, 0), new(4_000, 4_000), new(8_000, 4_000), new(8_000, 8_000), new(4_000, 8_000), new(4_000, 4_000), new(0, 4_000)];
        PlanPointMm[] notched = [new(0, 0), new(8_000, 0), new(8_000, 8_000), new(4_000, 8_000), new(4_000, 3_000), new(4_000, 8_000), new(0, 8_000)];
        var compared = AssertSameEarsUnsplitAndSplit(RingOf(pinched), "pinched") + AssertSameEarsUnsplitAndSplit(RingOf(notched), "notched");

        var random = new Random(39);
        for (var trial = 0; trial < 400; trial++)
        {
            var points = PlanPieceMeshTests.GridStroke(random);
            var pieces = PlanPieceMeshTests.PiecesOf(WideMm, [points]);
            foreach (var piece in pieces.Pieces)
            {
                var ring = piece.Contour.Select(vertex => pieces.Vertices[vertex]).ToList();
                var at = random.Next(ring.Count);
                var spike = new PlanPointMm(ring[at].X + random.Next(-3_000, 3_001), ring[at].Z + random.Next(1, 3_001));
                ring.InsertRange(at + 1, [spike, ring[at]]);
                compared += AssertSameEarsUnsplitAndSplit(RingOf([.. ring]), string.Join(" → ", points));
            }
        }

        Assert.True(compared > 1_000, $"Only {compared} rings compared");
    }

    // CA-H059-3, the worst click: with nothing drawn yet, a straight stroke of 600 m makes a new band of some 1200
    // vertices split at 1 m that no ring of the cache holds, so the whole of it is cut into ears.
    [Fact]
    [Trait("Category", "Slow")]
    public void AClickThatDrawsAStraightStrokeOf600M_IsTriangulatedWithinTheBudget()
    {
        var after = PlanPieceMeshTests.PiecesOf(WideMm, [[new(100_000, 100_000), new(700_000, 100_000)]]);

        var median = MedianMs(() =>
        {
            var cache = new PlanMeshCache();
            cache.Of(PlanPieceSet.Empty, CellMm);
            var start = Stopwatch.GetTimestamp();
            cache.Of(after, CellMm);
            return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        });

        var vertices = PlanPieceMesh.Of(after, CellMm).VerticesMm.Length;
        output.WriteLine($"The worst click, a straight stroke of 600 m ({vertices} vertices): {median:F2} ms");
        Assert.True(median < BudgetMs, $"{median:F2} ms for the worst click, over {BudgetMs} ms");
    }

    // CA-H059-1: the plan of 600 m the session of story 040 measured (160 ms per triangulation, twice per click), cut
    // whole into ears with nothing kept, costs per vertex about what the same plan twice as long costs: the search of
    // the ears does not walk the whole ring for each triangle (story 040 did, and its cost per vertex doubled).
    [Fact]
    [Trait("Category", "Slow")]
    public void CuttingTheWholePlan_CostsTheSamePerVertex_WhenThePlanIsTwiceAsLong()
    {
        var (shorter, longer) = (CostPerVertex(Plan600M(), "600 m"), CostPerVertex(Plan1200M(), "1200 m"));

        Assert.True(longer < shorter * GrowthPerVertex, $"Per vertex {longer:F5} ms against {shorter:F5} ms: it grows with the plan");
    }

    // CA-H059-3: a click that adds a point to the end of the plan of 600 m triangulates it within the budget. Since
    // story 062 this runs in the worker, not in the frame; the minimum of the runs, as the load of the machine only
    // adds time (proposal 2 of the review of story 059): with the median it failed under load (2.4-2.7 ms).
    [Fact]
    [Trait("Category", "Slow")]
    public void AClickOnThePlanOf600M_IsTriangulatedWithinTheBudget()
    {
        var before = PlanPieceMeshTests.PiecesOf(WideMm, Plan600M());
        var strokes = Plan600M();
        strokes[0] = [.. strokes[0], new Mm2(strokes[0][^1].X + 20_000, strokes[0][^1].Z)];
        var after = PlanPieceMeshTests.PiecesOf(WideMm, strokes);

        var minimum = MinimumMs(() =>
        {
            var cache = new PlanMeshCache();
            cache.Of(before, CellMm);
            var start = Stopwatch.GetTimestamp();
            cache.Of(after, CellMm);
            return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        });

        output.WriteLine($"A click on the plan of 600 m: {minimum:F2} ms (minimum of {Runs})");
        Assert.True(minimum < BudgetMs, $"{minimum:F2} ms per click, over {BudgetMs} ms");
    }

    // A zigzag of four sides of 150 m with turns of 30°, and a road that crosses its first side.
    private static Mm2[][] Plan600M() =>
    [
        [new(100_000, 100_000), new(250_000, 100_000), new(379_904, 175_000), new(509_808, 100_000), new(659_808, 100_000)],
        [new(175_000, 80_000), new(175_000, 120_000)],
    ];

    // The same zigzag with eight sides, and the same crossing.
    private static Mm2[][] Plan1200M() =>
    [
        [
            new(100_000, 100_000), new(250_000, 100_000), new(379_904, 175_000), new(509_808, 100_000), new(659_808, 100_000),
            new(789_712, 175_000), new(919_616, 100_000), new(1_069_616, 100_000), new(1_199_520, 175_000),
        ],
        [new(175_000, 80_000), new(175_000, 120_000)],
    ];

    private double CostPerVertex(Mm2[][] strokes, string name)
    {
        var pieces = PlanPieceMeshTests.PiecesOf(WideMm, strokes);
        var vertices = PlanPieceMesh.Of(pieces, CellMm).VerticesMm.Length;

        var median = MedianMs(() => new PlanMeshCache().Of(pieces, CellMm));

        output.WriteLine($"Plan of {name}: {pieces.Pieces.Length} pieces, {vertices} vertices, {median:F2} ms");
        return median / vertices;
    }

    // The piece alone, with one vertex per position of its contour: the mesh keeps a point that is twice in the contour
    // twice, so its vertices are the ring the piece is cut on, in order, and its triangles are positions of that ring.
    private static PlanPieceSet RingOf(PlanPiece piece, PlanPieceSet pieces) =>
        RingOf([.. piece.Contour.Select(vertex => pieces.Vertices[vertex])], piece.Class);

    private static PlanPieceSet RingOf(PlanPointMm[] ring, PlanMarkClass markClass = default) =>
        new([.. ring], [new PlanPiece(markClass, [.. Enumerable.Range(0, ring.Length)])], []);

    private static int AssertSameEarsUnsplitAndSplit(PlanPieceSet ring, string label) =>
        AssertSameEars(PlanPieceMesh.Of(ring, Unsplit), label) + AssertSameEars(PlanPieceMesh.Of(ring, CellMm), label);

    private static int AssertSameEars(PlanMesh mesh, string label)
    {
        var expected = Story040EarCutting.Cut(mesh.VerticesMm);
        var actual = mesh.Parts.SelectMany(part => part.Triangles).ToList();
        Assert.True(expected.SequenceEqual(actual), $"Other ears than story 040 for {label}");
        return 1;
    }

    private static double MedianMs(Action run) => MedianMs(() =>
    {
        var start = Stopwatch.GetTimestamp();
        run();
        return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    });

    private static double MinimumMs(Func<double> run)
    {
        run();
        return Enumerable.Range(0, Runs).Min(_ => run());
    }

    private static double MedianMs(Func<double> run)
    {
        run();
        var times = Enumerable.Range(0, Runs).Select(_ => run()).Order().ToList();
        return times[Runs / 2];
    }

    /// <summary>The cut of story 040 as it was (`PlanPieceMesh.cs` at 516c23ec), the reference of the new one.</summary>
    private static class Story040EarCutting
    {
        public static List<int> Cut(IReadOnlyList<PlanPointMm> vertices)
        {
            var (ring, triangles) = (Enumerable.Range(0, vertices.Count).ToList(), new List<int>());
            if (DoubleArea(vertices, ring) < 0)
            {
                ring.Reverse();
            }

            while (ring.Count > 3 && ShortestEar(vertices, ring) is var at && at >= 0)
            {
                triangles.AddRange([ring[(at + ring.Count - 1) % ring.Count], ring[at], ring[(at + 1) % ring.Count]]);
                ring.RemoveAt(at);
            }

            if (ring.Count == 3 && Cross(vertices[ring[0]], vertices[ring[1]], vertices[ring[2]]) > 0)
            {
                triangles.AddRange(ring);
            }

            return triangles;
        }

        private static int ShortestEar(IReadOnlyList<PlanPointMm> vertices, List<int> ring)
        {
            var (best, bestLength) = (-1, long.MaxValue);
            for (var at = 0; at < ring.Count; at++)
            {
                var (previous, next) = ((at + ring.Count - 1) % ring.Count, (at + 1) % ring.Count);
                var length = SquaredDistance(vertices[ring[previous]], vertices[ring[next]]);
                if (length < bestLength && IsEar(vertices, ring, previous, at, next))
                {
                    (best, bestLength) = (at, length);
                }
            }

            return best;
        }

        private static long SquaredDistance(PlanPointMm a, PlanPointMm b) =>
            ((long)(a.X - b.X) * (a.X - b.X)) + ((long)(a.Z - b.Z) * (a.Z - b.Z));

        private static bool IsEar(IReadOnlyList<PlanPointMm> vertices, List<int> ring, int previous, int at, int next)
        {
            var (a, b, c) = (vertices[ring[previous]], vertices[ring[at]], vertices[ring[next]]);
            if (Cross(a, b, c) <= 0)
            {
                return false;
            }

            for (var index = 0; index < ring.Count; index++)
            {
                if (index != previous && index != at && index != next && IsInsideOrOn(a, b, c, vertices[ring[index]]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsInsideOrOn(PlanPointMm a, PlanPointMm b, PlanPointMm c, PlanPointMm point) =>
            Cross(a, b, point) >= 0 && Cross(b, c, point) >= 0 && Cross(c, a, point) >= 0;

        private static long Cross(PlanPointMm origin, PlanPointMm a, PlanPointMm b) =>
            ((long)(a.X - origin.X) * (b.Z - origin.Z)) - ((long)(a.Z - origin.Z) * (b.X - origin.X));

        private static long DoubleArea(IReadOnlyList<PlanPointMm> vertices, List<int> ring)
        {
            var area = 0L;
            for (var index = 0; index < ring.Count; index++)
            {
                area += Cross(default, vertices[ring[index]], vertices[ring[(index + 1) % ring.Count]]);
            }

            return area;
        }
    }
}
