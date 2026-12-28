using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.View;

/// <summary>
/// The field of what has been dug, by tiles of one chunk. A shape holds in a cell while its ground is at the bottom of
/// the shape; if the cell is among those a later order dug, the earlier shapes do not hold there. It remakes a tile
/// only when what holds near it changes.
/// </summary>
public sealed class DugField
{
    private readonly DugFieldSettings _settings;
    private readonly TerrainHeightLayout _layout;
    private readonly MirrorLayer<int> _relief;
    private readonly GridShape _grid;
    private readonly DugCells _cells;
    private readonly int _chunkSideMm;
    private readonly Dictionary<int, DugFieldTile> _tiles = [];
    private readonly Dictionary<int, long> _lastOrderOfCell = [];
    private readonly HashSet<int> _changedGround = [];
    private readonly SortedSet<int> _stale = [];
    private ImmutableArray<PublishedExcavation> _taken = [];
    private Dictionary<(long Order, int Index), DugShape> _shapes = [];

    public DugField(DugFieldSettings settings, TerrainHeightLayout layout, MirrorLayer<int> relief)
    {
        ArgumentNullException.ThrowIfNull(relief);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.SampleMm, nameof(settings));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.MarginMm, nameof(settings));
        (_settings, _layout, _relief) = (settings, layout, relief);
        _grid = new GridShape(layout.WidthCells, layout.HeightCells, layout.ChunkSideCells);

        // A universal unit conversion, not a design value.
        var cellMm = (int)MathF.Round(layout.CellSideMetres * 1_000f);
        _cells = new DugCells(layout.WidthCells, layout.HeightCells, cellMm);
        _chunkSideMm = layout.ChunkSideCells * cellMm;
        if (_chunkSideMm % settings.SampleMm != 0)
        {
            throw new ArgumentException($"A chunk of {_chunkSideMm} mm is not whole samples of {settings.SampleMm} mm.");
        }
    }

    /// <summary>Takes what has been dug; the publisher shares the same array while nothing changes.</summary>
    public void Take(ImmutableArray<PublishedExcavation> excavations)
    {
        if (excavations == _taken)
        {
            return;
        }

        var before = _shapes;
        var previous = _taken.ToDictionary(entry => entry.Order, entry => entry.Shapes);
        (_taken, _shapes) = (excavations, []);
        // Every cell first: a shape is judged against the orders that come after its own too.
        ListLastOrders(excavations);
        foreach (var entry in excavations)
        {
            var isKept = previous.TryGetValue(entry.Order, out var shapes) && shapes == entry.Shapes;
            for (var i = 0; i < entry.Shapes.Length; i++)
            {
                Add((entry.Order, i), isKept ? before[(entry.Order, i)] : null, entry);
            }
        }

        foreach (var (key, shape) in before)
        {
            if (!_shapes.TryGetValue(key, out var now) || now != shape)
            {
                MarkHeld(shape);
            }
        }
    }

    private void ListLastOrders(ImmutableArray<PublishedExcavation> excavations)
    {
        _lastOrderOfCell.Clear();
        foreach (var entry in excavations)
        {
            foreach (var cell in entry.Cells)
            {
                _lastOrderOfCell[cell.Value] = entry.Order;
            }
        }
    }

    /// <summary>The handler of <see cref="ViewMirror.ChunkApplied"/>; only the relief changes the field.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
        if (layer == _relief.Id)
        {
            _changedGround.Add(chunkIndex);
        }
    }

    /// <summary>Remakes the tiles that what has happened since the last call changed.</summary>
    /// <returns>The chunks whose tile is another or is gone, ascending.</returns>
    public IReadOnlyList<int> Update()
    {
        if (_changedGround.Count > 0)
        {
            foreach (var shape in _shapes.Values)
            {
                Judge(shape, _changedGround);
            }

            _changedGround.Clear();
        }

        if (_stale.Count == 0)
        {
            return [];
        }

        var changed = new List<int>(_stale.Count);
        foreach (var chunk in _stale)
        {
            if (Remake(chunk))
            {
                changed.Add(chunk);
            }
        }

        _stale.Clear();
        return changed;
    }

    /// <summary>What has been dug, as last taken.</summary>
    internal ImmutableArray<PublishedExcavation> Taken => _taken;

    /// <summary>
    /// Whether a cell that an order dug is drawn by a shape: in the band of a shape that holds there, or in the batter
    /// around one of the last order that dug it.
    /// </summary>
    internal bool Covers(int cell)
    {
        if (!_lastOrderOfCell.TryGetValue(cell, out var last))
        {
            return false;
        }

        var (isFilled, isBatter) = (false, false);
        foreach (var shape in _shapes.Values)
        {
            if (shape.HoldsIn(cell))
            {
                return true;
            }

            if (shape.Order == last)
            {
                isFilled |= shape.IsInBand(cell);
                isBatter |= !isFilled && IsBesideAShapeThatHolds(cell, shape);
            }
        }

        return isBatter && !isFilled;
    }

    /// <returns>The tile of a chunk; null where nothing dug with a shape comes near.</returns>
    public DugFieldTile? TileOf(int chunkIndex) => _tiles.GetValueOrDefault(chunkIndex);

    // Within the margin of the edge, which is as far as the field draws.
    private bool IsBesideAShapeThatHolds(int cell, DugShape shape)
    {
        var x = ((long)(cell % _layout.WidthCells) * _cells.CellMm) + (_cells.CellMm / 2);
        var z = ((long)(cell / _layout.WidthCells) * _cells.CellMm) + (_cells.CellMm / 2);
        for (var chord = 0; chord < shape.ChordCount; chord++)
        {
            if (shape.SignedDistanceMm(chord, x, z) <= _settings.MarginMm)
            {
                return _cells.HoldsAt(shape, x, z);
            }
        }

        return false;
    }

    private void Add((long Order, int Index) key, DugShape? known, PublishedExcavation entry)
    {
        var shape = known ?? new DugShape(entry.Order, entry.Shapes[key.Index], _grid);
        _shapes.Add(key, shape);
        Judge(shape, onlyChunks: null);
    }

    // Says again in which cells of its band a shape holds, and marks the tiles around those that change.
    private void Judge(DugShape shape, HashSet<int>? onlyChunks)
    {
        for (var i = 0; i < shape.Cells.Length; i++)
        {
            var cell = shape.Cells[i];
            var (column, row) = (cell % _layout.WidthCells, cell / _layout.WidthCells);
            var chunk = _layout.ChunkOf(column, row);
            if (onlyChunks is not null && !onlyChunks.Contains(chunk))
            {
                continue;
            }

            var holds = _relief.Chunk(chunk)[_layout.IndexInChunk(column, row)] == shape.BottomUnits
                && (!_lastOrderOfCell.TryGetValue(cell, out var last) || shape.Order >= last);
            if (holds != shape.Holds[i])
            {
                shape.Holds[i] = holds;
                MarkAround(column, row);
            }
        }
    }

    private void MarkHeld(DugShape shape)
    {
        for (var i = 0; i < shape.Cells.Length; i++)
        {
            if (shape.Holds[i])
            {
                MarkAround(shape.Cells[i] % _layout.WidthCells, shape.Cells[i] / _layout.WidthCells);
            }
        }
    }

    // A sample follows a cell of the band at most the margin and two cells away (see DugCells).
    private void MarkAround(int column, int row)
    {
        var reach = _settings.MarginMm + (2 * _cells.CellMm);
        var (west, east) = ChunksOf(column, reach, _layout.WidthCells);
        var (north, south) = ChunksOf(row, reach, _layout.HeightCells);
        for (var z = north; z <= south; z++)
        {
            for (var x = west; x <= east; x++)
            {
                _stale.Add((z * (_layout.WidthCells / _layout.ChunkSideCells)) + x);
            }
        }
    }

    private (int First, int Last) ChunksOf(int cell, int reachMm, int cells)
    {
        var last = (cells / _layout.ChunkSideCells) - 1;
        var min = ((long)cell * _cells.CellMm) - reachMm;
        var max = ((long)(cell + 1) * _cells.CellMm) + reachMm;

        return ((int)Math.Clamp(min / _chunkSideMm, 0, last), (int)Math.Clamp(max / _chunkSideMm, 0, last));
    }

    private bool Remake(int chunkIndex)
    {
        var chunksX = _layout.WidthCells / _layout.ChunkSideCells;
        var chunk = new DugChunk(
            (long)(chunkIndex % chunksX) * _chunkSideMm, (long)(chunkIndex / chunksX) * _chunkSideMm,
            (_chunkSideMm / _settings.SampleMm) + 1, _settings);
        var tile = DugFieldTile.Generate(in chunk, [.. _shapes.Values], _cells);
        if (tile is null)
        {
            return _tiles.Remove(chunkIndex);
        }

        _tiles[chunkIndex] = tile;
        return true;
    }
}
