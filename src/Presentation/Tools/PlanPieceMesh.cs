using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;

namespace TheGrass.Presentation.Tools;

/// <summary>A point of the plan seen from above, in whole millimetres of the map.</summary>
public readonly record struct PlanPointMm(int X, int Z);

/// <summary>An edge of the border of the pieces: two indices of their vertices that only one piece has.</summary>
public readonly record struct PlanEdge(int From, int To);

/// <summary>One piece of the plan as it is drawn: its class and its contour, anticlockwise, by vertex index.</summary>
public sealed record PlanPiece(PlanMarkClass Class, ImmutableArray<int> Contour);

/// <summary>
/// The pieces of the plan that the simulation partitions (story 040, ADR-0017 D9): one list of vertices they all
/// refer to by index, so neighbours share their border, and the edges of the border that only one piece has.
/// </summary>
public sealed record PlanPieceSet(
    ImmutableArray<PlanPointMm> Vertices, ImmutableArray<PlanPiece> Pieces, ImmutableArray<PlanEdge> Border)
{
    public static PlanPieceSet Empty { get; } = new([], [], []);
}

/// <summary>What is drawn of one class: its triangles and the segments of its border, by vertex index.</summary>
/// <param name="Triangles">Three indices per triangle, anticlockwise seen from above.</param>
/// <param name="BorderLines">Two indices per segment of the border.</param>
public sealed record PlanMeshPart(PlanMarkClass Class, ImmutableArray<int> Triangles, ImmutableArray<int> BorderLines);

/// <summary>The triangles of the pieces, over one list of vertices, in metres relative to a local origin.</summary>
/// <param name="Origin">The corner of the pieces the metres are measured from.</param>
/// <param name="VerticesMm">Each vertex in millimetres of the map.</param>
/// <param name="Metres">Each vertex in metres from <paramref name="Origin"/>: x and z.</param>
/// <param name="Parts">One per class that has pieces, in the order of the classes.</param>
public sealed record PlanMesh(
    PlanPointMm Origin, ImmutableArray<PlanPointMm> VerticesMm, ImmutableArray<Vector2> Metres, ImmutableArray<PlanMeshPart> Parts)
{
    public static PlanMesh Empty { get; } = new(default, [], [], []);
}

/// <summary>
/// Turns each contour of the pieces into triangles that do not overlap, so their transparency is constant, and keeps
/// one border per edge the partition has outside (story 040). No engine here: the game only uploads the result.
/// </summary>
public static class PlanPieceMesh
{
    /// <param name="maxEdgeMm">Longer edges are split so the drawing can follow the relief.</param>
    public static PlanMesh Of(PlanPieceSet pieces, int maxEdgeMm)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEdgeMm);
        if (pieces.Pieces.IsEmpty)
        {
            return PlanMesh.Empty;
        }

        var builder = new PlanMeshBuilder(pieces, maxEdgeMm);
        foreach (var piece in pieces.Pieces)
        {
            builder.Add(piece);
        }

        return builder.ToMesh();
    }
}

/// <summary>
/// The mesh of the pieces, kept piece by piece while the geometry of each does not change (story 059).
/// </summary>
public sealed class PlanMeshCache
{
    /// <summary>How many pieces have been cut into ears.</summary>
    public int Triangulations { get; private set; }

    /// <inheritdoc cref="PlanPieceMesh.Of"/>
    public PlanMesh Of(PlanPieceSet pieces, int maxEdgeMm)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        Triangulations += pieces.Pieces.Length;
        return PlanPieceMesh.Of(pieces, maxEdgeMm);
    }
}

/// <summary>
/// The mesh as its pieces are added: each contour with its long edges split, the same way for the two pieces that
/// share an edge, and cut into ears in whole millimetres, so the triangles cover it exactly.
/// </summary>
internal sealed class PlanMeshBuilder
{
    // Technical value: a metre in millimetres, the unit of the drawing.
    private const float MillimetresPerMetre = 1000f;

    private static readonly int ClassCount = Enum.GetValues<PlanMarkClass>().Length;

    private readonly PlanPieceSet _pieces;
    private readonly int _maxEdgeMm;
    private readonly List<PlanPointMm> _vertices = [];
    private readonly int[] _ofVertex;

    // Only looked up, never walked: the mesh vertex of each split point and the edges of the border.
    private readonly Dictionary<(int Low, int High, int Step), int> _ofSplit = [];
    private readonly HashSet<(int Low, int High)> _border = [];

    private readonly List<int>[] _triangles;
    private readonly List<int>[] _lines;
    private readonly List<int> _ring = [];

    public PlanMeshBuilder(PlanPieceSet pieces, int maxEdgeMm)
    {
        (_pieces, _maxEdgeMm) = (pieces, maxEdgeMm);
        _ofVertex = new int[pieces.Vertices.Length];
        Array.Fill(_ofVertex, -1);
        foreach (var edge in pieces.Border)
        {
            _border.Add(Ordered(edge.From, edge.To));
        }

        _triangles = [.. Enumerable.Range(0, ClassCount).Select(_ => new List<int>())];
        _lines = [.. Enumerable.Range(0, ClassCount).Select(_ => new List<int>())];
    }

    public void Add(PlanPiece piece)
    {
        var lines = _lines[(int)piece.Class];
        _ring.Clear();
        for (var index = 0; index < piece.Contour.Length; index++)
        {
            AddEdge(piece.Contour[index], piece.Contour[(index + 1) % piece.Contour.Length], lines);
        }

        EarCutting.Cut(_vertices, _ring, _triangles[(int)piece.Class]);
    }

    public PlanMesh ToMesh()
    {
        // Pieces with no vertex (empty contours) have no corner to measure from, and nothing to draw.
        if (_vertices.Count == 0)
        {
            return PlanMesh.Empty;
        }

        var origin = new PlanPointMm(_vertices.Min(vertex => vertex.X), _vertices.Min(vertex => vertex.Z));
        var metres = _vertices.Select(vertex => new Vector2(
            (vertex.X - origin.X) / MillimetresPerMetre, (vertex.Z - origin.Z) / MillimetresPerMetre));
        var parts = Enum.GetValues<PlanMarkClass>()
            .Where(markClass => _triangles[(int)markClass].Count > 0 || _lines[(int)markClass].Count > 0)
            .Select(markClass => new PlanMeshPart(markClass, [.. _triangles[(int)markClass]], [.. _lines[(int)markClass]]));

        return new PlanMesh(origin, [.. _vertices], [.. metres], [.. parts]);
    }

    private static (int Low, int High) Ordered(int first, int second) =>
        first < second ? (first, second) : (second, first);

    // The ring gets the start of the edge and its split points; the end is the start of the next edge.
    private void AddEdge(int from, int to, List<int> lines)
    {
        var (low, high) = Ordered(from, to);
        var steps = StepsOf(_pieces.Vertices[low], _pieces.Vertices[high]);
        var onBorder = _border.Contains((low, high));
        var previous = VertexOf(from);
        _ring.Add(previous);
        for (var step = 1; step <= steps; step++)
        {
            var next = step == steps ? VertexOf(to) : SplitOf(low, high, from == low ? step : steps - step, steps);
            if (step < steps)
            {
                _ring.Add(next);
            }

            if (onBorder)
            {
                lines.Add(previous);
                lines.Add(next);
            }

            previous = next;
        }
    }

    private int StepsOf(PlanPointMm low, PlanPointMm high)
    {
        var length = Math.Sqrt(Math.Pow((double)high.X - low.X, 2) + Math.Pow((double)high.Z - low.Z, 2));
        return Math.Max(1, (int)Math.Ceiling(length / _maxEdgeMm));
    }

    private int VertexOf(int index)
    {
        if (_ofVertex[index] < 0)
        {
            _ofVertex[index] = _vertices.Count;
            _vertices.Add(_pieces.Vertices[index]);
        }

        return _ofVertex[index];
    }

    // Measured always from the lower index, so that both pieces of an edge split it at the very same millimetres.
    private int SplitOf(int low, int high, int step, int steps)
    {
        if (!_ofSplit.TryGetValue((low, high, step), out var vertex))
        {
            var (from, to) = (_pieces.Vertices[low], _pieces.Vertices[high]);
            vertex = _vertices.Count;
            _vertices.Add(new PlanPointMm(
                from.X + RoundedShare(to.X - from.X, step, steps), from.Z + RoundedShare(to.Z - from.Z, step, steps)));
            _ofSplit.Add((low, high, step), vertex);
        }

        return vertex;
    }

    // length · step / steps to the nearest millimetre, halves away from zero.
    private static int RoundedShare(long length, int step, int steps)
    {
        var twice = 2 * length * step;
        return (int)(twice >= 0 ? (twice + steps) / (2L * steps) : -((-twice + steps) / (2L * steps)));
    }
}

/// <summary>
/// Cuts a simple polygon into triangles by ears, in whole millimetres: each ear is a convex corner whose triangle
/// holds no other vertex of the polygon, not even on its sides, so no triangle overlaps another and none makes a
/// vertex of a neighbour hang in the middle of its side.
/// </summary>
internal static class EarCutting
{
    /// <param name="ring">The polygon by vertex index, in either turn; it is consumed.</param>
    /// <param name="triangles">Gets three indices per triangle, anticlockwise.</param>
    public static void Cut(IReadOnlyList<PlanPointMm> vertices, List<int> ring, List<int> triangles)
    {
        if (DoubleArea(vertices, ring) < 0)
        {
            ring.Reverse();
        }

        // A polygon that is not simple has no ear at some point: what is left of it is not drawn, never a loop.
        while (ring.Count > 3 && ShortestEar(vertices, ring) is var at && at >= 0)
        {
            triangles.AddRange([ring[(at + ring.Count - 1) % ring.Count], ring[at], ring[(at + 1) % ring.Count]]);
            ring.RemoveAt(at);
        }

        if (ring.Count == 3 && Cross(vertices[ring[0]], vertices[ring[1]], vertices[ring[2]]) > 0)
        {
            triangles.AddRange(ring);
        }
    }

    // The ear with the shortest new side, the first one on a tie: the triangles stay as short as the split edges
    // let them, so they follow the relief, instead of fanning out from one corner across the whole piece.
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
