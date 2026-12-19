using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The replica of what a plan is evaluated against: the relief of the map and the column, occupancy and column lock
/// of the chunks of the tool's region. It forgets a chunk only when a publication built for a region without it arrives:
/// the publisher forgot it then too, and a region that closes and reopens before that still has its data (the
/// simulation does not send again what it did not stop sending).
/// </summary>
public sealed class RegionMirror
{
    private readonly ViewMirror _mirror;
    private readonly MirrorLayer<int> _relief;
    private readonly MirrorLayer<byte> _occupancy;
    private readonly MirrorLayer<byte> _columnLock;
    private readonly MirrorLayer<byte> _topSubstrate;
    private readonly MirrorLayer<int> _topThickness;
    private readonly MirrorLayer<byte> _bottomSubstrate;
    private readonly MirrorLayer<int> _bottomTop;
    private readonly MirrorLayer<ushort> _fillCount;
    private readonly MirrorLayer<ColumnFill>[] _fills;

    private readonly HashSet<int> _hasRelief = [];
    private readonly HashSet<int> _hasOccupancy = [];
    private readonly HashSet<int> _hasLock = [];
    private readonly HashSet<int> _hasColumn = [];
    private readonly List<int> _outside = [];

    // How many fill layers have reached the replica for each chunk, and which depth each fill layer is.
    private readonly int[] _fillsArrived;
    private readonly Dictionary<LayerId, int> _fillDepthOf;
    private readonly Dictionary<int, (ChunkVersions Versions, CapturedChunk Chunk)> _taken = [];

    /// <param name="fillDepths">How many fills deep a column may be: the layers the replica has for them.</param>
    public RegionMirror(GridShape shape, int fillDepths)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentOutOfRangeException.ThrowIfNegative(fillDepths);
        var chunks = shape.ChunkCount;
        _relief = new(TerrainViewLayers.Relief, chunks);
        _occupancy = new(TerrainViewLayers.Occupancy, chunks, ignoresOrigin: true);
        _columnLock = new(TerrainViewLayers.ColumnLock, chunks, ignoresOrigin: true);
        _topSubstrate = new(TerrainViewLayers.ColumnTopSubstrate, chunks, ignoresOrigin: true);
        _topThickness = new(TerrainViewLayers.ColumnTopThickness, chunks, ignoresOrigin: true);
        _bottomSubstrate = new(TerrainViewLayers.ColumnBottomSubstrate, chunks, ignoresOrigin: true);
        _bottomTop = new(TerrainViewLayers.ColumnBottomTop, chunks, ignoresOrigin: true);
        _fillCount = new(TerrainViewLayers.ColumnFillCount, chunks, ignoresOrigin: true);
        _fills = [.. Enumerable.Range(0, fillDepths).Select(depth =>
            new MirrorLayer<ColumnFill>(TerrainViewLayers.ColumnFillAt(depth), chunks, ignoresOrigin: true))];
        _mirror = new ViewMirror([_relief, _occupancy, _columnLock, _topSubstrate, _topThickness, _bottomSubstrate, _bottomTop, _fillCount, .. _fills]);
        _fillsArrived = new int[chunks];
        _fillDepthOf = Enumerable.Range(0, fillDepths).ToDictionary(TerrainViewLayers.ColumnFillAt);
        _mirror.ChunkApplied += NoteArrival;
    }

    public void Apply(StepPublication publication)
    {
        _mirror.Apply(publication);
        ForgetOutside(publication.ToolRegionChunks);
    }

    /// <summary>Whether every layer of the chunk has reached the replica.</summary>
    public bool HasArrived(int chunk) =>
        _hasRelief.Contains(chunk) && _hasOccupancy.Contains(chunk) && _hasLock.Contains(chunk) && _hasColumn.Contains(chunk);

    /// <summary>A number that changes when any layer of the chunk does, or when the chunk arrives or is forgotten;
    /// -1 while the chunk has not arrived.</summary>
    public long StampOf(int chunk)
    {
        if (!HasArrived(chunk))
        {
            return -1;
        }

        var versions = VersionsOf(chunk);
        return Mix(Mix(Mix(versions.Relief, versions.Column), versions.Occupancy), versions.Lock);
    }

    /// <summary>Mixes a value into a running 64-bit hash (FNV-1a prime: a technical constant, not a design value).
    /// It is only compared within a run, never saved.</summary>
    internal static long Mix(long hash, long value) => unchecked((hash ^ value) * 1_099_511_628_211L);

    /// <summary>How many fills deep the columns of the replica may be.</summary>
    public int FillDepths => _fills.Length;

    /// <summary>Whether a column of the chunk, which has arrived, holds more fills than the layers that reached the
    /// replica: it has no layer for them, or the publisher cut them (it publishes the real count and not more layers
    /// than its cap, which the replica does not know).</summary>
    public bool IsTooDeep(int chunk) =>
        DeepestOf(_fillCount.Chunk(chunk)) > Math.Min(_fills.Length, _fillsArrived[chunk]);

    /// <summary>A copy of the chunk, or the one already taken if none of its layers changed since.</summary>
    /// <exception cref="InvalidOperationException">The chunk has not arrived or is too deep: the caller asks first.</exception>
    public CapturedChunk Take(int chunk)
    {
        if (!HasArrived(chunk) || IsTooDeep(chunk))
        {
            throw new InvalidOperationException($"Chunk {chunk} has not arrived in the replica, or is too deep for it.");
        }

        return TakeChecked(chunk);
    }

    /// <summary>As <see cref="Take"/>, for a caller that has already checked that the chunk has arrived and is not too
    /// deep: the depth is checked once per chunk, not again here.</summary>
    internal CapturedChunk TakeChecked(int chunk)
    {
        var versions = VersionsOf(chunk);
        if (_taken.TryGetValue(chunk, out var known) && known.Versions == versions)
        {
            return known.Chunk;
        }

        var copy = Copy(chunk);
        _taken[chunk] = (versions, copy);
        return copy;
    }

    // The publisher forgot what it sent for a chunk outside the region it built the publication with, and sends it
    // again when the chunk comes back; the relief is sent for the whole map and is never forgotten.
    // It runs on every publication, so with nothing held it leaves before reserving anything.
    private void ForgetOutside(ImmutableArray<int> region)
    {
        if (_hasColumn.Count + _hasOccupancy.Count + _hasLock.Count == 0)
        {
            return;
        }

        _outside.Clear();
        CollectOutside(_hasColumn, region);
        CollectOutside(_hasOccupancy, region);
        CollectOutside(_hasLock, region);
        foreach (var chunk in _outside)
        {
            _hasColumn.Remove(chunk);
            _hasOccupancy.Remove(chunk);
            _hasLock.Remove(chunk);
            _taken.Remove(chunk);
            _fillsArrived[chunk] = 0;
        }
    }

    private void CollectOutside(HashSet<int> held, ImmutableArray<int> region)
    {
        foreach (var chunk in held)
        {
            if (!region.AsSpan().Contains(chunk))
            {
                _outside.Add(chunk);
            }
        }
    }

    private void NoteArrival(LayerId layer, int chunk)
    {
        if (layer == TerrainViewLayers.Relief)
        {
            _hasRelief.Add(chunk);
        }
        else if (layer == TerrainViewLayers.Occupancy)
        {
            _hasOccupancy.Add(chunk);
        }
        else if (layer == TerrainViewLayers.ColumnLock)
        {
            _hasLock.Add(chunk);
        }
        else if (layer == TerrainViewLayers.ColumnFillCount)
        {
            _hasColumn.Add(chunk);
        }
        else if (_fillDepthOf.TryGetValue(layer, out var depth))
        {
            _fillsArrived[chunk] = Math.Max(_fillsArrived[chunk], depth + 1);
        }
    }

    private ChunkVersions VersionsOf(int chunk) => new(
        _mirror.ChunkVersion(TerrainViewLayers.Relief, chunk),
        _mirror.ChunkVersion(TerrainViewLayers.ColumnFillCount, chunk),
        _mirror.ChunkVersion(TerrainViewLayers.Occupancy, chunk),
        _mirror.ChunkVersion(TerrainViewLayers.ColumnLock, chunk));

    // Reads the replica in place: asking whether a chunk is too deep copies nothing.
    private static int DeepestOf(ReadOnlySpan<ushort> counts)
    {
        var deepest = 0;
        foreach (var count in counts)
        {
            deepest = Math.Max(deepest, count);
        }

        return deepest;
    }

    private CapturedChunk Copy(int chunk)
    {
        var counts = _fillCount.Chunk(chunk).ToArray();
        var depths = DeepestOf(counts);
        var column = new ChunkColumnLayers(
            _topSubstrate.Chunk(chunk).ToArray(),
            _topThickness.Chunk(chunk).ToArray(),
            _bottomSubstrate.Chunk(chunk).ToArray(),
            _bottomTop.Chunk(chunk).ToArray(),
            counts,
            [.. _fills.Take(depths).Select(layer => layer.Chunk(chunk).ToArray())]);
        var ground = new ChunkGroundLayers(
            _relief.Chunk(chunk).ToArray(), _occupancy.Chunk(chunk).ToArray(), _columnLock.Chunk(chunk).ToArray());

        // The arrays are copies made here, so the capture takes them without copying again.
        return CapturedChunk.TakingOwnership(new TerrainChunk(chunk), ground, column);
    }

    private readonly record struct ChunkVersions(long Relief, long Column, long Occupancy, long Lock);
}
