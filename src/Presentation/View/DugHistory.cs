using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.View;

/// <summary>
/// What the orders have done to each cell, to say whether a shape holds there at the height of its ground. The rule is
/// that of <see cref="PublishedEarthworks.Excavations"/>.
/// </summary>
internal sealed class DugHistory(TerrainHeightLayout layout, MirrorLayer<int> relief)
{
    /// <summary>How far from a cell the ground may say whether a shape holds in it.</summary>
    // Not a design value: at a crossing of 10 degrees the points are this far from what the shallow one digs.
    public const int ReachCells = 6;

    private readonly Dictionary<int, long> _lastCut = [];
    private readonly Dictionary<int, long> _lastFill = [];
    private readonly Dictionary<long, ImmutableArray<CellIndex>> _cutByOrder = [];

    // The shapes that may share a cell with the one last asked about. They are looked for only for a shape with ground
    // below its bottom, which few have: an index by cell of all of them would be remade with every cut.
    private readonly List<DugShape> _near = [];
    private DugShape? _nearOf;
    private IReadOnlyCollection<DugShape> _shapes = [];

    /// <param name="excavations">By ascending order.</param>
    /// <param name="shapes">Those of all of them.</param>
    public void Take(ImmutableArray<PublishedExcavation> excavations, IReadOnlyCollection<DugShape> shapes)
    {
        (_shapes, _nearOf) = (shapes, null);
        _lastCut.Clear();
        _lastFill.Clear();
        _cutByOrder.Clear();
        foreach (var entry in excavations)
        {
            _cutByOrder.Add(entry.Order, entry.Cells);
            foreach (var cell in entry.Cells)
            {
                _lastCut[cell.Value] = entry.Order;
            }

            foreach (var cell in entry.Filled)
            {
                _lastFill[cell.Value] = entry.Order;
            }
        }
    }

    /// <returns>The last order that cut the cell; null if none has.</returns>
    public long? LastOrderOf(int cell) => _lastCut.TryGetValue(cell, out var order) ? order : null;

    /// <summary>For a cell of the band of the shape. It depends on the ground of the cell and of the ones around it.</summary>
    public bool Holds(DugShape shape, int cell)
    {
        var ground = GroundAt(cell);
        if (ground == shape.BottomUnits)
        {
            return !IsVoided(shape, cell);
        }

        return ground < shape.BottomUnits
            && HoldsBelow(shape, cell, ground)
            && (HasDug(shape, cell) || HasComeUpTo(shape, cell));
    }

    private int GroundAt(int cell)
    {
        var (column, row) = (cell % layout.WidthCells, cell / layout.WidthCells);
        return relief.Chunk(layout.ChunkOf(column, row))[layout.IndexInChunk(column, row)];
    }

    // Another shape holds there at the height of the ground, and the cell was cut down to this one and not filled since.
    private bool HoldsBelow(DugShape shape, int cell, int ground)
    {
        var (isStanding, isCutDown) = (false, false);
        foreach (var other in NearOf(shape))
        {
            if (other.BottomUnits > shape.BottomUnits || !other.IsInBand(cell))
            {
                continue;
            }

            isStanding |= other.BottomUnits == ground && !IsVoided(other, cell);
            isCutDown |= other.Order <= shape.Order && HasCut(other.Order, cell) && !IsFilledSince(cell, other.Order);
        }

        return isStanding && isCutDown;
    }

    // The cells of an order do not say which of its shapes dug them: with a deeper one there, it may have been that one.
    private bool HasDug(DugShape shape, int cell)
    {
        if (!HasCut(shape.Order, cell) || IsFilledSince(cell, shape.Order))
        {
            return false;
        }

        foreach (var other in NearOf(shape))
        {
            if (other.Order == shape.Order && other.BottomUnits < shape.BottomUnits && other.IsInBand(cell))
            {
                return false;
            }
        }

        return true;
    }

    // An order is published from its confirmation on and does not dig a cell it finds deeper, so nothing in that cell
    // says whether its works have come that far: the nearest cells of the band that it does have to dig do.
    private bool HasComeUpTo(DugShape shape, int cell)
    {
        for (var away = 1; away <= ReachCells; away++)
        {
            if (IsAtItsBottomAt(shape, cell, away) is { } hasCome)
            {
                return hasCome;
            }
        }

        return false;
    }

    /// <returns>Null when the shape has nothing to dig in the cells that are so far away.</returns>
    private bool? IsAtItsBottomAt(DugShape shape, int cell, int away)
    {
        var (column, row) = (cell % layout.WidthCells, cell / layout.WidthCells);
        bool? isAtBottom = null;
        for (var z = Math.Max(0, row - away); z <= Math.Min(layout.HeightCells - 1, row + away); z++)
        {
            // The rows between the first and the last have only their two ends that far.
            var step = Math.Abs(z - row) == away ? 1 : 2 * away;
            for (var x = column - away; x <= column + away; x += step)
            {
                var other = (z * layout.WidthCells) + x;
                if (x < 0 || x >= layout.WidthCells || !shape.IsInBand(other) || GroundAt(other) < shape.BottomUnits)
                {
                    continue;
                }

                if (GroundAt(other) == shape.BottomUnits && !IsVoided(shape, other))
                {
                    return true;
                }

                isAtBottom = false;
            }
        }

        return isAtBottom;
    }

    // Itself included.
    private List<DugShape> NearOf(DugShape shape)
    {
        if (_nearOf != shape)
        {
            _nearOf = shape;
            _near.Clear();
            foreach (var other in _shapes)
            {
                if (other.MayShareCellsWith(shape))
                {
                    _near.Add(other);
                }
            }
        }

        return _near;
    }

    private bool IsVoided(DugShape shape, int cell) => _lastCut.TryGetValue(cell, out var last) && shape.Order < last;

    // The closing fill of a cancelled order comes after its own cuts.
    private bool IsFilledSince(int cell, long order) => _lastFill.TryGetValue(cell, out var fill) && fill >= order;

    // By halves: the cells of an order are published ascending.
    private bool HasCut(long order, int cell)
    {
        var cells = _cutByOrder[order];
        var (first, last) = (0, cells.Length - 1);
        while (first <= last)
        {
            var middle = (first + last) / 2;
            if (cells[middle].Value == cell)
            {
                return true;
            }

            (first, last) = cells[middle].Value < cell ? (middle + 1, last) : (first, middle - 1);
        }

        return false;
    }
}
