using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.View;

/// <summary>
/// The field of what has been dug, by tiles of one chunk. A shape holds in a cell while its ground is at the bottom of
/// the shape; if the cell is among those a later order dug, the earlier shapes do not hold there. It also holds where a
/// trench has left the ground under its bottom, with its band or its bank, if the cell has not been filled since, once
/// its own works have come up to that cell: at a crossing both are drawn whole. It remakes a tile only when what holds near it changes.
/// </summary>
public sealed class DugField : IDugTileSource
{
    private readonly DugFieldSettings _settings;
    private readonly TerrainHeightLayout _layout;
    private readonly MirrorLayer<int> _relief;
    private readonly GridShape _grid;
    private readonly DugCells _cells;
    private readonly int _chunkSideMm;
    private readonly Dictionary<int, DugFieldTile> _tiles = [];
    private readonly DugHistory _history;
    private readonly HashSet<int> _changedGround = [];
    private readonly SortedSet<int> _stale = [];
    private readonly DugRuling _ruling;
    private ImmutableArray<PublishedExcavation> _taken = [];
    private Dictionary<(long Order, int Index), DugShape> _shapes = [];

    public DugField(DugFieldSettings settings, TerrainHeightLayout layout, MirrorLayer<int> relief)
    {
        ArgumentNullException.ThrowIfNull(relief);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.SampleMm, nameof(settings));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.MarginMm, nameof(settings));
        (_settings, _layout, _relief) = (settings, layout, relief);
        _history = new DugHistory(layout, relief);
        _grid = new GridShape(layout.WidthCells, layout.HeightCells, layout.ChunkSideCells);

        // A universal unit conversion, not a design value.
        var cellMm = (int)MathF.Round(layout.CellSideMetres * 1_000f);
        _cells = new DugCells(layout.WidthCells, layout.HeightCells, cellMm);
        _chunkSideMm = layout.ChunkSideCells * cellMm;
        if (_chunkSideMm % settings.SampleMm != 0)
        {
            throw new ArgumentException($"A chunk of {_chunkSideMm} mm is not whole samples of {settings.SampleMm} mm.");
        }

        _ruling = new DugRuling(SamplesPerSide, settings);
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
        foreach (var entry in excavations)
        {
            var isKept = previous.TryGetValue(entry.Order, out var shapes) && shapes == entry.Shapes;
            for (var i = 0; i < entry.Shapes.Length; i++)
            {
                var key = (entry.Order, i);
                _shapes.Add(key, isKept ? before[key] : new DugShape(entry.Order, entry.Shapes[i], _grid));
            }
        }

        // Every shape and cell first: a shape is judged against the other ones and the orders after its own too.
        _history.Take(excavations, _shapes.Values);
        foreach (var shape in _shapes.Values)
        {
            Judge(shape, onlyChunks: null);
        }

        foreach (var (key, shape) in before)
        {
            if (!_shapes.TryGetValue(key, out var now) || now != shape)
            {
                MarkHeld(shape);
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

    // With both edges.
    private int SamplesPerSide => (_chunkSideMm / _settings.SampleMm) + 1;

    /// <summary>What has been dug, as last taken.</summary>
    internal ImmutableArray<PublishedExcavation> Taken => _taken;

    /// <summary>
    /// Whether a cell that an order dug is drawn by a shape: in the band of a shape that holds there, or in the batter
    /// around one of the last order that dug it.
    /// </summary>
    internal bool Covers(int cell)
    {
        if (_history.LastOrderOf(cell) is not { } last)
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

    // Says again in which cells of its band a shape holds, and marks the tiles around those that change.
    private void Judge(DugShape shape, HashSet<int>? onlyChunks)
    {
        for (var i = 0; i < shape.Cells.Length; i++)
        {
            var cell = shape.Cells[i];
            var (column, row) = (cell % _layout.WidthCells, cell / _layout.WidthCells);
            if (onlyChunks is not null && !IsInOrNear(onlyChunks, column, row))
            {
                continue;
            }

            var holds = _history.Holds(shape, cell);
            if (holds != shape.Holds[i])
            {
                shape.Holds[i] = holds;
                MarkAround(column, row);
            }
        }
    }

    // Whether a shape holds in a cell depends on the ground of the ones around it too. Their square is no wider than a
    // chunk, so its corners are in all the chunks it touches.
    private bool IsInOrNear(HashSet<int> chunks, int column, int row)
    {
        const int Reach = DugHistory.ReachCells;
        var (west, east) = (Math.Max(0, column - Reach), Math.Min(_layout.WidthCells - 1, column + Reach));
        var (north, south) = (Math.Max(0, row - Reach), Math.Min(_layout.HeightCells - 1, row + Reach));

        return chunks.Contains(_layout.ChunkOf(west, north)) || chunks.Contains(_layout.ChunkOf(east, north))
            || chunks.Contains(_layout.ChunkOf(west, south)) || chunks.Contains(_layout.ChunkOf(east, south));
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

    // A sample follows a cell of the band at most the margin and two cells away (see DugCells), and the ones beside it.
    private void MarkAround(int column, int row)
    {
        var reach = _settings.MarginMm + (2 * _cells.CellMm) + _settings.SampleMm;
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
            SamplesPerSide, _settings);
        var tile = DugFieldTile.Generate(in chunk, [.. _shapes.Values], _cells, _ruling);
        if (tile is null)
        {
            return _tiles.Remove(chunkIndex);
        }

        _tiles[chunkIndex] = tile;
        return true;
    }
}
