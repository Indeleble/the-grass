using System;
using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 038, CA-H038-10: what the pieces of the worst plan of ADR-0016 D6 (1 km, 40
// nodes) cost, measured and written down. The budget of D6, 2 ms a frame, is checked by reading, not asserted.
public sealed class RoadPlanPiecesCostTests(ITestOutputHelper output)
{
    private const int Warmups = 5;
    private const int Runs = 100;

    // The 95th percentile, over the runs sorted by time.
    private const double Percentile = 0.95;

    [Fact]
    public void PiecesOfAPlanOf1KmAnd40Nodes_AreMeasured()
    {
        // A zigzag of 39 lines 25.6 m long, 10° either side of east: two ends and 38 bends.
        var points = Enumerable.Range(0, 40)
            .Select(i => RoadPlanPiecesTests.M(100 + (i * 25.6), 100 + (i % 2 * 4.5)))
            .ToArray();
        var plan = RoadPlanPiecesTests.Plan(RoadPlanPiecesTests.Road(4_000, points));
        var pieces = Measured(plan);

        Assert.Equal(38, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Bend));
    }

    // Previa r434 M4: the costs that grow with the junctions. A street of 1 km crossed every 50 m by 17 paths of
    // 20 m, and two tees 8 m apart that fuse into one junction: 19 nodes on the street, 57 in all, 18 junctions.
    [Fact]
    public void PiecesOfAStreetOf1KmWithItsCrossingsAndAFusedJunction_AreMeasured()
    {
        var sections = Enumerable.Range(0, 17)
            .Select(i => RoadPlanPiecesTests.Road(1_500, RoadPlanPiecesTests.M(150 + (i * 50), 90), RoadPlanPiecesTests.M(150 + (i * 50), 110)))
            .Prepend(RoadPlanPiecesTests.Road(4_000, RoadPlanPiecesTests.M(100, 100), RoadPlanPiecesTests.M(1_100, 100)))
            .Append(RoadPlanPiecesTests.Road(4_000, RoadPlanPiecesTests.M(1_021, 100), RoadPlanPiecesTests.M(1_021, 80)))
            .Append(RoadPlanPiecesTests.Road(4_000, RoadPlanPiecesTests.M(1_029, 100), RoadPlanPiecesTests.M(1_029, 120)));
        var plan = RoadPlanPiecesTests.Plan([.. sections]);

        var pieces = Measured(plan);

        Assert.Equal(18, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Junction));
    }

    // Story 068 (previa r797, 2): an arc is one strip, the longest ring whose simplicity is checked: a half
    // circle of 200 m of radius.
    [Fact]
    public void PiecesOfALongArc_AreMeasured()
    {
        var plan = RoadPlanPiecesTests.Plan(new RoadPlanSection(
            new Stroke(
                [new(RoadPlanPiecesTests.M(100, 300)), new(RoadPlanPiecesTests.M(500, 300))], [new Primitive(200_000)]),
            4_000));

        var pieces = Measured(plan);

        Assert.Single(pieces.Pieces);
    }

    private RoadPieces Measured(RoadPlan plan)
    {
        for (var i = 0; i < Warmups; i++)
        {
            _ = RoadPlanPiecesTests.Of(plan);
        }

        var times = new double[Runs];
        var pieces = RoadPieces.Empty;
        for (var i = 0; i < Runs; i++)
        {
            var clock = Stopwatch.StartNew();
            pieces = RoadPlanPiecesTests.Of(plan);
            times[i] = clock.Elapsed.TotalMilliseconds;
        }

        Array.Sort(times);
        output.WriteLine($"pieces: {pieces.Pieces.Length}; p50 {times[Runs / 2]:F3} ms; p95 {times[(int)(Runs * Percentile)]:F3} ms");

        return pieces;
    }
}
