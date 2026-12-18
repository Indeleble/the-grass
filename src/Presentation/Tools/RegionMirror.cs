using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The replica of what a plan is evaluated against: the relief of the map and the column, occupancy and column lock
/// of the chunks of the tool's region. It never forgets a chunk, so that a region that closes and reopens before the
/// next publication still has its data (the simulation does not send again what it did not stop sending).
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
        _mirror.ChunkApplied += NoteArrival;
    }

    public void Apply(StepPublication publication) => _mirror.Apply(publication);

    /// <summary>Whether every layer of the chunk has reached the replica.</summary>
    public bool HasArrived(int chunk) =>
        _hasRelief.Contains(chunk) && _hasOccupancy.Contains(chunk) && _hasLock.Contains(chunk) && _hasColumn.Contains(chunk);

    /// <summary>A copy of the chunk, or the one already taken if none of its layers changed since.</summary>
    /// <exception cref="InvalidOperationException">The chunk has not arrived, or its column is deeper than the replica.</exception>
    public CapturedChunk Take(int chunk)
    {
        if (!HasArrived(chunk))
        {
            throw new InvalidOperationException($"Chunk {chunk} has not arrived in the replica.");
        }

        var versions = VersionsOf(chunk);
        if (_taken.TryGetValue(chunk, out var known) && known.Versions == versions)
        {
            return known.Chunk;
        }

        var copy = Copy(chunk);
        _taken[chunk] = (versions, copy);
        return copy;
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
    }

    private ChunkVersions VersionsOf(int chunk) => new(
        _mirror.ChunkVersion(TerrainViewLayers.Relief, chunk),
        _mirror.ChunkVersion(TerrainViewLayers.ColumnFillCount, chunk),
        _mirror.ChunkVersion(TerrainViewLayers.Occupancy, chunk),
        _mirror.ChunkVersion(TerrainViewLayers.ColumnLock, chunk));

    private CapturedChunk Copy(int chunk)
    {
        var counts = _fillCount.Chunk(chunk).ToArray();
        var depths = counts.Max();
        if (depths > _fills.Length)
        {
            throw new InvalidOperationException($"Chunk {chunk} has columns {depths} fills deep; the replica holds {_fills.Length}.");
        }

        var column = new ChunkColumnLayers(
            _topSubstrate.Chunk(chunk).ToArray(),
            _topThickness.Chunk(chunk).ToArray(),
            _bottomSubstrate.Chunk(chunk).ToArray(),
            _bottomTop.Chunk(chunk).ToArray(),
            counts,
            [.. _fills.Take(depths).Select(layer => layer.Chunk(chunk).ToArray())]);
        var ground = new ChunkGroundLayers(
            _relief.Chunk(chunk).ToArray(), _occupancy.Chunk(chunk).ToArray(), _columnLock.Chunk(chunk).ToArray());

        return new CapturedChunk(new TerrainChunk(chunk), ground, column);
    }

    private readonly record struct ChunkVersions(long Relief, long Column, long Occupancy, long Lock);
}
