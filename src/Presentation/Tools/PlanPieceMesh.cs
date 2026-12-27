using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading;

// The cap of the refinement cannot be reached through the public surface.
[assembly: InternalsVisibleTo("TheGrass.Presentation.Tests")]

namespace TheGrass.Presentation.Tools;

/// <summary>A point of the plan seen from above, in whole millimetres of the map.</summary>
public readonly record struct PlanPointMm(int X, int Z);

/// <summary>An edge of the border of the pieces: two indices of their vertices that only one piece has.</summary>
public readonly record struct PlanEdge(int From, int To);

/// <summary>One piece of the plan as it is drawn: its class and its contour, anticlockwise, by vertex index.</summary>
/// <param name="ChangesExisting">It is or takes part of a built road the plan changes (ADR-0017 D9, story 046).</param>
public sealed record PlanPiece(PlanMarkClass Class, ImmutableArray<int> Contour, bool ChangesExisting = false);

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
/// <param name="Failure">Why some piece was only partly cut into triangles (story 065b), or null if all were cut.</param>
public sealed record PlanMesh(
    PlanPointMm Origin,
    ImmutableArray<PlanPointMm> VerticesMm,
    ImmutableArray<Vector2> Metres,
    ImmutableArray<PlanMeshPart> Parts,
    string? Failure = null)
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
    public static PlanMesh Of(PlanPieceSet pieces, int maxEdgeMm) => Of(pieces, maxEdgeMm, EarCutting.Of);

    /// <summary>
    /// The mesh with the ears of each contour as they are cut, before the inside of the pieces is refined (story
    /// 101b): what the measure of the cut of story 059 looks at.
    /// </summary>
    public static PlanMesh EarsOnly(PlanPieceSet pieces, int maxEdgeMm) =>
        Of(pieces, maxEdgeMm, EarCutting.Of, refinesInside: false);

    /// <param name="earsOf">The triangles of a ring, three of its positions each, and whether they cover it all.</param>
    internal static PlanMesh Of(
        PlanPieceSet pieces, int maxEdgeMm, Func<ImmutableArray<PlanPointMm>, PlanEars> earsOf, bool refinesInside = true,
        CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEdgeMm);
        if (pieces.Pieces.IsEmpty)
        {
            return PlanMesh.Empty;
        }

        var builder = new PlanMeshBuilder(pieces, maxEdgeMm, earsOf) { RefinesInside = refinesInside, Cancel = cancel };
        foreach (var piece in pieces.Pieces)
        {
            builder.Add(piece);
        }

        return builder.ToMesh();
    }
}

/// <summary>
/// The mesh of the pieces, with the triangles of each piece kept while its geometry does not change (story 059): the
/// answer of the preview, which only gives the classes, and a click that changes one piece cut no other into ears.
/// </summary>
public sealed class PlanMeshCache
{
    private Dictionary<PlanRing, PlanEars> _kept = [];
    private Dictionary<PlanRing, PlanEars> _used = [];

    // Of the mesh being built: the cache is used by one job at a time.
    private CancellationToken _cancel;

    /// <summary>How many rings of pieces have been cut into ears.</summary>
    public int Triangulations { get; private set; }

    /// <summary>How many rings of pieces have had their inside refined.</summary>
    public int Refinements { get; private set; }

    /// <inheritdoc cref="PlanPieceMesh.Of(PlanPieceSet, int)"/>
    public PlanMesh Of(PlanPieceSet pieces, int maxEdgeMm) => OfCancellable(pieces, maxEdgeMm, CancellationToken.None);

    /// <inheritdoc cref="PlanPieceMesh.Of(PlanPieceSet, int)"/>
    /// <param name="cancel">Checked between the pieces, in the worker of the preview (story 062).</param>
    public PlanMesh OfCancellable(PlanPieceSet pieces, int maxEdgeMm, CancellationToken cancel)
    {
        // Each piece has one ring: the check before its ears is the one between the pieces. A cancelled mesh keeps
        // the rings it already cut among those of the last one, and they are still the ears of those rings.
        _cancel = cancel;
        var mesh = PlanPieceMesh.Of(pieces, maxEdgeMm, EarsOf, cancel: cancel);

        // Only the rings of the last mesh are kept, so a long drawing does not make the cache grow.
        (_kept, _used) = (_used, _kept);
        _used.Clear();
        return mesh;
    }

    private PlanEars EarsOf(ImmutableArray<PlanPointMm> ring)
    {
        _cancel.ThrowIfCancellationRequested();
        var key = new PlanRing(ring);
        if (!_used.TryGetValue(key, out var ears))
        {
            if (!_kept.TryGetValue(key, out ears))
            {
                ears = EarCutting.Of(ring);
                Triangulations++;
            }

            _used[key] = ears;
        }

        return ears;
    }
}

/// <summary>The triangles of a ring, three of its positions each, and whether the cut reached its end.</summary>
/// <param name="Complete">False when the ring is not simple and the cut ran out of ears before its last triangle.</param>
internal readonly record struct PlanEars(ImmutableArray<int> Triangles, bool Complete);

/// <summary>A ring of a piece by its points, equal to another with the same points in the same order.</summary>
internal readonly struct PlanRing(ImmutableArray<PlanPointMm> points) : IEquatable<PlanRing>
{
    private readonly ImmutableArray<PlanPointMm> _points = points;

    public bool Equals(PlanRing other) => _points.AsSpan().SequenceEqual(other._points.AsSpan());

    public override bool Equals(object? obj) => obj is PlanRing other && Equals(other);

    // Only a key of the cache, in memory: the hash is never saved nor compared between runs.
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var point in _points)
        {
            hash.Add(point);
        }

        return hash.ToHashCode();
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

    // Technical value: a part of a split edge may pass the step by the rounding of its ends to the millimetre, and no
    // side that long is halved inside a piece.
    private const int RoundingMm = 2;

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
    private readonly List<int> _ears = [];
    private readonly PlanRefinement _refinement;
    private readonly Func<ImmutableArray<PlanPointMm>, PlanEars> _earsOf;
    private string? _failure;

    public PlanMeshBuilder(PlanPieceSet pieces, int maxEdgeMm, Func<ImmutableArray<PlanPointMm>, PlanEars> earsOf)
    {
        (_pieces, _maxEdgeMm, _earsOf) = (pieces, maxEdgeMm, earsOf);
        _refinement = new PlanRefinement(_vertices, (long)maxEdgeMm + RoundingMm);
        _ofVertex = new int[pieces.Vertices.Length];
        Array.Fill(_ofVertex, -1);
        foreach (var edge in pieces.Border)
        {
            _border.Add(Ordered(edge.From, edge.To));
        }

        _triangles = [.. Enumerable.Range(0, ClassCount).Select(_ => new List<int>())];
        _lines = [.. Enumerable.Range(0, ClassCount).Select(_ => new List<int>())];
    }

    /// <summary>False to keep the ears as they are cut, with nothing added inside the pieces.</summary>
    public bool RefinesInside { get; init; } = true;

    /// <summary>Checked while the inside of a piece is refined.</summary>
    public CancellationToken Cancel { get; init; }

    public void Add(PlanPiece piece)
    {
        var lines = _lines[(int)piece.Class];
        _ring.Clear();
        for (var index = 0; index < piece.Contour.Length; index++)
        {
            AddEdge(piece.Contour[index], piece.Contour[(index + 1) % piece.Contour.Length], lines);
        }

        var points = ImmutableArray.CreateBuilder<PlanPointMm>(_ring.Count);
        foreach (var vertex in _ring)
        {
            points.Add(_vertices[vertex]);
        }

        var ears = _earsOf(points.MoveToImmutable());
        _ears.Clear();
        foreach (var position in ears.Triangles)
        {
            _ears.Add(_ring[position]);
        }

        // A piece not cut whole has faces that overlap or are missing, and halving their sides may never end.
        if (RefinesInside && ears.Complete)
        {
            if (!_refinement.Refine(_ears, _triangles[(int)piece.Class], cancel: Cancel))
            {
                _failure ??= $"a piece of {_ring.Count} vertices reached the cap of its inside and was left as its ears";
            }
        }
        else
        {
            _triangles[(int)piece.Class].AddRange(_ears);
        }

        // The first piece that fails is told: one is enough to know the plan is not drawn whole.
        if (!ears.Complete)
        {
            _failure ??= $"a piece of {_ring.Count} vertices is not a simple polygon and was only partly cut into triangles";
        }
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

        return new PlanMesh(origin, [.. _vertices], [.. metres], [.. parts], _failure);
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
    /// <param name="ring">The polygon by its points, in either turn.</param>
    /// <returns>Three positions of the ring per triangle, anticlockwise, and whether they cover it all.</returns>
    public static PlanEars Of(ImmutableArray<PlanPointMm> ring) =>
        ring.Length < 3 ? new PlanEars([], true) : new EarCutter(ring).Cut();

    public static long SquaredDistance(PlanPointMm a, PlanPointMm b) =>
        ((long)(a.X - b.X) * (a.X - b.X)) + ((long)(a.Z - b.Z) * (a.Z - b.Z));

    public static bool IsInsideOrOn(PlanPointMm a, PlanPointMm b, PlanPointMm c, PlanPointMm point) =>
        Cross(a, b, point) >= 0 && Cross(b, c, point) >= 0 && Cross(c, a, point) >= 0;

    public static long Cross(PlanPointMm origin, PlanPointMm a, PlanPointMm b) =>
        ((long)(a.X - origin.X) * (b.Z - origin.Z)) - ((long)(a.Z - origin.Z) * (b.X - origin.X));
}

/// <summary>
/// One cut by ears (story 059): it always takes the ear with the shortest new side, the first one in the ring on a tie,
/// so the triangles stay as short as the split edges let them and follow the relief, instead of fanning out from one
/// corner across the whole piece. Those are the ears of story 040, found without walking the whole ring for each
/// triangle: the ears wait sorted by (side, position), and a corner is looked at again only when one of its neighbours
/// is cut or the vertex that kept it from being an ear is.
/// </summary>
internal sealed class EarCutter
{
    // By position in the ring, turned anticlockwise; a cut position has no neighbours (-1).
    private readonly PlanPointMm[] _points;
    private readonly int[] _ofPosition;
    private readonly int[] _previous;
    private readonly int[] _next;

    // The new side of each ear while it is one (-1 otherwise), and the vertex inside the triangle of each corner
    // that is not one, with the corners each vertex keeps from being ears.
    private readonly long[] _side;
    private readonly int[] _blocker;
    private readonly List<int>?[] _blocks;
    private readonly PriorityQueue<int, (long Side, int At)> _ears = new();
    private readonly PlanPointGrid _grid;
    private int _left;
    private int _anyLeft;

    public EarCutter(ImmutableArray<PlanPointMm> ring)
    {
        var count = ring.Length;
        var reversed = DoubleArea(ring) < 0;
        (_ofPosition, _points, _previous, _next) = (new int[count], new PlanPointMm[count], new int[count], new int[count]);
        for (var at = 0; at < count; at++)
        {
            _ofPosition[at] = reversed ? count - 1 - at : at;
            _points[at] = ring[_ofPosition[at]];
            (_previous[at], _next[at]) = ((at + count - 1) % count, (at + 1) % count);
        }

        (_side, _blocker, _blocks) = (new long[count], new int[count], new List<int>?[count]);
        Array.Fill(_side, -1);
        _grid = new PlanPointGrid(_points);
        _left = count;
    }

    public PlanEars Cut()
    {
        for (var at = 0; at < _points.Length; at++)
        {
            Look(at);
        }

        // A polygon that is not simple has no ear at some point: what is left of it is not drawn, never a loop, and
        // the cut says so (story 065b) instead of passing for whole.
        var triangles = ImmutableArray.CreateBuilder<int>(3 * (_points.Length - 2));
        while (_left > 3 && TryShortestEar(out var at))
        {
            AddTriangle(triangles, _previous[at]);
            CutOff(at);
        }

        var complete = _left < 3;
        if (_left == 3)
        {
            var first = Math.Min(_anyLeft, Math.Min(_next[_anyLeft], _previous[_anyLeft]));
            var cross = EarCutting.Cross(_points[first], _points[_next[first]], _points[_previous[first]]);
            if (cross > 0)
            {
                AddTriangle(triangles, first);
            }

            // What is left of a simple polygon never turns clockwise; at most it is flat, from vertices in line.
            complete = cross >= 0;
        }

        return new PlanEars(triangles.ToImmutable(), complete);
    }

    private void AddTriangle(ImmutableArray<int>.Builder triangles, int first)
    {
        triangles.Add(_ofPosition[first]);
        triangles.Add(_ofPosition[_next[first]]);
        triangles.Add(_ofPosition[_next[_next[first]]]);
    }

    private void CutOff(int at)
    {
        var (previous, next) = (_previous[at], _next[at]);
        (_next[previous], _previous[next], _previous[at], _next[at]) = (next, previous, -1, -1);
        (_left, _anyLeft) = (_left - 1, next);
        Forget(at);
        _grid.Remove(at);
        Look(previous);
        Look(next);
        foreach (var corner in _blocks[at] ?? [])
        {
            if (_blocker[corner] == at && _next[corner] >= 0)
            {
                Look(corner);
            }
        }

        _blocks[at] = null;
    }

    private void Look(int at)
    {
        Forget(at);
        var (previous, next) = (_previous[at], _next[at]);
        var (a, b, c) = (_points[previous], _points[at], _points[next]);
        if (EarCutting.Cross(a, b, c) <= 0)
        {
            return;
        }

        var blocker = _grid.FirstIn(a, b, c, (previous, at, next));
        if (blocker >= 0)
        {
            _blocker[at] = blocker;
            (_blocks[blocker] ??= []).Add(at);
            return;
        }

        _side[at] = EarCutting.SquaredDistance(a, c);
        _ears.Enqueue(at, (_side[at], at));
    }

    // A corner that stopped being an ear stays in the queue until it reaches the front, and is dropped there.
    private void Forget(int at) => (_blocker[at], _side[at]) = (-1, -1);

    private bool TryShortestEar(out int at)
    {
        while (_ears.TryPeek(out at, out var key))
        {
            if (_side[at] == key.Side)
            {
                return true;
            }

            _ears.Dequeue();
        }

        return false;
    }

    private static long DoubleArea(ImmutableArray<PlanPointMm> ring)
    {
        var area = 0L;
        for (var index = 0; index < ring.Length; index++)
        {
            area += EarCutting.Cross(default, ring[index], ring[(index + 1) % ring.Length]);
        }

        return area;
    }
}

/// <summary>
/// The vertices of a ring in square cells about as long as its edges, so the vertices inside a small triangle are
/// found among those of a few cells, not among all of them.
/// </summary>
internal sealed class PlanPointGrid
{
    // Technical value: at most this many cells per vertex, so a ring of long edges spread far apart stays small.
    private const int CellsPerVertex = 4;

    private readonly PlanPointMm[] _points;
    private readonly long _minX;
    private readonly long _minZ;
    private readonly long _cellMm;
    private readonly int _columns;
    private readonly int[] _first;
    private readonly int[] _after;
    private readonly int[] _before;
    private readonly int[] _cellOf;

    public PlanPointGrid(PlanPointMm[] points)
    {
        _points = points;
        (_minX, _minZ) = (points.Min(point => (long)point.X), points.Min(point => (long)point.Z));
        var (width, depth) = (points.Max(point => (long)point.X) - _minX, points.Max(point => (long)point.Z) - _minZ);
        _cellMm = CellOf(points, width, depth);
        _columns = (int)(width / _cellMm) + 1;
        _first = new int[_columns * ((int)(depth / _cellMm) + 1)];
        Array.Fill(_first, -1);
        (_after, _before, _cellOf) = (new int[points.Length], new int[points.Length], new int[points.Length]);
        for (var at = 0; at < points.Length; at++)
        {
            _cellOf[at] = Cell(ColumnOf(points[at].X), RowOf(points[at].Z));
            (_after[at], _before[at]) = (_first[_cellOf[at]], -1);
            if (_first[_cellOf[at]] >= 0)
            {
                _before[_first[_cellOf[at]]] = at;
            }

            _first[_cellOf[at]] = at;
        }
    }

    /// <returns>The first vertex inside or on the triangle that is none of its corners, or -1.</returns>
    public int FirstIn(PlanPointMm a, PlanPointMm b, PlanPointMm c, (int A, int B, int C) corners)
    {
        var (lowColumn, highColumn) = (ColumnOf(Math.Min(a.X, Math.Min(b.X, c.X))), ColumnOf(Math.Max(a.X, Math.Max(b.X, c.X))));
        var (lowRow, highRow) = (RowOf(Math.Min(a.Z, Math.Min(b.Z, c.Z))), RowOf(Math.Max(a.Z, Math.Max(b.Z, c.Z))));
        for (var row = lowRow; row <= highRow; row++)
        {
            for (var column = lowColumn; column <= highColumn; column++)
            {
                for (var at = _first[Cell(column, row)]; at >= 0; at = _after[at])
                {
                    if (at != corners.A && at != corners.B && at != corners.C && EarCutting.IsInsideOrOn(a, b, c, _points[at]))
                    {
                        return at;
                    }
                }
            }
        }

        return -1;
    }

    public void Remove(int at)
    {
        var (before, after) = (_before[at], _after[at]);
        if (before >= 0)
        {
            _after[before] = after;
        }
        else
        {
            _first[_cellOf[at]] = after;
        }

        if (after >= 0)
        {
            _before[after] = before;
        }
    }

    // The mean edge of the ring, measured along its longer axis, doubled until the cells are few enough.
    private static long CellOf(PlanPointMm[] points, long width, long depth)
    {
        var edges = 0L;
        for (var at = 0; at < points.Length; at++)
        {
            var (from, to) = (points[at], points[(at + 1) % points.Length]);
            edges += Math.Max(Math.Abs((long)to.X - from.X), Math.Abs((long)to.Z - from.Z));
        }

        // Divided instead of multiplied, so the count of cells of a ring across the whole map cannot overflow.
        var (cell, most) = (Math.Max(1, edges / points.Length), (long)CellsPerVertex * points.Length);
        while ((width / cell) + 1 > most / ((depth / cell) + 1))
        {
            cell *= 2;
        }

        return cell;
    }

    private int ColumnOf(int x) => (int)((x - _minX) / _cellMm);

    private int RowOf(int z) => (int)((z - _minZ) / _cellMm);

    private int Cell(int column, int row) => (row * _columns) + column;
}
