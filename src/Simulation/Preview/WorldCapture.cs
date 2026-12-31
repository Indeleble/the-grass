using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The relief, occupancy and column lock of the cells of one chunk, row by row.</summary>
public sealed record ChunkGroundLayers(int[] Relief, byte[] Occupancy, byte[] ColumnLock);

/// <summary>The column of the cells of one chunk, laid out as it is published: one array per part of the column.
/// </summary>
public sealed record ChunkColumnLayers(
    byte[] TopSubstrate,
    int[] TopThickness,
    byte[] BottomSubstrate,
    int[] BottomTop,
    ushort[] FillCount,
    IReadOnlyList<ColumnFill[]> FillsByDepth);

/// <summary>A copy of the layers of one chunk of the tool's region; what was given is not kept.</summary>
public sealed class CapturedChunk
{
    private const int Cells = ChunkDeltaSet.ValuesPerChunk;

    private readonly int[] _relief;
    private readonly byte[] _occupancy;
    private readonly byte[] _columnLock;
    private readonly ChunkColumnLayers _column;

    /// <exception cref="ArgumentException">A layer that does not have the values of a chunk.</exception>
    public CapturedChunk(TerrainChunk chunk, ChunkGroundLayers ground, ChunkColumnLayers column)
        : this(chunk, ground, column, copy: true)
    {
    }

    private CapturedChunk(TerrainChunk chunk, ChunkGroundLayers ground, ChunkColumnLayers column, bool copy)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(column);
        Chunk = chunk;
        _relief = LayerOf(ground.Relief, nameof(ground), copy);
        _occupancy = LayerOf(ground.Occupancy, nameof(ground), copy);
        _columnLock = LayerOf(ground.ColumnLock, nameof(ground), copy);
        _column = new ChunkColumnLayers(
            LayerOf(column.TopSubstrate, nameof(column), copy),
            LayerOf(column.TopThickness, nameof(column), copy),
            LayerOf(column.BottomSubstrate, nameof(column), copy),
            LayerOf(column.BottomTop, nameof(column), copy),
            LayerOf(column.FillCount, nameof(column), copy),
            [.. column.FillsByDepth.Select(fills => LayerOf(fills, nameof(column), copy))]);
        if (_column.FillCount.Max() > _column.FillsByDepth.Count)
        {
            throw new ArgumentException("A cell has fills at a depth that no layer holds.", nameof(column));
        }
    }

    public TerrainChunk Chunk { get; }

    /// <summary>A chunk that keeps the layers it is given instead of copying them: the caller hands them over and
    /// never writes them again.</summary>
    public static CapturedChunk TakingOwnership(
        TerrainChunk chunk, ChunkGroundLayers ground, ChunkColumnLayers column) =>
        new(chunk, ground, column, copy: false);

    /// <param name="slot">The place of the cell in the chunk, row by row.</param>
    public Elevation Surface(int slot) => new(_relief[slot]);

    public CellOccupancy Occupancy(int slot) => (CellOccupancy)_occupancy[slot];

    public bool IsColumnLocked(int slot) => _columnLock[slot] != 0;

    /// <summary>The column of a cell, which lives as long as the capture does.</summary>
    public StrataColumnView Column(int slot, CellIndex cell)
    {
        var count = _column.FillCount[slot];
        var fills = new FillStratumRow[count];
        for (var depth = 0; depth < count; depth++)
        {
            var fill = _column.FillsByDepth[depth][slot];
            fills[count - 1 - depth] = new FillStratumRow(cell, fill.Substrate, fill.Thickness, fill.HasSoil);
        }

        return new StrataColumnView(fills)
        {
            TopLayerSubstrate = _column.TopSubstrate[slot],
            TopLayerThickness = _column.TopThickness[slot],
            BottomSubstrate = _column.BottomSubstrate[slot],
            BottomTop = new Elevation(_column.BottomTop[slot]),
        };
    }

    private static T[] LayerOf<T>(T[] layer, string parameter, bool copy) =>
        layer.Length == Cells
            ? (copy ? [.. layer] : layer)
            : throw new ArgumentException($"A chunk has {Cells} values per layer, not {layer.Length}.", parameter);
}

/// <summary>The immutable objects of the publication a capture refers to.</summary>
public sealed record CapturedObjects(PublishedRoadNetwork Roads, PublishedEarthworks Earthworks)
{
    /// <summary>The ditches of the same step; null if the capture was built without them.</summary>
    public PublishedDitches? Ditches { get; init; }

    /// <summary>The cells generation meant for water; null if the capture was built without them.</summary>
    public IReadOnlySet<CellIndex>? Water { get; init; }
}

/// <summary>The canal of one face of a published ditch.</summary>
internal readonly record struct CapturedCanal(int WidthCm, int LengthMm, int BedElevationUnits);

/// <summary>The world as one step published it, for a plan to be evaluated against (ADR-0016 D7). It holds the
/// chunks it was given and refers to the published objects; it prices nothing itself.</summary>
public sealed class WorldCapture
{
    private readonly Dictionary<int, CapturedChunk> _byChunk;

    // Only looked up, never walked; reserved only if there is something to hold, as a capture is built often.
    private readonly Dictionary<FaceIndex, CapturedCanal>? _canals;
    private readonly Dictionary<CellIndex, int>? _crowns;

    /// <exception cref="ArgumentException">A chunk repeated, or a map whose chunks do not have the values of a
    /// published chunk.</exception>
    public WorldCapture(long step, GridShape shape, IEnumerable<CapturedChunk> chunks, CapturedObjects published)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(published);
        if (shape.ChunkSideCells * shape.ChunkSideCells != ChunkDeltaSet.ValuesPerChunk)
        {
            throw new ArgumentException("The chunks of the map are not the size of a published chunk.", nameof(shape));
        }

        (Step, Shape, Roads, Earthworks) = (step, shape, published.Roads, published.Earthworks);
        Ditches = published.Ditches;
        Water = published.Water ?? Water;
        _canals = Ditches is { Ditches.Count: > 0 } ? CanalsOf(shape, Ditches) : null;
        _crowns = Earthworks.Walls.IsEmpty ? null : CrownsOf(Earthworks);
        Chunks = [.. chunks.OrderBy(chunk => chunk.Chunk.Value)];
        _byChunk = Chunks.ToDictionary(chunk => chunk.Chunk.Value);
    }

    /// <summary>The step of the publication it comes from.</summary>
    public long Step { get; }

    public GridShape Shape { get; }

    public PublishedRoadNetwork Roads { get; }

    /// <summary>The ditches of the same step; null if the capture was built without them.</summary>
    public PublishedDitches? Ditches { get; }

    /// <summary>The cells of the bed, the wadis, the meanders and the pond; empty if the capture was built without
    /// them.</summary>
    public IReadOnlySet<CellIndex> Water { get; } = ImmutableHashSet<CellIndex>.Empty;

    /// <summary>The work orders, walls, stockpiles and storages of the same step.</summary>
    public PublishedEarthworks Earthworks { get; }

    /// <summary>The captured chunks, by ascending chunk.</summary>
    public IReadOnlyList<CapturedChunk> Chunks { get; }

    /// <exception cref="InvalidOperationException">The chunk is not in the capture.</exception>
    public CapturedChunk Chunk(TerrainChunk chunk) =>
        _byChunk.TryGetValue(chunk.Value, out var captured)
            ? captured
            : throw new InvalidOperationException($"The capture of step {Step} does not hold chunk {chunk.Value}.");

    /// <summary>Whether the chunk of a cell was captured.</summary>
    internal bool Holds(CellIndex cell) => _byChunk.ContainsKey(Shape.ChunkOf(cell).Value);

    /// <returns>False if no ditch has the face.</returns>
    /// <exception cref="NotSupportedException">The capture was built without the ditches.</exception>
    internal bool TryGetCanal(FaceIndex face, out CapturedCanal canal)
    {
        if (Ditches is null)
        {
            throw new NotSupportedException("The capture was built without the ditches.");
        }

        canal = default;

        return _canals?.TryGetValue(face, out canal) == true;
    }

    /// <summary>The crown of the finished walls of a cell, if it has any.</summary>
    internal bool TryGetCrown(CellIndex cell, out int crownUnits)
    {
        crownUnits = 0;

        return _crowns?.TryGetValue(cell, out crownUnits) == true;
    }

    private static Dictionary<CellIndex, int> CrownsOf(PublishedEarthworks earthworks)
    {
        var crowns = new Dictionary<CellIndex, int>();
        foreach (var wall in earthworks.Walls)
        {
            crowns[wall.Cell] = Math.Max(wall.Crown.Units, crowns.GetValueOrDefault(wall.Cell, int.MinValue));
        }

        return crowns;
    }

    // A face is known by the two cells the published ditch joins through it.
    private static Dictionary<FaceIndex, CapturedCanal> CanalsOf(GridShape shape, PublishedDitches ditches)
    {
        const int MillimetresPerCentimetre = 10;
        var canals = new Dictionary<FaceIndex, CapturedCanal>();
        foreach (var ditch in ditches.Ditches)
        {
            for (var i = 0; i < ditch.Faces.Count; i++)
            {
                var (first, second) = (ditch.Cells[i].Value, ditch.Cells[i + 1].Value);
                var owner = new CellIndex(Math.Min(first, second));
                var isSouth = Math.Abs(first - second) == shape.WidthCells;
                var face = isSouth ? shape.SouthFace(owner) : shape.EastFace(owner);
                canals[face] = new CapturedCanal(
                    ditch.WidthMm / MillimetresPerCentimetre, ditch.Faces[i].LengthMm,
                    ditch.Faces[i].BedElevationUnits);
            }
        }

        return canals;
    }

    /// <summary>The captured chunk of a cell and the place of the cell in it.</summary>
    /// <exception cref="InvalidOperationException">The chunk of the cell is not in the capture.</exception>
    internal CapturedChunk ChunkOf(CellIndex cell, out int slot)
    {
        var side = Shape.ChunkSideCells;
        var position = Shape.CellAt(cell);
        slot = ((position.Z % side) * side) + (position.X % side);

        return Chunk(Shape.ChunkOf(cell));
    }
}
