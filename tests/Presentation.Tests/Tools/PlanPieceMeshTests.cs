using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 040 (CA-H040-2 and 3): the triangles of the pieces of the plan and their one border.</summary>
public class PlanPieceMeshTests
{
    // No edge is split: the triangles must then cover each contour exactly, in whole square millimetres.
    private const int Unsplit = int.MaxValue;

    // The step the valley splits long edges with, to follow the relief: its cell.
    private const int CellMm = 1_000;

    private const int WideMm = 4_000;
    private const int NarrowMm = 1_500;

    public static TheoryData<string> Polygons => [.. ShapedContours.Keys];

    // Convex, concave, with points in line and closed like the inner side of a sharp kink.
    private static Dictionary<string, PlanPointMm[]> ShapedContours => new()
    {
        ["square"] = [new(0, 0), new(4_000, 0), new(4_000, 4_000), new(0, 4_000)],
        ["l"] = [new(0, 0), new(6_000, 0), new(6_000, 2_000), new(2_000, 2_000), new(2_000, 6_000), new(0, 6_000)],
        ["u"] =
        [
            new(0, 0), new(6_000, 0), new(6_000, 6_000), new(4_000, 6_000), new(4_000, 2_000), new(2_000, 2_000),
            new(2_000, 6_000), new(0, 6_000),
        ],
        ["in_line"] = [new(0, 0), new(1_000, 0), new(2_000, 0), new(3_000, 0), new(3_000, 1_000), new(1_500, 1_000), new(0, 1_000)],
        ["closed_kink"] = [new(0, 0), new(10_000, 300), new(0, 600), new(9_000, 300)],
        ["comb"] =
        [
            new(0, 0), new(9_000, 0), new(9_000, 5_000), new(8_000, 5_000), new(7_500, 1_000), new(6_000, 5_000),
            new(5_000, 1_000), new(4_000, 5_000), new(3_000, 1_000), new(2_000, 5_000), new(0, 5_000),
        ],
    };

    // CA-H040-2: the triangles of a contour cover exactly its area and none overlaps another.
    [Theory]
    [MemberData(nameof(Polygons))]
    public void AContour_IsCoveredExactlyByTrianglesThatDoNotOverlap(string name)
    {
        var contour = ShapedContours[name];
        var pieces = new PlanPieceSet(
            [.. contour], [new PlanPiece(PlanMarkClass.Buildable, [.. Enumerable.Range(0, contour.Length)])], []);

        var mesh = PlanPieceMesh.Of(pieces, Unsplit);

        AssertPartition(pieces, mesh, exact: true);
    }

    // CA-H040-2 and 5 over the pieces of the simulation (038) on the rounded strokes (039).
    [Theory]
    [InlineData("crossing")]
    [InlineData("t_junction")]
    [InlineData("caminomal2")]
    [InlineData("kinks")]
    public void ThePiecesOfAPlan_AreCoveredByTrianglesThatDoNotOverlap(string name)
    {
        var pieces = PiecesOf(WideMm, Scenario(name));

        AssertPartition(pieces, PlanPieceMesh.Of(pieces, Unsplit), exact: true);
        AssertPartition(pieces, PlanPieceMesh.Of(pieces, CellMm), exact: false);
    }

    // CA-H040-3: the border is drawn once per edge only one piece has, and never between two neighbours.
    [Theory]
    [InlineData("crossing", Unsplit)]
    [InlineData("t_junction", Unsplit)]
    [InlineData("caminomal2", Unsplit)]
    [InlineData("caminomal2", CellMm)]
    public void TheBorder_IsDrawnOncePerEdgeOutside_AndNeverBetweenNeighbours(string name, int maxEdgeMm)
    {
        var pieces = PiecesOf(WideMm, Scenario(name));

        var mesh = PlanPieceMesh.Of(pieces, maxEdgeMm);

        var drawn = mesh.Parts.SelectMany(part => Segments(mesh, part.BorderLines)).ToList();
        Assert.Equal(drawn.Count, drawn.Distinct().Count());
        var border = pieces.Border.Select(edge => Key(pieces.Vertices[edge.From], pieces.Vertices[edge.To])).ToHashSet();
        if (maxEdgeMm == Unsplit)
        {
            Assert.Equal(Sorted(border), Sorted(drawn));
        }

        Assert.Equal(Length(border), Length(drawn), Length(border) / 1e6);
        Assert.DoesNotContain(drawn, segment => InnerEdges(pieces).Contains(segment));
    }

    // CA-H040-2: a split edge is split the same way in the two pieces that share it, so no vertex hangs in the middle
    // of the side of a triangle (no crack once the relief lifts it): each side of a triangle is that of another
    // triangle as well, but those of the border.
    [Theory]
    [InlineData("crossing")]
    [InlineData("caminomal2")]
    public void ASplitEdge_IsSharedByItsTwoPieces(string name)
    {
        var pieces = PiecesOf(WideMm, Scenario(name));

        var mesh = PlanPieceMesh.Of(pieces, CellMm);

        Assert.NotEmpty(mesh.Parts);
        Assert.Equal(mesh.VerticesMm.Length, mesh.VerticesMm.Distinct().Count());
        var sides = Segments(mesh, [.. mesh.Parts.SelectMany(part => part.Triangles)], triangles: true)
            .GroupBy(side => side)
            .ToDictionary(group => group.Key, group => group.Count());
        var border = mesh.Parts.SelectMany(part => Segments(mesh, part.BorderLines)).ToHashSet();
        Assert.All(sides, side => Assert.Equal(border.Contains(side.Key) ? 1 : 2, side.Value));
        Assert.All(border, segment => Assert.True(Distance(segment) <= CellMm + 1, $"Border {segment} is longer than a cell"));
    }

    // Long triangles would cut through the relief: along a road they are as short as its cells.
    [Fact]
    public void AlongAStrip_TheTrianglesAreAsShortAsItsCells()
    {
        var pieces = PiecesOf(WideMm, [[new(80_000, 100_000), new(120_000, 100_000)]]);

        var mesh = PlanPieceMesh.Of(pieces, CellMm);

        Assert.NotEmpty(mesh.Parts);
        var across = Math.Sqrt(((double)WideMm * WideMm) + ((double)CellMm * CellMm));
        Assert.All(Segments(mesh, [.. mesh.Parts.SelectMany(part => part.Triangles)], triangles: true),
            side => Assert.True(Distance(side) <= across + 2, $"Side {side} is longer than across a cell"));
    }

    // Decision D-1 of the user: a free end ends straight across the road, with no point beyond the node.
    [Fact]
    public void AFreeEnd_EndsStraight()
    {
        var pieces = PiecesOf(NarrowMm, [[new(80_000, 100_000), new(100_000, 100_000)]]);

        var mesh = PlanPieceMesh.Of(pieces, CellMm);

        Assert.NotEmpty(mesh.VerticesMm);
        Assert.Equal(80_000, mesh.VerticesMm.Min(vertex => vertex.X));
        var end = mesh.VerticesMm.Where(vertex => vertex.X == 80_000).Select(vertex => vertex.Z).ToList();
        Assert.Equal([100_000 - (NarrowMm / 2), 100_000 + (NarrowMm / 2)], [end.Min(), end.Max()]);
    }

    // The metres are measured from the origin of the mesh, so far from the corner of the map they keep their precision.
    [Fact]
    public void TheMetres_AreRelativeToTheOrigin()
    {
        var pieces = PiecesOf(WideMm, Scenario("t_junction"));

        var mesh = PlanPieceMesh.Of(pieces, CellMm);

        Assert.NotEmpty(mesh.Metres);
        Assert.Equal(mesh.VerticesMm.Length, mesh.Metres.Length);
        for (var index = 0; index < mesh.Metres.Length; index++)
        {
            Assert.Equal((mesh.VerticesMm[index].X - mesh.Origin.X) / 1000f, mesh.Metres[index].X, 1e-3f);
            Assert.Equal((mesh.VerticesMm[index].Z - mesh.Origin.Z) / 1000f, mesh.Metres[index].Y, 1e-3f);
        }
    }

    // Property (fixed seed): over the strokes of the property test of story 039, the triangles of each simple piece
    // cover it exactly and do not overlap. Piece by piece: a stroke of the grid may go back over itself, and then its
    // pieces overlap each other, or a bend of 180° is not a simple polygon (CA-H038-3 holds up to 135°); the
    // simulation rejects such a plan (junction_angle), and the drawing only must not hang on it.
    [Fact]
    public void GridStrokes_ArePartitionedExactly_WithoutOverlaps()
    {
        var random = new Random(39);
        var (checkedPieces, skipped) = (0, 0);
        for (var trial = 0; trial < 400; trial++)
        {
            var points = GridStroke(random);
            var pieces = PiecesOf(WideMm, [points]);

            foreach (var piece in pieces.Pieces)
            {
                var alone = pieces with { Pieces = [piece] };
                var mesh = PlanPieceMesh.Of(alone, Unsplit);
                if (!IsSimple([.. piece.Contour.Select(index => pieces.Vertices[index])]))
                {
                    skipped++;
                    continue;
                }

                checkedPieces++;
                AssertPartition(alone, mesh, exact: true, string.Join(" → ", points));

                // Review m3: the valley always splits the edges at a cell, and the rounding of the split points on
                // the inner side of a sharp kink must not leave a ring that is not drawn whole.
                AssertPartition(alone, PlanPieceMesh.Of(alone, CellMm), exact: false, string.Join(" → ", points));
            }
        }

        Assert.True(skipped * 10 < checkedPieces, $"{skipped} pieces skipped of {checkedPieces + skipped}");
    }

    // Review m2: pieces with no vertex draw nothing and do not throw.
    [Fact]
    public void PiecesWithEmptyContours_DrawNothing()
    {
        var pieces = new PlanPieceSet([], [new PlanPiece(PlanMarkClass.Buildable, [])], []);

        var drawn = Record.Exception(() => PlanPieceMesh.Of(pieces, CellMm));

        Assert.Null(drawn);
        Assert.Empty(PlanPieceMesh.Of(pieces, CellMm).Parts);
    }

    internal static Mm2[][] Scenario(string name) => name switch
    {
        "crossing" => [[new(80_000, 100_000), new(120_000, 100_000)], [new(100_000, 80_000), new(100_000, 120_000)]],
        "t_junction" => [[new(80_000, 100_000), new(120_000, 100_000)], [new(100_000, 100_000), new(100_000, 120_000)]],
        "kinks" => [[new(80_000, 100_000), new(100_000, 100_000), new(100_000, 120_000), new(85_000, 125_000)]],

        // CA-H038-2: the zigzag of caminomal2.png, with turns of 30°, 60°, 90° and 150°, and a stroke that crosses it.
        "caminomal2" =>
        [
            [
                new(80_000, 100_000), new(120_000, 100_000), new(137_320, 110_000), new(154_640, 100_000),
                new(164_640, 117_320), new(164_640, 97_320),
            ],
            [new(95_000, 91_340), new(105_000, 108_660)],
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    // The pieces the simulation gives for the strokes, rounded as the tool rounds them, with no network around.
    internal static PlanPieceSet PiecesOf(int widthMm, Mm2[][] strokes)
    {
        var plan = new RoadPlanAssembler(widthMm, 0, TestStrokeLimits.Dirt)
            .Assemble([.. strokes.Select(stroke => new PlanStroke(stroke))]).Plan;
        var pieces = RoadPlanPieces.Of(plan, new NoNetwork(), new PieceRules());

        return new PlanPieceSet(
            [.. pieces.Vertices.Select(vertex => new PlanPointMm(vertex.X, vertex.Z))],
            [.. pieces.Pieces.Select(piece => new PlanPiece(PlanMarkClass.Unknown, piece.Contour))],
            [.. pieces.Border.Select(edge => new PlanEdge(edge.From, edge.To))]);
    }

    internal static void AssertPartition(PlanPieceSet pieces, PlanMesh mesh, bool exact, string label = "")
    {
        var triangles = TrianglesOf(mesh);
        Assert.All(triangles, triangle => Assert.True(DoubleArea(triangle) > 0, $"Flat or turned triangle {label}"));

        var expected = pieces.Pieces.Sum(piece => Math.Abs(DoubleArea([.. piece.Contour.Select(index => pieces.Vertices[index])])));
        var covered = triangles.Sum(DoubleArea);
        if (exact)
        {
            Assert.True(expected == covered, $"Covered {covered} of {expected} (twice the mm²) {label}");
        }
        else
        {
            Assert.InRange(covered, expected - (2 * Perimeter(pieces)), expected + (2 * Perimeter(pieces)));
        }

        AssertNoOverlaps(triangles, label);
    }

    // Swept by their west ends: only triangles whose spans along x cross can share a point, so large meshes are quick.
    private static void AssertNoOverlaps(List<PlanPointMm[]> triangles, string label)
    {
        var swept = triangles
            .Select(points => (Points: points, West: points.Min(point => point.X), East: points.Max(point => point.X)))
            .OrderBy(triangle => triangle.West)
            .ToList();
        for (var first = 0; first < swept.Count; first++)
        {
            for (var second = first + 1; second < swept.Count && swept[second].West < swept[first].East; second++)
            {
                Assert.False(
                    Overlap(swept[first].Points, swept[second].Points),
                    $"Triangles {string.Join(' ', swept[first].Points)} and {string.Join(' ', swept[second].Points)} overlap {label}");
            }
        }
    }

    private static List<PlanPointMm[]> TrianglesOf(PlanMesh mesh)
    {
        var triangles = new List<PlanPointMm[]>();
        foreach (var part in mesh.Parts)
        {
            for (var index = 0; index < part.Triangles.Length; index += 3)
            {
                triangles.Add([.. part.Triangles.Skip(index).Take(3).Select(vertex => mesh.VerticesMm[vertex])]);
            }
        }

        return triangles;
    }

    private static long Cross(PlanPointMm origin, PlanPointMm a, PlanPointMm b) =>
        ((long)(a.X - origin.X) * (b.Z - origin.Z)) - ((long)(a.Z - origin.Z) * (b.X - origin.X));

    private static long DoubleArea(PlanPointMm[] polygon) =>
        Enumerable.Range(0, polygon.Length).Sum(index => Cross(default, polygon[index], polygon[(index + 1) % polygon.Length]));

    // Two anticlockwise triangles share no inner point when an edge of one leaves the other wholly outside it.
    private static bool Overlap(PlanPointMm[] first, PlanPointMm[] second) =>
        !Separates(first, second) && !Separates(second, first);

    private static bool Separates(PlanPointMm[] triangle, PlanPointMm[] other) =>
        Enumerable.Range(0, 3).Any(edge => other.All(point => Cross(triangle[edge], triangle[(edge + 1) % 3], point) <= 0));

    // No two sides that are not neighbours touch, and no two neighbours fold back over each other.
    private static bool IsSimple(PlanPointMm[] polygon)
    {
        var count = polygon.Length;
        for (var first = 0; first < count; first++)
        {
            for (var second = first + 1; second < count; second++)
            {
                var neighbours = second == first + 1 || (first == 0 && second == count - 1);
                var (a, b) = (polygon[first], polygon[(first + 1) % count]);
                var (c, d) = (polygon[second], polygon[(second + 1) % count]);
                if (neighbours ? FoldsBack(a, b, c, d) : Touch(a, b, c, d))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // Two sides in line that share a corner and point back over each other.
    private static bool FoldsBack(PlanPointMm a, PlanPointMm b, PlanPointMm c, PlanPointMm d)
    {
        var (shared, one, other) = b == c ? (b, a, d) : (a, b, c);
        return Cross(shared, one, other) == 0
            && (((long)(one.X - shared.X) * (other.X - shared.X)) + ((long)(one.Z - shared.Z) * (other.Z - shared.Z))) > 0;
    }

    private static bool Touch(PlanPointMm a, PlanPointMm b, PlanPointMm c, PlanPointMm d)
    {
        var (abc, abd, cda, cdb) = (Cross(a, b, c), Cross(a, b, d), Cross(c, d, a), Cross(c, d, b));
        if (Math.Sign(abc) * Math.Sign(abd) < 0 && Math.Sign(cda) * Math.Sign(cdb) < 0)
        {
            return true;
        }

        return (abc == 0 && Within(a, b, c)) || (abd == 0 && Within(a, b, d))
            || (cda == 0 && Within(c, d, a)) || (cdb == 0 && Within(c, d, b));
    }

    private static bool Within(PlanPointMm a, PlanPointMm b, PlanPointMm point) =>
        Math.Min(a.X, b.X) <= point.X && point.X <= Math.Max(a.X, b.X)
        && Math.Min(a.Z, b.Z) <= point.Z && point.Z <= Math.Max(a.Z, b.Z);

    private static long Perimeter(PlanPieceSet pieces) =>
        pieces.Pieces.Sum(piece => (long)Enumerable.Range(0, piece.Contour.Length).Sum(index => Distance(
            Key(pieces.Vertices[piece.Contour[index]], pieces.Vertices[piece.Contour[(index + 1) % piece.Contour.Length]]))));

    private static HashSet<(PlanPointMm, PlanPointMm)> InnerEdges(PlanPieceSet pieces)
    {
        var count = new Dictionary<(PlanPointMm, PlanPointMm), int>();
        foreach (var piece in pieces.Pieces)
        {
            for (var index = 0; index < piece.Contour.Length; index++)
            {
                var key = Key(pieces.Vertices[piece.Contour[index]], pieces.Vertices[piece.Contour[(index + 1) % piece.Contour.Length]]);
                count[key] = count.GetValueOrDefault(key) + 1;
            }
        }

        return [.. count.Where(pair => pair.Value > 1).Select(pair => pair.Key)];
    }

    private static IEnumerable<(PlanPointMm, PlanPointMm)> Segments(PlanMesh mesh, ImmutableArray<int> indices, bool triangles = false)
    {
        if (!triangles)
        {
            for (var index = 0; index < indices.Length; index += 2)
            {
                yield return Key(mesh.VerticesMm[indices[index]], mesh.VerticesMm[indices[index + 1]]);
            }

            yield break;
        }

        for (var index = 0; index < indices.Length; index += 3)
        {
            for (var corner = 0; corner < 3; corner++)
            {
                yield return Key(mesh.VerticesMm[indices[index + corner]], mesh.VerticesMm[indices[index + ((corner + 1) % 3)]]);
            }
        }
    }

    private static (PlanPointMm, PlanPointMm) Key(PlanPointMm a, PlanPointMm b) =>
        (a.X, a.Z).CompareTo((b.X, b.Z)) <= 0 ? (a, b) : (b, a);

    private static double Distance((PlanPointMm A, PlanPointMm B) segment) =>
        Math.Sqrt(Math.Pow(segment.A.X - segment.B.X, 2) + Math.Pow(segment.A.Z - segment.B.Z, 2));

    private static List<(int, int, int, int)> Sorted(IEnumerable<(PlanPointMm A, PlanPointMm B)> segments) =>
        [.. segments.Select(segment => (segment.A.X, segment.A.Z, segment.B.X, segment.B.Z)).Order()];

    private static double Length(IEnumerable<(PlanPointMm, PlanPointMm)> segments) => segments.Sum(Distance);

    // The strokes of the property test of story 039: 3 to 6 points on a grid of 5 × 5 at 10 m, one in four moved.
    internal static Mm2[] GridStroke(Random random)
    {
        var points = new List<Mm2>();
        var count = random.Next(3, 7);
        while (points.Count < count)
        {
            var point = new Mm2(80_000 + (10_000 * random.Next(5)), 80_000 + (10_000 * random.Next(5)));
            if (random.Next(4) == 0)
            {
                point = new(point.X + random.Next(-3, 4), point.Z + random.Next(-3, 4));
            }

            if ((points.Count == 0 || points[^1] != point) && (points.Count < count - 1 || points[0] != point))
            {
                points.Add(point);
            }
        }

        return [.. points];
    }
}

/// <summary>A network with no roads: the plan of story 040 joins nothing built (046).</summary>
internal sealed class NoNetwork : IRoadNetworkReader
{
    public RoadNode Node(RoadNodeId id) => throw new NotSupportedException();

    public RoadSection Section(RoadSectionId id) => throw new NotSupportedException();

    public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => throw new NotSupportedException();

    public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => [];
}

/// <summary>The rules of the dirt road of data/ the pieces need: the shape and the limits of a junction.</summary>
internal sealed class PieceRules : IRoadRulesReader
{
    private const int NarrowWidthMm = 1_500;

    public int MinNodeSpacingMm => TestStrokeLimits.Junctions.MinNodeSpacingMm;

    public int MaxRoadWidthMm => 4_000;

    public JunctionShape JunctionShape => new(1_000, 4_000, TestStrokeLimits.ToleranceMm);

    public JunctionLimits JunctionLimits => TestStrokeLimits.Junctions;

    public RoadElevationRules Elevation => throw new NotSupportedException();

    public ImmutableArray<RoadTypeLimits> Types => [new RoadTypeLimits(TestStrokeLimits.MinRadiusMm, NarrowWidthMm, 4_000)];

    public ImmutableArray<Duration> SurfaceWorkPerM2 => [];
}

/// <summary>
/// The rules of <see cref="PieceRules"/>, but the spacing of the nodes, which only the cut reads, throws: a geometry
/// the topology cannot take (review M1).
/// </summary>
internal sealed class FailingPieceRules : IRoadRulesReader
{
    private readonly PieceRules _rules = new();

    /// <summary>How many times the cut asked for the spacing.</summary>
    public int Calls { get; private set; }

    public int MinNodeSpacingMm
    {
        get
        {
            Calls++;
            throw new InvalidOperationException("The topology cannot take this plan.");
        }
    }

    public int MaxRoadWidthMm => _rules.MaxRoadWidthMm;

    public JunctionShape JunctionShape => _rules.JunctionShape;

    public JunctionLimits JunctionLimits => _rules.JunctionLimits;

    public RoadElevationRules Elevation => _rules.Elevation;

    public ImmutableArray<RoadTypeLimits> Types => _rules.Types;

    public ImmutableArray<Duration> SurfaceWorkPerM2 => _rules.SurfaceWorkPerM2;
}
