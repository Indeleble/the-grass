using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using ChunkCells = TheGrass.Simulation.World.Terrain.ChunkCells;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// The owners of what may take up a cell. Only the ground is always there: an owner that a world does not have
/// takes up nothing.
/// </summary>
/// <param name="Substrates">In load order, as the columns of the terrain number them.</param>
public sealed record FreeCellSources(ITerrainReader Terrain, IReadOnlyList<Substrate> Substrates)
{
    public CellWaterStates? Water { get; init; }

    /// <summary>For the loose piles.</summary>
    public ResourceSites? Resources { get; init; }

    public Stockpiles? Stockpiles { get; init; }

    public IRoadSurfaceReader? Roads { get; init; }

    public WorkOrders? Works { get; init; }

    /// <summary>Asked cell by cell from several threads at once: its answers must not change anything in it, not even
    /// a cache filled at the first question.</summary>
    public IRoadObstacleReader? Buildings { get; init; }
}

/// <summary>Where grass or a plant may grow (vegetation rule 18). Asked of the owners each time: no copy.</summary>
public sealed class FreeCells(FreeCellSources sources)
{
    /// <summary>In place of a substrate, where nothing may grow.</summary>
    internal const int None = -1;

    // A face with a channel takes up one of its two cells for sowing, the one ChannelCell marks (ADR-0008, N1).
    private const CellOccupancy Closed = CellOccupancy.NoSowing | CellOccupancy.ChannelCell;

    public bool IsFree(CellIndex cell) =>
        SoilAt(cell) != None
        && !IsUnderWater(cell)
        && !IsBuiltOn(cell)
        && !IsStoredOn(cell)
        && sources.Works?.TryGetUnfinishedAt(cell, out _) != true
        && sources.Roads?.CoversGround(cell) != true;

    /// <summary>For whoever asks about the whole map at once.</summary>
    internal FreeSoilMap OfWholeMap() => new(this, sources);

    /// <returns>The substrate in sight, or <see cref="None"/> where the ground itself lets nothing grow.</returns>
    // A wall raises the obstacle of its cell, and a face of rock stands where rock shows.
    internal int SoilAt(CellIndex cell)
    {
        var terrain = sources.Terrain;
        var substrate = terrain.Column(cell).SubstrateInSight;
        var isOpen = !sources.Substrates[substrate].IsRock
            && (terrain.Occupancy(cell) & Closed) == CellOccupancy.None
            && terrain.Effective(cell) == terrain.Surface(cell);

        return isOpen ? substrate : None;
    }

    private bool IsStoredOn(CellIndex cell) =>
        sources.Resources?.PileAt(cell) is not null || sources.Stockpiles?.Covers(cell) == true;

    internal bool IsUnderWater(CellIndex cell) => sources.Water?.At(cell) >= CellWaterState.Wet;

    internal bool IsBuiltOn(CellIndex cell) =>
        (sources.Buildings?.At(cell) ?? DeckObstacle.None) != DeckObstacle.None;
}

/// <summary>
/// The same answer as <see cref="FreeCells"/>, for whoever goes over the whole map with several threads. Whoever has
/// few cells is asked for them once a day, and the ground of a chunk is read again only when its version changes.
/// </summary>
/// <remarks>What it keeps is derived from the owners: neither hashed nor saved. A chunk whose ground is all alike, as
/// most are, takes a single value.</remarks>
internal sealed class FreeSoilMap
{
    // In place of a substrate, which is a byte too.
    private const byte Closed = byte.MaxValue;

    // No step has this version, so every chunk is read the first time.
    private const long NeverRead = -1;

    private readonly FreeCells _cells;
    private readonly FreeCellSources _sources;
    private readonly GridShape _shape;
    private readonly BitArray _taken;

    // One value for the whole chunk, or one per cell by rows.
    private readonly byte[][] _soilOfChunk;
    private readonly long[] _versionOfChunk;

    /// <exception cref="ArgumentException">So many substrates that none is left to stand for closed ground.</exception>
    internal FreeSoilMap(FreeCells cells, FreeCellSources sources)
    {
        if (sources.Substrates.Count > Closed)
        {
            throw new ArgumentException($"There are more than {Closed} substrates.", nameof(sources));
        }

        _cells = cells;
        _sources = sources;
        _shape = sources.Terrain.Shape;
        _taken = new BitArray(_shape.CellCount);
        _soilOfChunk = new byte[_shape.ChunkCount][];
        _versionOfChunk = new long[_shape.ChunkCount];
        Array.Fill(_versionOfChunk, NeverRead);
    }

    public GridShape Shape => _shape;

    public int SubstrateCount => _sources.Substrates.Count;

    /// <summary>To be called after any change of the owners and before asking.</summary>
    public void Refresh(IPartitionRunner runner)
    {
        MarkTaken();
        runner.Run(_shape.ChunksZ, row =>
        {
            for (var chunk = row * _shape.ChunksX; chunk < (row + 1) * _shape.ChunksX; chunk++)
            {
                RefreshGround(new TerrainChunk(chunk));
            }
        });
    }

    /// <summary>The ground of a chunk, for <see cref="SoilAt"/>.</summary>
    public ReadOnlySpan<byte> GroundOf(TerrainChunk chunk) => _soilOfChunk[chunk.Value];

    /// <returns>The substrate in sight of a free cell, or <see cref="FreeCells.None"/>.</returns>
    /// <param name="ground">That of the chunk of the cell.</param>
    /// <param name="atInChunk">The place of the cell in its chunk, by rows.</param>
    public int SoilAt(CellIndex cell, ReadOnlySpan<byte> ground, int atInChunk)
    {
        var soil = ground.Length == 1 ? ground[0] : ground[atInChunk];
        var isFree = soil != Closed
            && !_taken[cell.Value]
            && !_cells.IsUnderWater(cell)
            && !_cells.IsBuiltOn(cell);

        return isFree ? soil : FreeCells.None;
    }

    private void MarkTaken()
    {
        _taken.SetAll(false);
        Mark(_sources.Roads?.CoveredCells ?? []);
        foreach (var id in _sources.Stockpiles?.Ids ?? [])
        {
            _sources.Stockpiles!.TryGet(id, out var stockpile);
            Mark(stockpile.Cells);
        }

        // The ended order of a road is published with its footprint, but it holds no cell any more.
        foreach (var order in (_sources.Works?.OrdersToPublish() ?? []).Where(order => order.IsUnfinished))
        {
            Mark(order.Footprint.Select(cell => new CellIndex(cell)));
        }

        if (_sources.Resources is { } resources)
        {
            Mark(resources.Ids.Where(site => resources.KindOf(site) == SiteKind.Pile).Select(resources.CellOf));
        }
    }

    private void Mark(IEnumerable<CellIndex> cells)
    {
        foreach (var cell in cells)
        {
            _taken[cell.Value] = true;
        }
    }

    // A version is the number of the step that changed the ground, so the latest of the three tells any change.
    private void RefreshGround(TerrainChunk chunk)
    {
        var terrain = _sources.Terrain;
        var version = Math.Max(
            terrain.ChunkVersion(chunk, TerrainLayerGroup.Relief),
            Math.Max(
                terrain.ChunkVersion(chunk, TerrainLayerGroup.Column),
                terrain.ChunkVersion(chunk, TerrainLayerGroup.Occupancy)));
        if (version != _versionOfChunk[chunk.Value])
        {
            _soilOfChunk[chunk.Value] = Read(chunk);
            _versionOfChunk[chunk.Value] = version;
        }
    }

    private byte[] Read(TerrainChunk chunk)
    {
        var side = _shape.ChunkSideCells;
        var first = ChunkCells.FirstOf(_shape, chunk);
        var ground = new byte[side * side];
        for (var at = 0; at < ground.Length; at++)
        {
            var soil = _cells.SoilAt(new CellIndex(first + (at / side * _shape.WidthCells) + (at % side)));
            ground[at] = soil == FreeCells.None ? Closed : (byte)soil;
        }

        return ground.AsSpan().ContainsAnyExcept(ground[0]) ? ground : [ground[0]];
    }
}
