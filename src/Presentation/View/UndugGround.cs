using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The ground of a cell as if there were no trench in it.</summary>
public readonly record struct UndugCell(int HeightUnits, PaintColour Colour, byte GrassGreen, byte GrassDry);

/// <summary>The replicas the ground around a trench is read from.</summary>
public sealed record UndugSources(
    MirrorLayer<int> Relief, MirrorLayer<byte> Substrate, SubstratePalette Palette, GreeneryReplica Greenery);

/// <summary>
/// The ground under the drawn shapes, filled from the sides: each covered cell is the mean of the cells around it that
/// nobody has dug, the nearest weighing far more. It is kept apart from the replica: nothing drawn changes by it.
/// </summary>
public sealed class UndugGround
{
    private readonly DugField _field;
    private readonly UndugSources _sources;
    private readonly TerrainHeightLayout _layout;
    private readonly int _searchRadiusCells;
    private readonly int _chunksPerUpdate;
    private readonly Queue<int> _pending = new();
    private readonly HashSet<int> _isPending = [];
    private readonly Dictionary<int, Dictionary<int, UndugCell>> _values = [];
    private readonly HashSet<int> _changedSources = [];
    private readonly HashSet<int> _listed = [];
    private readonly SortedSet<int> _stale = [];
    private Dictionary<int, List<int>> _listedByChunk = [];
    private ImmutableArray<PublishedExcavation> _seen = [];

    public UndugGround(
        DugField field, UndugSources sources, TerrainHeightLayout layout, int searchRadiusCells, int chunksPerUpdate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunksPerUpdate);
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(searchRadiusCells);
        (_field, _sources, _layout, _searchRadiusCells) = (field, sources, layout, searchRadiusCells);
        _chunksPerUpdate = chunksPerUpdate;
    }

    /// <summary>The handler of <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
        if (layer == _sources.Relief.Id || layer == _sources.Substrate.Id
            || layer == _sources.Greenery.Green.Id || layer == _sources.Greenery.Dry.Id)
        {
            _changedSources.Add(chunkIndex);
        }
    }

    /// <summary>
    /// Fills again what the last changes touched, up to the chunks of one call; the rest waits for the next ones, in
    /// the order it arrived.
    /// </summary>
    /// <param name="dugChunks">What <see cref="DugField.Update"/> has just returned.</param>
    /// <returns>The chunks where the ground under the shapes is another, ascending.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<int> dugChunks)
    {
        ArgumentNullException.ThrowIfNull(dugChunks);
        TakeListedCells();
        if (dugChunks.Count > 0 || _changedSources.Count > 0)
        {
            FindStaleChunks(dugChunks);
            _changedSources.Clear();
            EnqueueStale();
        }

        // Apart, so that a call with nothing to do allocates nothing: in one expression the empty result would be a list.
        if (_pending.Count == 0)
        {
            return [];
        }

        return RefillPending();
    }

    private void EnqueueStale()
    {
        // Apart, because walking a sorted set allocates even when it is empty.
        if (_stale.Count == 0)
        {
            return;
        }

        foreach (var chunk in _stale)
        {
            if (_isPending.Add(chunk))
            {
                _pending.Enqueue(chunk);
            }
        }

        _stale.Clear();
    }

    private List<int> RefillPending()
    {
        var changed = new List<int>();
        for (var taken = 0; taken < _chunksPerUpdate && _pending.TryDequeue(out var chunk); taken++)
        {
            _isPending.Remove(chunk);
            if (Refill(chunk))
            {
                changed.Add(chunk);
            }
        }

        changed.Sort();
        return changed;
    }

    /// <param name="cell">The row-major index of the cell on the map.</param>
    /// <returns>False where the cell stays as it is.</returns>
    public bool TryGet(int cell, out UndugCell value)
    {
        value = default;
        var chunk = _layout.ChunkOf(cell % _layout.WidthCells, cell / _layout.WidthCells);
        return _values.TryGetValue(chunk, out var cells) && cells.TryGetValue(cell, out value);
    }

    private void TakeListedCells()
    {
        if (_field.Taken == _seen)
        {
            return;
        }

        _seen = _field.Taken;
        _listed.Clear();
        _listed.UnionWith(_seen.SelectMany(entry => entry.Cells).Select(cell => cell.Value));
        _listedByChunk = _listed
            .GroupBy(cell => _layout.ChunkOf(cell % _layout.WidthCells, cell / _layout.WidthCells))
            .ToDictionary(group => group.Key, group => group.ToList());
    }

    // Those the field remade, and those a changed source is within the search radius of. Walked from what is dug or
    // filled and not from the changes: the grass changes over the whole map at the end of a day, and one with nothing
    // dug and nothing filled would spend the cap of a call for nothing.
    private void FindStaleChunks(IReadOnlyList<int> dugChunks)
    {
        for (var i = 0; i < dugChunks.Count; i++)
        {
            if (_listedByChunk.ContainsKey(dugChunks[i]) || _values.ContainsKey(dugChunks[i]))
            {
                _stale.Add(dugChunks[i]);
            }
        }

        foreach (var (chunk, _) in _listedByChunk)
        {
            AddIfSourcesChangedAround(chunk);
        }

        foreach (var (chunk, _) in _values)
        {
            AddIfSourcesChangedAround(chunk);
        }
    }

    private void AddIfSourcesChangedAround(int chunk)
    {
        var chunksX = _layout.WidthCells / _layout.ChunkSideCells;
        var chunksZ = _layout.HeightCells / _layout.ChunkSideCells;
        var around = (_searchRadiusCells + _layout.ChunkSideCells - 1) / _layout.ChunkSideCells;
        var (column, row) = (chunk % chunksX, chunk / chunksX);
        for (var z = Math.Max(0, row - around); z <= Math.Min(chunksZ - 1, row + around); z++)
        {
            for (var x = Math.Max(0, column - around); x <= Math.Min(chunksX - 1, column + around); x++)
            {
                if (_changedSources.Contains((z * chunksX) + x))
                {
                    _stale.Add(chunk);
                    return;
                }
            }
        }
    }

    /// <returns>Whether the values of the chunk are others.</returns>
    private bool Refill(int chunk)
    {
        var filled = new Dictionary<int, UndugCell>();
        foreach (var cell in _listedByChunk.GetValueOrDefault(chunk) ?? [])
        {
            if (_field.Covers(cell) && Fill(cell) is { } value)
            {
                filled.Add(cell, value);
            }
        }

        var before = _values.GetValueOrDefault(chunk);
        if (filled.Count == (before?.Count ?? 0)
            && filled.All(now => before!.TryGetValue(now.Key, out var old) && old == now.Value))
        {
            return false;
        }

        Keep(chunk, filled);
        return true;
    }

    // Only the chunks with something filled are kept: they are walked whenever a source changes.
    private void Keep(int chunk, Dictionary<int, UndugCell> filled)
    {
        if (filled.Count > 0)
        {
            _values[chunk] = filled;
        }
        else
        {
            _values.Remove(chunk);
        }
    }

    // Null where there is nothing to fill from, or the cell stands above its sides: it is not a cut.
    private UndugCell? Fill(int cell)
    {
        var (column, row) = (cell % _layout.WidthCells, cell / _layout.WidthCells);
        var sum = default(WeighedGround);
        for (var z = Math.Max(0, row - _searchRadiusCells); z <= Math.Min(_layout.HeightCells - 1, row + _searchRadiusCells); z++)
        {
            for (var x = Math.Max(0, column - _searchRadiusCells); x <= Math.Min(_layout.WidthCells - 1, column + _searchRadiusCells); x++)
            {
                if (!_listed.Contains((z * _layout.WidthCells) + x))
                {
                    double squared = ((x - column) * (x - column)) + ((z - row) * (z - row));
                    sum.Add(CellAt(x, z), 1 / (squared * squared * squared));
                }
            }
        }

        var mean = sum.Weight > 0 ? sum.Mean() : (UndugCell?)null;
        return mean is { } found && HeightAt(column, row) <= found.HeightUnits ? mean : null;
    }

    private int HeightAt(int column, int row) =>
        _sources.Relief.Chunk(_layout.ChunkOf(column, row))[_layout.IndexInChunk(column, row)];

    private UndugCell CellAt(int column, int row)
    {
        var (chunk, at) = (_layout.ChunkOf(column, row), _layout.IndexInChunk(column, row));
        return new UndugCell(
            _sources.Relief.Chunk(chunk)[at],
            _sources.Palette.ColourOf(_sources.Substrate.Chunk(chunk)[at]),
            _sources.Greenery.Green.Chunk(chunk)[at],
            _sources.Greenery.Dry.Chunk(chunk)[at]);
    }

    private struct WeighedGround
    {
        private double _height, _red, _green, _blue, _grassGreen, _grassDry;

        public double Weight { get; private set; }

        public void Add(in UndugCell cell, double weight)
        {
            _height += weight * cell.HeightUnits;
            _red += weight * cell.Colour.Red;
            _green += weight * cell.Colour.Green;
            _blue += weight * cell.Colour.Blue;
            _grassGreen += weight * cell.GrassGreen;
            _grassDry += weight * cell.GrassDry;
            Weight += weight;
        }

        public readonly UndugCell Mean() => new(
            (int)Math.Round(_height / Weight),
            new PaintColour(Rounded(_red), Rounded(_green), Rounded(_blue)),
            Rounded(_grassGreen),
            Rounded(_grassDry));

        private readonly byte Rounded(double sum) => (byte)Math.Round(sum / Weight);
    }
}
