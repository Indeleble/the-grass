using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Indexing;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Derived index from a chunk to the stretches of the network whose axis touches it (ADR-0015 D1,
/// ADR-0016 D10). It narrows the candidates of <see cref="AxisQueries.ClosestPointOnAxis"/>, which decides.
/// It is not state: it is neither hashed nor saved, and is rebuilt by adding every stretch again.
/// </summary>
/// <remarks>
/// A chunk includes its borders, so an axis along a border or through a corner is in every chunk that shares
/// it. Only the axis is indexed: whoever asks adds the half width of the road to the radius.
/// </remarks>
public sealed class NetworkChunkIndex
{
    private readonly ChunkIndex<Entry> _chunks;

    // Only ever looked up by identifier.
    private readonly Dictionary<long, Stretch> _stretches = [];

    public NetworkChunkIndex(int chunksX, int chunksZ, int chunkSideMm) =>
        _chunks = new(chunksX, chunksZ, chunkSideMm);

    /// <param name="axis">The whole sampled axis of the stretch; it is copied.</param>
    /// <exception cref="InvalidOperationException">The stretch is already in the index.</exception>
    /// <exception cref="ArgumentException">The axis has fewer than two vertices.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A vertex is outside the map.</exception>
    public void Add(long segmentId, ReadOnlyMemory<Mm2> axis)
    {
        if (_stretches.ContainsKey(segmentId))
        {
            throw new InvalidOperationException($"Stretch {segmentId} is already in the index.");
        }

        Insert(segmentId, StretchOf(axis.Span));
    }

    /// <summary>Gives a stretch of the index a new axis; if the axis is refused, nothing changes.</summary>
    /// <exception cref="InvalidOperationException">The stretch is not in the index.</exception>
    public void Replace(long segmentId, ReadOnlyMemory<Mm2> axis)
    {
        var replacement = StretchOf(axis.Span);

        Remove(segmentId);
        Insert(segmentId, replacement);
    }

    /// <exception cref="InvalidOperationException">The stretch is not in the index.</exception>
    public void Remove(long segmentId)
    {
        if (!_stretches.Remove(segmentId, out var stretch))
        {
            throw new InvalidOperationException($"Stretch {segmentId} is not in the index.");
        }

        foreach (var chunk in stretch.Chunks)
        {
            _chunks.Remove(chunk, new(segmentId, chunk));
        }
    }

    /// <summary>The stretches that touch a chunk, in ascending identifier order.</summary>
    public IReadOnlyList<long> SegmentsIn(int chunk)
    {
        var entries = _chunks.InChunk(chunk);
        var segments = new long[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            segments[i] = entries[i].SegmentId;
        }

        return segments;
    }

    /// <summary>
    /// Every stretch that may have a point within the radius, and some that do not, each once and in
    /// ascending identifier order. Only the chunks that the square of the radius touches are read.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The radius is negative.</exception>
    public AxisCandidate[] CandidatesNear(Mm2 point, int radiusMm)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(radiusMm);

        var found = new SortedSet<long>();
        var square = ChunksTouching(
            ((long)point.X - radiusMm, (long)point.X + radiusMm),
            ((long)point.Z - radiusMm, (long)point.Z + radiusMm));
        foreach (var (x, z) in square)
        {
            foreach (var entry in _chunks.InChunk(ChunkAt(x, z)))
            {
                found.Add(entry.SegmentId);
            }
        }

        var candidates = new AxisCandidate[found.Count];
        var next = 0;
        foreach (var segmentId in found)
        {
            candidates[next++] = new(segmentId, _stretches[segmentId].Axis);
        }

        return candidates;
    }

    private void Insert(long segmentId, Stretch stretch)
    {
        _stretches.Add(segmentId, stretch);
        foreach (var chunk in stretch.Chunks)
        {
            _chunks.Add(chunk, new(segmentId, chunk));
        }
    }

    private Stretch StretchOf(ReadOnlySpan<Mm2> axis)
    {
        if (axis.Length < 2)
        {
            throw new ArgumentException("A polyline has at least two vertices.", nameof(axis));
        }

        foreach (var vertex in axis)
        {
            ThrowIfOutsideTheMap(vertex);
        }

        var touched = new SortedSet<int>();
        for (var i = 1; i < axis.Length; i++)
        {
            AddChunksOfChord(axis[i - 1], axis[i], touched);
        }

        return new(axis.ToArray(), [.. touched]);
    }

    private void ThrowIfOutsideTheMap(Mm2 vertex)
    {
        long side = _chunks.ChunkSideMm;
        if (vertex.X < 0 || vertex.Z < 0 || vertex.X > _chunks.ChunksX * side || vertex.Z > _chunks.ChunksZ * side)
        {
            throw new ArgumentOutOfRangeException(nameof(vertex), vertex, "The axis leaves the map.");
        }
    }

    private void AddChunksOfChord(Mm2 start, Mm2 end, SortedSet<int> touched)
    {
        var bounds = ChunksTouching(
            (Math.Min(start.X, end.X), Math.Max(start.X, end.X)),
            (Math.Min(start.Z, end.Z), Math.Max(start.Z, end.Z)));
        foreach (var (x, z) in bounds)
        {
            if (LineCrosses(start, end, x, z))
            {
                touched.Add(ChunkAt(x, z));
            }
        }
    }

    // Within the bounds of a chord, it misses a square only if the four corners fall strictly on one side.
    private bool LineCrosses(Mm2 start, Mm2 end, int x, int z)
    {
        var side = _chunks.ChunkSideMm;
        var west = x * side;
        var north = z * side;
        var sides = Predicates.Orientation(start, end, new(west, north))
            + Predicates.Orientation(start, end, new(west + side, north))
            + Predicates.Orientation(start, end, new(west, north + side))
            + Predicates.Orientation(start, end, new(west + side, north + side));

        return Math.Abs(sides) < 4;
    }

    // The chunks that share a point with a rectangle, borders included, kept on the map. By rows.
    private IEnumerable<(int X, int Z)> ChunksTouching((long From, long To) x, (long From, long To) z)
    {
        var columns = Along(x, _chunks.ChunksX);
        var rows = Along(z, _chunks.ChunksZ);
        for (var row = rows.First; row <= rows.Last; row++)
        {
            for (var column = columns.First; column <= columns.Last; column++)
            {
                yield return (column, row);
            }
        }
    }

    private (int First, int Last) Along((long From, long To) range, int count)
    {
        long side = _chunks.ChunkSideMm;

        return (
            (int)Math.Clamp((range.From - 1) / side, 0, count - 1),
            (int)Math.Clamp(range.To / side, 0, count - 1));
    }

    private int ChunkAt(int x, int z) => (z * _chunks.ChunksX) + x;

    // ChunkIndex takes an identifier only once, and a stretch is in several chunks: each pair is its own.
    private readonly record struct Entry(long SegmentId, int Chunk) : IComparable<Entry>
    {
        public int CompareTo(Entry other) => (SegmentId, Chunk).CompareTo((other.SegmentId, other.Chunk));
    }

    private readonly record struct Stretch(Mm2[] Axis, int[] Chunks);
}
