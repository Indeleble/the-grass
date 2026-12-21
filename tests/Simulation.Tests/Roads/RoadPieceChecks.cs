using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>A road as drawn: its axis through the given points and its width.</summary>
internal readonly record struct DrawnRoad(Mm2[] Points, int WidthMm);

/// <summary>
/// The invariant I9 of pruebas.md (herramientas de trazado) over the pieces of a plan: the pieces are disjoint but
/// for their borders, and together they cover the bands of the roads and nothing far from them.
/// </summary>
internal static class RoadPieceChecks
{
    // Between two samples along an axis, and how far in from its edges the band is sampled.
    private const int SampleStepMm = 500;
    private const int EdgeMarginMm = 50;

    // The geometric tolerance of data/logistics/roads/junctions.jsonc: a point this close to an edge is on it.
    private const int ToleranceMm = 1;

    public static void AssertPartition(RoadPieces pieces, params DrawnRoad[] roads)
    {
        AssertSimpleAndAnticlockwise(pieces);
        var edges = EdgesOf(pieces);
        Assert.Equal(edges.Count, edges.Distinct().Count());
        AssertNoEdgesMeet(pieces, edges);
        AssertBorder(pieces, edges);
        AssertNearTheRoads(pieces, roads);
        foreach (var road in roads)
        {
            AssertBandCovered(pieces, road);
        }
    }

    /// <summary>
    /// Every contour simple and anticlockwise, and no edge of one piece meets one of another, but for the pairs
    /// whose overlap is accepted.
    /// </summary>
    public static void AssertNoEdgesMeet(RoadPieces pieces, Func<RoadPiece, RoadPiece, bool> mayOverlap)
    {
        AssertSimpleAndAnticlockwise(pieces);
        var all = pieces.Pieces;
        for (var i = 0; i < all.Length; i++)
        {
            AssertNoEdgesMeet(pieces, EdgesOf(all[i]));
            for (var j = i + 1; j < all.Length; j++)
            {
                if (!mayOverlap(all[i], all[j]))
                {
                    AssertNoEdgesMeet(pieces, EdgesOf(all[i]), EdgesOf(all[j]));
                }
            }
        }
    }

    /// <summary>How many closed loops the edges of the border make, joined at the vertices they share.</summary>
    public static int BorderLoops(RoadPieces pieces)
    {
        var label = Enumerable.Range(0, pieces.Vertices.Length).ToArray();
        int Root(int vertex) => label[vertex] == vertex ? vertex : label[vertex] = Root(label[vertex]);
        foreach (var edge in pieces.Border)
        {
            label[Root(edge.From)] = Root(edge.To);
        }

        return pieces.Border.SelectMany(edge => new[] { edge.From, edge.To }).Select(Root).Distinct().Count();
    }

    /// <summary>The pieces whose contour winds round the point.</summary>
    public static List<RoadPiece> Containing(RoadPieces pieces, Mm2 point) =>
        [.. pieces.Pieces.Where(piece => JunctionOverlap.Contains(pieces.Vertices.AsSpan(), piece.Contour.AsSpan(), point))];

    public static Mm2[] PositionsOf(RoadPieces pieces, RoadPiece piece) =>
        [.. piece.Contour.Select(index => pieces.Vertices[index])];

    public static bool IsOnAnEdge(RoadPieces pieces, Mm2 point) => EdgesOf(pieces).Any(edge =>
        SquaredDistanceToSegment(point, pieces.Vertices[edge.From], pieces.Vertices[edge.To]) <= (double)ToleranceMm * ToleranceMm * 4);

    public static List<RoadPieceEdge> EdgesOf(RoadPieces pieces) =>
        [.. pieces.Pieces.SelectMany(piece => piece.Contour.Select((from, i) =>
            new RoadPieceEdge(from, piece.Contour[(i + 1) % piece.Contour.Length])))];

    private static List<RoadPieceEdge> EdgesOf(RoadPiece piece) =>
        [.. piece.Contour.Select((from, i) => new RoadPieceEdge(from, piece.Contour[(i + 1) % piece.Contour.Length]))];

    private static void AssertNoEdgesMeet(RoadPieces pieces, List<RoadPieceEdge> first, List<RoadPieceEdge> second)
    {
        var v = pieces.Vertices;
        foreach (var one in first)
        {
            foreach (var other in second)
            {
                var (a, b, c, d) = (v[one.From], v[one.To], v[other.From], v[other.To]);
                Assert.False(Meet(a, b, c, d), $"edges {a}-{b} and {c}-{d} meet");
            }
        }
    }

    private static void AssertSimpleAndAnticlockwise(RoadPieces pieces)
    {
        foreach (var piece in pieces.Pieces)
        {
            Assert.True(piece.Contour.Length >= 3, $"{piece.Kind} {piece.Id}/{piece.Index} has no area");
            Assert.Equal(piece.Contour.Length, piece.Contour.Distinct().Count());
            Int128 twice = 0;
            var points = PositionsOf(pieces, piece);
            for (var i = 1; i + 1 < points.Length; i++)
            {
                twice += Cross(points[0], points[i], points[i + 1]);
            }

            // South is +Z, so anticlockwise on the map is a negative cross product.
            Assert.True(twice < 0, $"{piece.Kind} {piece.Id}/{piece.Index} is not anticlockwise");
        }
    }

    private static void AssertNoEdgesMeet(RoadPieces pieces, List<RoadPieceEdge> edges)
    {
        var v = pieces.Vertices;
        for (var i = 0; i < edges.Count; i++)
        {
            for (var j = i + 1; j < edges.Count; j++)
            {
                var (a, b, c, d) = (v[edges[i].From], v[edges[i].To], v[edges[j].From], v[edges[j].To]);
                Assert.False(Meet(a, b, c, d), $"edges {a}-{b} and {c}-{d} meet");
            }
        }
    }

    // Every edge of the border is an edge of a piece, and the border closes: as many edges leave each vertex as
    // reach it.
    private static void AssertBorder(RoadPieces pieces, List<RoadPieceEdge> edges)
    {
        Assert.Subset(edges.ToHashSet(), pieces.Border.ToHashSet());
        Assert.NotEmpty(pieces.Border);
        var leaving = pieces.Border.GroupBy(edge => edge.From).Select(group => (group.Key, group.Count())).Order();
        var reaching = pieces.Border.GroupBy(edge => edge.To).Select(group => (group.Key, group.Count())).Order();
        Assert.Equal(leaving, reaching);
    }

    // No vertex further from every road than its half width, the longest tangent and the corner radius a
    // junction may reach out along it.
    private static void AssertNearTheRoads(RoadPieces pieces, DrawnRoad[] roads)
    {
        var shape = RoadRulesOfData.Rules.JunctionShape;
        foreach (var vertex in pieces.Vertices)
        {
            var near = roads.Any(road => Enumerable.Range(0, road.Points.Length - 1).Any(k =>
            {
                var reach = (road.WidthMm / 2.0) + shape.MaxTangentMm + shape.CornerRadiusMm;

                return SquaredDistanceToSegment(vertex, road.Points[k], road.Points[k + 1]) <= reach * reach;
            }));
            Assert.True(near, $"{vertex} is far from every road");
        }
    }

    // Every sample of the band is inside exactly one piece, or on the border between two.
    private static void AssertBandCovered(RoadPieces pieces, DrawnRoad road)
    {
        var half = (road.WidthMm / 2) - EdgeMarginMm;
        for (var k = 0; k + 1 < road.Points.Length; k++)
        {
            var (from, to) = (road.Points[k], road.Points[k + 1]);
            var length = Math.Sqrt(SquaredDistance(from, to));
            var (x, z) = ((to.X - from.X) / length, (to.Z - from.Z) / length);
            for (double along = 0; along <= length; along += SampleStepMm)
            {
                foreach (var side in new[] { -half, 0, half })
                {
                    var point = new Mm2(
                        (int)Math.Round(from.X + (x * along) + (z * side)), (int)Math.Round(from.Z + (z * along) - (x * side)));
                    var inside = Containing(pieces, point).Count;
                    Assert.True(inside == 1 || IsOnAnEdge(pieces, point), $"{point} is inside {inside} pieces");
                }
            }
        }
    }

    private static bool Meet(Mm2 a, Mm2 b, Mm2 c, Mm2 d)
    {
        var (abc, abd, cda, cdb) = (Side(a, b, c), Side(a, b, d), Side(c, d, a), Side(c, d, b));
        if (abc * abd < 0 && cda * cdb < 0)
        {
            return true;
        }

        // An end of one lying on the other, unless both share it.
        var shared = a == c || a == d || b == c || b == d;

        return !shared && (Touches(c, a, b) || Touches(d, a, b) || Touches(a, c, d) || Touches(b, c, d));
    }

    private static int Side(Mm2 a, Mm2 b, Mm2 point) => Int128.Sign(Cross(a, b, point));

    private static bool Touches(Mm2 point, Mm2 a, Mm2 b) => Side(a, b, point) == 0 && Within(point, a, b);

    private static bool Within(Mm2 point, Mm2 a, Mm2 b) =>
        point.X >= Math.Min(a.X, b.X) && point.X <= Math.Max(a.X, b.X)
        && point.Z >= Math.Min(a.Z, b.Z) && point.Z <= Math.Max(a.Z, b.Z);

    private static Int128 Cross(Mm2 o, Mm2 a, Mm2 b) =>
        ((Int128)((long)a.X - o.X) * ((long)b.Z - o.Z)) - ((Int128)((long)a.Z - o.Z) * ((long)b.X - o.X));

    private static double SquaredDistance(Mm2 a, Mm2 b) =>
        (((double)a.X - b.X) * ((double)a.X - b.X)) + (((double)a.Z - b.Z) * ((double)a.Z - b.Z));

    public static double SquaredDistanceToSegment(Mm2 p, Mm2 a, Mm2 b)
    {
        var (dx, dz) = ((double)b.X - a.X, (double)b.Z - a.Z);
        var length = (dx * dx) + (dz * dz);
        var t = length == 0 ? 0 : Math.Clamp(((((double)p.X - a.X) * dx) + (((double)p.Z - a.Z) * dz)) / length, 0, 1);
        var (x, z) = (a.X + (t * dx) - p.X, a.Z + (t * dz) - p.Z);

        return (x * x) + (z * z);
    }
}
