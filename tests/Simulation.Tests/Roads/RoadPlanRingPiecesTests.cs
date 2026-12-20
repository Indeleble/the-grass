using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.RoadPieceChecks;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 067: nothing of the plan disappears from the drawing. The pieces with a ring
// (min_ring 1 and 2) are drawn as strips with square ends, outside every junction, and a compound junction with
// no pieces leaves its inner strips drawn. Their overlap with another piece is accepted: the plan is not buildable.
public sealed class RoadPlanRingPiecesTests
{
    private const int Width = 4_000;

    // How far from an end a square one is told from one cut back by a junction.
    private const int BesideAnEndMm = 200;

    private static readonly Mm2 Crossing = new(20_000, 10_000);

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    private static StraightStrokeLimits Limits => new(
        new CurveLimits(Rules.Types[0].MinCurveRadiusMm, Rules.JunctionShape.ToleranceMm), Rules.JunctionLimits);

    // CA-H067-1: a ring of one node, min_ring 1.
    [Fact]
    public void ClosedSquare_IsDrawnWhole_WithSquareEndsWhereItCloses()
    {
        Mm2[] corners = [new(0, 0), new(30_000, 0), new(30_000, 30_000), new(0, 30_000), new(0, 0)];
        var plan = Plan(corners);

        var pieces = RoadPlanPiecesTests.Of(plan);

        Assert.Equal(4, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip));
        Assert.InRange(StrokeBends(pieces).Count, 0, 3);
        AssertAxisCovered(plan, pieces);
        AssertNoEdgesMeet(pieces, (_, _) => true);
        AssertSquareEnd(pieces, corners[0], corners[1]);
        AssertSquareEnd(pieces, corners[0], corners[3]);
        Assert.Equal([1], MinRings(plan));
    }

    // CA-H067-2: the open α, after 066, keeps its loop X→X.
    [Fact]
    public void OpenAlpha_DrawsItsLoopBesideThePiecesThatReachTheCrossing()
    {
        var plan = Plan(new(0, 0), new(40_000, 20_000), new(40_000, 0), new(0, 20_000));
        var loop = RingSegments(plan);

        var pieces = RoadPlanPiecesTests.Of(plan);

        var strips = pieces.Pieces.Where(piece => piece.Kind == RoadPieceKind.Strip).ToList();
        Assert.Equal(5, strips.Count);
        Assert.Equal(3, strips.Count(strip => loop.Contains(strip.Id)));
        Assert.Equal(2, StrokeBends(pieces).Count(bend => loop.Contains(bend.Id)));
        Assert.NotEmpty(Containing(pieces, new(40_000, 10_000)));
        AssertSquareEnd(pieces, Crossing, new(40_000, 20_000));
        AssertSquareEnd(pieces, Crossing, new(40_000, 0));
        AssertAxisCovered(plan, pieces);
        AssertNoEdgesMeet(pieces, (first, second) => IsOfARing(first, loop) || IsOfARing(second, loop));
        Assert.Equal([1], MinRings(plan));
        Assert.Equal([0, 1, 0], PieceRings(plan));
    }

    // Previa r506 M1: rounded, the loop X→X of the α has no bend between its ends, and as one strip square at
    // both ends on the same node its contour would cross itself there. Every contour is simple.
    [Fact]
    public void RoundedAlpha_DrawsItsLoopWithSimpleContours()
    {
        var stroke = StraightStroke.Round([new(0, 0), new(40_000, 20_000), new(40_000, 0), new(0, 20_000)], Width, Limits)!.Stroke;
        var plan = RoadPlanPiecesTests.Plan(new RoadPlanSection(stroke, Width));

        var pieces = RoadPlanPiecesTests.Of(plan);

        Assert.Equal([1], MinRings(plan));
        AssertAxisCovered(plan, pieces);
        AssertNoEdgesMeet(pieces, (_, _) => true);
    }

    // Previa r506 M1: rounded, this stroke of the grid of story 039 crosses itself twice 2.8 m apart, and the
    // piece of min_ring 2 that goes round from one crossing to the other has no bend: square at both ends, so close
    // together, its contour would cross itself. Every contour is simple.
    [Fact]
    public void RoundedStrokeCrossingItselfTwiceCloseTogether_DrawsItsRingWithSimpleContours()
    {
        Mm2[] points = [new(110_000, 80_000), new(100_000, 80_000), new(80_000, 99_997), new(100_000, 120_000), new(90_000, 80_000), new(90_000, 90_000)];
        var plan = RoadPlanPiecesTests.Plan(new RoadPlanSection(StraightStroke.Round(points, Width, Limits)!.Stroke, Width));

        var pieces = RoadPlanPiecesTests.Of(plan);

        Assert.Contains(2, PieceRings(plan));
        AssertAxisCovered(plan, pieces);
        AssertNoEdgesMeet(pieces, (_, _) => true);
    }

    // CA-H067-3: three crossings 3, 4 and 5 m apart fuse into one compound junction, which has pieces. Scaled to
    // 1.8, 2.4 and 3 m it has none (Pieces is null), and its inner strips are drawn.
    [Theory]
    [InlineData(1_000, true)]
    [InlineData(600, false)]
    public void ThreeCrossingsCloseTogether_LeaveNoHole(int scalePerMille, bool expectedPlatform)
    {
        Mm2 Scaled(int x, int z) => new(18_000 + ((x - 18_000) * scalePerMille / 1_000), z * scalePerMille / 1_000);
        var plan = RoadPlanPiecesTests.Plan(
            RoadPlanPiecesTests.Road(Width, new(0, 0), new(40_000, 0)),
            RoadPlanPiecesTests.Road(Width, new(18_000, -20_000), new(18_000, 20_000)),
            RoadPlanPiecesTests.Road(Width, Scaled(9_000, -16_000), Scaled(30_000, 12_000)));

        var pieces = RoadPlanPiecesTests.Of(plan);

        var strips = pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip);
        // Previa r506 m2: which branch each case tries is fixed, not read from the result.
        var hasPlatform = pieces.Pieces.Any(piece => piece.Kind == RoadPieceKind.Junction);
        Assert.Equal(expectedPlatform, hasPlatform);
        Assert.Equal(hasPlatform ? 6 : 9, strips);
        Mm2[] triangle = [Scaled(19_500, 0), Scaled(18_000, -2_000), Scaled(19_500, -2_000), Scaled(19_000, -1_333)];
        Assert.All(triangle, point => Assert.True(IsCovered(pieces, point), $"{point} is in no piece"));
        AssertAxisCovered(plan, pieces);
        AssertNoEdgesMeet(pieces, (_, _) => !hasPlatform);
        Assert.True(hasPlatform || Evaluate(plan).Parts.Any(part => part.Class == PlanPartClass.NotBuildable));
    }

    // CA-H067-4: a ring of two nodes, min_ring 2, besides the loop of one, min_ring 1: the closed bow tie.
    [Fact]
    public void ClosedBowTie_IsDrawnWhole_WithSquareEnds()
    {
        var plan = Plan(new(0, 0), new(40_000, 20_000), new(40_000, 0), new(0, 20_000), new(0, 0));

        var pieces = RoadPlanPiecesTests.Of(plan);

        Assert.Equal(6, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip));
        Assert.InRange(StrokeBends(pieces).Count, 0, 3);
        Assert.DoesNotContain(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        AssertSquareEnd(pieces, new(0, 0), new(40_000, 20_000));
        AssertSquareEnd(pieces, new(0, 0), new(0, 20_000));
        AssertSquareEnd(pieces, Crossing, new(0, 0));
        AssertSquareEnd(pieces, Crossing, new(40_000, 20_000));
        AssertAxisCovered(plan, pieces);
        AssertNoEdgesMeet(pieces, (_, _) => true);
        // One part per section, with each reason once: the pieces S→X, X→X and X→S are told apart in the graph.
        Assert.Equal([1, 2], MinRings(plan));
        Assert.Equal([2, 1, 2], PieceRings(plan));
    }

    private static RoadPlan Plan(params Mm2[] points) => RoadPlanPiecesTests.Plan(RoadPlanPiecesTests.Road(Width, points));

    // The bends of a stroke are numbered from one; a node of two branches is zero.
    private static List<RoadPiece> StrokeBends(RoadPieces pieces) =>
        [.. pieces.Pieces.Where(piece => piece.Kind == RoadPieceKind.Bend && piece.Index > 0)];

    private static bool IsOfARing(RoadPiece piece, HashSet<long> ring) =>
        piece.Kind != RoadPieceKind.Junction && !(piece.Kind == RoadPieceKind.Bend && piece.Index == 0) && ring.Contains(piece.Id);

    // The provisional ids after those of the pieces a junction is made of.
    private static HashSet<long> RingSegments(RoadPlan plan)
    {
        var graph = new RoadPlanGraph(plan, new PieceTestNetwork(), Rules);
        var rings = graph.Pieces.Count(piece => graph.Ring(piece.Section, piece.Stop).Any());

        return [.. Enumerable.Range(graph.Edges.Count, rings).Select(CompoundJunction.ProvisionalId)];
    }

    private static int[] MinRings(RoadPlan plan) =>
        [.. Evaluate(plan).Parts.SelectMany(part => part.Reasons)
            .Where(reason => reason.Code == RoadPlanReasons.MinRing)
            .Select(reason => (int)reason.Parameters[0])
            .Order()];

    // The min_ring of each piece of the plan in its order, or zero.
    private static int[] PieceRings(RoadPlan plan)
    {
        var graph = new RoadPlanGraph(plan, new PieceTestNetwork(), Rules);

        return [.. graph.Pieces.Select(piece => graph.Ring(piece.Section, piece.Stop)
            .Select(reason => (int)reason.Reason.Parameters[0]).SingleOrDefault())];
    }

    private static PlanEvaluation Evaluate(RoadPlan plan)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, new RoadTestWorld(new PieceTestNetwork(), TestTerrain.Flat), evaluation);
        return evaluation;
    }

    // Every vertex of the sampled axis of every section, and the middle of each of its chords.
    private static void AssertAxisCovered(RoadPlan plan, RoadPieces pieces)
    {
        foreach (var section in RoadPlanTopology.Resolve(plan, new PieceTestNetwork(), Rules))
        {
            var axis = section.Axis;
            for (var i = 0; i < axis.Length; i++)
            {
                Assert.True(IsCovered(pieces, axis[i]), $"{axis[i]} is in no piece");
                if (i + 1 < axis.Length)
                {
                    var middle = new Mm2((axis[i].X + axis[i + 1].X) / 2, (axis[i].Z + axis[i + 1].Z) / 2);
                    Assert.True(IsCovered(pieces, middle), $"{middle} is in no piece");
                }
            }
        }
    }

    private static bool IsCovered(RoadPieces pieces, Mm2 point) => Containing(pieces, point).Count > 0 || IsOnAnEdge(pieces, point);

    // A strip from the end towards the next point ends square on the end: just ahead is in it, just behind is not.
    private static void AssertSquareEnd(RoadPieces pieces, Mm2 end, Mm2 toward)
    {
        var ahead = Containing(pieces, Along(end, toward, BesideAnEndMm)).Where(piece => piece.Kind == RoadPieceKind.Strip).ToList();
        var behind = Containing(pieces, Along(end, toward, -BesideAnEndMm));

        var corner = Along(end, Left(end, toward), Width / 2);
        Assert.Contains(ahead, strip => !behind.Contains(strip) && PositionsOf(pieces, strip).Any(vertex => IsAt(vertex, corner)));
    }

    // Within the rounding of a vertex to the millimetre.
    private static bool IsAt(Mm2 vertex, Mm2 expected) => Math.Abs(vertex.X - expected.X) <= 1 && Math.Abs(vertex.Z - expected.Z) <= 1;

    private static Mm2 Along(Mm2 from, Mm2 to, double mm)
    {
        var (x, z) = ((double)to.X - from.X, (double)to.Z - from.Z);
        var length = Math.Sqrt((x * x) + (z * z));

        return new((int)Math.Round(from.X + (x / length * mm)), (int)Math.Round(from.Z + (z / length * mm)));
    }

    // South is +Z, so the left of a way (x, z) is (z, -x).
    private static Mm2 Left(Mm2 from, Mm2 to) => new(from.X + (to.Z - from.Z), from.Z - (to.X - from.X));
}
