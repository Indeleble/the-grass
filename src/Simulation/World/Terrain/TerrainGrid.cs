using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The only owner of the layers of the terrain (ADR-0008 D8): one dense array per layer, by rows (D9).
/// </summary>
public sealed partial class TerrainGrid : ITerrainReader
{
    // A substrate is a byte in memory (ADR-0008 D3).
    private const int MaxSubstrates = byte.MaxValue + 1;

    private readonly ReadOnlyCollection<string> _substrateIds;
    private readonly int[] _surface;
    private readonly int[] _referenceSurface;
    private readonly byte[] _topLayerSubstrate;
    private readonly byte[] _bottomSubstrate;
    private readonly int[] _bottomTop;
    private readonly byte[] _occupancy;
    private readonly EditedChunks _edited;
    private readonly FillStrata _fillStrata = new();
    private readonly ObstacleRises _obstacleRises = new();
    private readonly FaceChannels _channels;

    /// <exception cref="ArgumentException">A layer that does not have one value per cell, a list of IDs that
    /// is too long or has a blank or repeated one, a substrate beyond that list, or a fill off the map or
    /// without thickness.</exception>
    public TerrainGrid(InitialTerrain terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ThrowIfIdsAreNotValid(terrain.SubstrateIds);

        Shape = terrain.Shape;
        ChangeRecorder = new TerrainChangeRecorder(Shape);
        _channels = new FaceChannels(Shape);
        Footprints = new FootprintIndex(Shape);
        _edited = new EditedChunks(Shape.ChunkCount);
        _substrateIds = Array.AsReadOnly(terrain.SubstrateIds.ToArray());
        _surface = CopyOf(terrain.Surface, nameof(terrain.Surface));
        _referenceSurface = CopyOf(terrain.ReferenceSurface, nameof(terrain.ReferenceSurface));
        _topLayerSubstrate = CopyOf(terrain.TopLayerSubstrate, nameof(terrain.TopLayerSubstrate));
        _bottomSubstrate = CopyOf(terrain.BottomSubstrate, nameof(terrain.BottomSubstrate));
        _bottomTop = CopyOf(terrain.BottomTop, nameof(terrain.BottomTop));
        _occupancy = CopyOf(terrain.Occupancy, nameof(terrain.Occupancy));

        ThrowIfBeyondTheIds(_topLayerSubstrate, terrain.SubstrateIds.Count, nameof(terrain.TopLayerSubstrate));
        ThrowIfBeyondTheIds(_bottomSubstrate, terrain.SubstrateIds.Count, nameof(terrain.BottomSubstrate));

        foreach (var row in terrain.FillStrata)
        {
            ThrowIfDoesNotFit(row, terrain.SubstrateIds.Count);
            _fillStrata.Push(row);
        }
    }

    public GridShape Shape { get; }

    /// <summary>The process that closes phase 1 for the terrain; it has to be in the schedule.</summary>
    public TerrainChangeRecorder ChangeRecorder { get; }

    /// <summary>The entities that touch each chunk; their owners keep it up to date.</summary>
    public FootprintIndex Footprints { get; }

    public ReadOnlySpan<FootprintOwner> EntitiesIn(TerrainChunk chunk) => Footprints.InChunk(chunk);

    public long ChunkVersion(TerrainChunk chunk, TerrainLayerGroup group) => ChangeRecorder.VersionOf(chunk, group);

    public Elevation Surface(CellIndex cell) => new(_surface[cell.Value]);

    /// <summary>The surface the map started with: the depth reference of the rock where there is no outcrop. It is
    /// never copied elsewhere and no work changes it (terraforming, rule 7).</summary>
    public Elevation ReferenceSurface(CellIndex cell) => new(_referenceSurface[cell.Value]);

    public CellOccupancy Occupancy(CellIndex cell) => (CellOccupancy)_occupancy[cell.Value];

    public Elevation Effective(CellIndex cell) => new(checked(_surface[cell.Value] + _obstacleRises.Of(cell)));

    public ChunkRows<ObstacleRiseRow> ObstacleRises(TerrainChunk chunk) => _obstacleRises.In(Shape, chunk);

    public bool TryGetChannel(FaceIndex face, out FaceChannelRow channel) => _channels.TryGet(face, out channel);

    public bool IsColumnLocked(CellIndex cell) => _channels.Locks(cell);

    public ChunkRows<FaceChannelRow> Channels(TerrainChunk chunk) => _channels.In(chunk);

    // The base never changes: what was dug is derived from the surface and the pile (ADR-0008 D3).
    public StrataColumnView Column(CellIndex cell)
    {
        var fills = _fillStrata.Of(cell);
        var originalTop = _surface[cell.Value];
        foreach (var fill in fills)
        {
            originalTop = checked(originalTop - fill.Thickness);
        }

        var bottomTop = _bottomTop[cell.Value];
        // In long: a cell dug very deep lies further below the bottom top than an int holds.
        var topLayer = (long)Math.Min(originalTop, _referenceSurface[cell.Value]) - bottomTop;

        return new StrataColumnView(fills)
        {
            TopLayerSubstrate = _topLayerSubstrate[cell.Value],
            TopLayerThickness = checked((int)Math.Max(0, topLayer)),
            BottomSubstrate = _bottomSubstrate[cell.Value],
            BottomTop = new Elevation(Math.Min(originalTop, bottomTop)),
        };
    }

    public ChunkRows<FillStratumRow> FillStrata(TerrainChunk chunk) => _fillStrata.In(Shape, chunk);

    public void CopyChunk<T>(TerrainChunk chunk, DenseLayer<T> layer, Span<T> destination)
        where T : unmanaged
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunk.Value, Shape.ChunkCount, nameof(chunk));

        var side = Shape.ChunkSideCells;
        if (destination.Length < side * side)
        {
            throw new ArgumentException(
                $"A chunk has {side * side} cells and the destination {destination.Length}.", nameof(destination));
        }

        var source = (T[])ArrayOf(layer.Id);
        var firstCell = ChunkCells.FirstOf(Shape, chunk);
        for (var row = 0; row < side; row++)
        {
            source.AsSpan(firstCell + (row * Shape.WidthCells), side).CopyTo(destination[(row * side)..]);
        }
    }

    internal int SubstrateCount => _substrateIds.Count;

    // Only the editor calls these, once it has checked the whole edit. Cells come in ascending order, and
    // the pile is rearranged once per edit rather than once per cell.
    internal void Lay(ReadOnlySpan<FillStratumRow> laid)
    {
        foreach (var row in laid)
        {
            _surface[row.Cell.Value] = checked(_surface[row.Cell.Value] + row.Thickness);
            NoteColumnChange(row.Cell);
        }

        _fillStrata.Stack(laid);
    }

    internal void Dig(ReadOnlySpan<CellThickness> changes, MaterialTally tally)
    {
        foreach (var (cell, units) in changes)
        {
            DigCell(cell, units, tally);
            NoteColumnChange(cell);
        }

        _fillStrata.DropEmptied();
    }

    internal void SetRises(ReadOnlySpan<CellThickness> rises)
    {
        foreach (var (cell, rise) in rises)
        {
            if (_obstacleRises.Set(cell, rise))
            {
                ChangeRecorder.ReliefChanged(cell);
            }
        }
    }

    internal void SetNoWalking(ReadOnlySpan<CellIndex> cells, bool isClosed)
    {
        foreach (var cell in cells)
        {
            var occupancy = Occupancy(cell);
            var updated = isClosed ? occupancy | CellOccupancy.NoWalking : occupancy & ~CellOccupancy.NoWalking;
            if (updated != occupancy)
            {
                _occupancy[cell.Value] = (byte)updated;
                ChangeRecorder.OccupancyChanged(cell);
            }
        }
    }

    internal bool Separates(FaceIndex face) => _channels.Separates(face);

    internal void SetChannels(ReadOnlySpan<FaceChannelRow> channels)
    {
        foreach (var channel in channels)
        {
            if (_channels.Set(channel))
            {
                NoteChannelChange(channel.Face);
            }
        }
    }

    internal void RemoveChannels(ReadOnlySpan<FaceIndex> faces)
    {
        foreach (var face in faces)
        {
            if (_channels.Remove(face))
            {
                NoteChannelChange(face);
            }
        }
    }

    // Digging and filling are what moves the surface away from the generated one.
    private void NoteColumnChange(CellIndex cell)
    {
        _edited.Mark(Shape.ChunkOf(cell));
        ChangeRecorder.ColumnChanged(cell);
    }

    private void NoteChannelChange(FaceIndex face)
    {
        var (owner, neighbour) = _channels.CellsOf(face);

        ChangeRecorder.FaceChanged(face, owner);
        RefreshChannelCell(owner);
        RefreshChannelCell(neighbour);
    }

    // The bit is derived from the channels left around the cell, whatever order they came and went in.
    private void RefreshChannelCell(CellIndex cell)
    {
        if (SetChannelBit(cell))
        {
            ChangeRecorder.OccupancyChanged(cell);
        }
    }

    /// <returns>False if the cell already had the bit as it should.</returns>
    private bool SetChannelBit(CellIndex cell)
    {
        var occupancy = Occupancy(cell);
        var refreshed = _channels.TakesUp(cell, _surface)
            ? occupancy | CellOccupancy.ChannelCell
            : occupancy & ~CellOccupancy.ChannelCell;
        _occupancy[cell.Value] = (byte)refreshed;

        return refreshed != occupancy;
    }

    // The pile goes first, from the top; then what is left of the top layer; then the bottom layer.
    private void DigCell(CellIndex cell, int units, MaterialTally tally)
    {
        var topLayerBefore = Column(cell).TopLayerThickness;
        var fromPile = _fillStrata.TakeFromTop(cell, units, tally);
        _surface[cell.Value] = checked(_surface[cell.Value] - units);
        var fromTopLayer = topLayerBefore - Column(cell).TopLayerThickness;

        tally.Add(_topLayerSubstrate[cell.Value], hasSoil: true, fromTopLayer);
        tally.Add(_bottomSubstrate[cell.Value], hasSoil: false, units - fromPile - fromTopLayer);
    }

    private Array ArrayOf(DenseLayerId layer) => layer switch
    {
        DenseLayerId.Surface => _surface,
        DenseLayerId.TopLayerSubstrate => _topLayerSubstrate,
        DenseLayerId.BottomSubstrate => _bottomSubstrate,
        DenseLayerId.BottomTop => _bottomTop,
        DenseLayerId.Occupancy => _occupancy,
        _ => throw new ArgumentException("The handle names no layer of the grid.", nameof(layer)),
    };

    private T[] CopyOf<T>(ReadOnlyMemory<T> source, string layer)
    {
        if (source.Length != Shape.CellCount)
        {
            throw new ArgumentException(
                $"{layer} has {source.Length} values and the map {Shape.CellCount} cells.", layer);
        }

        return source.ToArray();
    }

    private void ThrowIfDoesNotFit(FillStratumRow row, int idCount)
    {
        if (row.Cell.Value >= Shape.CellCount || row.Thickness <= 0 || row.Substrate >= idCount)
        {
            throw new ArgumentException(
                $"A fill does not fit a map of {Shape.CellCount} cells and {idCount} substrates: {row}.",
                nameof(row));
        }
    }

    private static void ThrowIfIdsAreNotValid(IReadOnlyList<string> ids)
    {
        if (ids.Count > MaxSubstrates)
        {
            throw new ArgumentException($"{ids.Count} substrates and at most {MaxSubstrates} fit a byte.", nameof(ids));
        }

        if (ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Count)
        {
            throw new ArgumentException("A substrate ID is blank or repeated.", nameof(ids));
        }
    }

    private static void ThrowIfBeyondTheIds(byte[] substrates, int idCount, string layer)
    {
        for (var cell = 0; cell < substrates.Length; cell++)
        {
            if (substrates[cell] >= idCount)
            {
                throw new ArgumentException(
                    $"Cell {cell} has substrate {substrates[cell]} and there are {idCount} IDs.", layer);
            }
        }
    }
}
