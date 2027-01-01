using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The visible water that does not reach the river.</summary>
/// <param name="Bodies">How many bodies of water there are, each of cells that share a side.</param>
/// <param name="Units">Their water, in units of 0.1 L.</param>
/// <param name="LargestCell">The first cell of the body with most water; meaningless without bodies.</param>
/// <param name="LargestUnits">The water of that body.</param>
public readonly record struct IsolatedWaterFound(int Bodies, int Cells, long Units, GridCell LargestCell, long LargestUnits);

/// <summary>
/// Looks in a sheet for the visible water that no way through visible water joins with where the river enters or
/// leaves the map (story montaje 047). It keeps its buffers, so it is for one thread at a time.
/// </summary>
/// <param name="river">The cells where the river enters and leaves.</param>
/// <param name="visibleUnits">The least water of a cell that is seen as water.</param>
public sealed class IsolatedWater(GridShape shape, IReadOnlyList<CellIndex> river, int visibleUnits)
{
    // Whether the search has been in each cell, and the cells whose neighbours it still has to look at.
    private readonly bool[] _reached = new bool[shape.CellCount];
    private readonly Stack<int> _pending = [];

    public IsolatedWaterFound In(WaterSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        var water = sheet.Water.Span;
        if (water.Length != _reached.Length)
        {
            throw new ArgumentException($"A sheet of {water.Length} cells on a map of {_reached.Length}.", nameof(sheet));
        }

        Array.Clear(_reached);
        foreach (var cell in river)
        {
            BodyFrom(cell.Value, water);
        }

        var found = default(IsolatedWaterFound);
        for (var cell = 0; cell < water.Length; cell++)
        {
            // Asked here too, as most cells are dry and this runs over all of them.
            if (water[cell] >= visibleUnits && !_reached[cell])
            {
                found = With(found, shape.CellAt(new CellIndex(cell)), BodyFrom(cell, water));
            }
        }

        return found;
    }

    private static IsolatedWaterFound With(IsolatedWaterFound found, GridCell first, (int Cells, long Units) body)
    {
        var all = found with { Bodies = found.Bodies + 1, Cells = found.Cells + body.Cells, Units = found.Units + body.Units };
        return body.Units > found.LargestUnits ? all with { LargestCell = first, LargestUnits = body.Units } : all;
    }

    // Everything joined with a cell that the search has not reached yet.
    private (int Cells, long Units) BodyFrom(int first, ReadOnlySpan<int> water)
    {
        var (cells, units) = (0, 0L);
        Reach(first, water);
        while (_pending.TryPop(out var cell))
        {
            cells++;
            units += water[cell];
            var column = cell % shape.WidthCells;
            if (column > 0)
            {
                Reach(cell - 1, water);
            }

            if (column < shape.WidthCells - 1)
            {
                Reach(cell + 1, water);
            }

            Reach(cell - shape.WidthCells, water);
            Reach(cell + shape.WidthCells, water);
        }

        return (cells, units);
    }

    private void Reach(int cell, ReadOnlySpan<int> water)
    {
        if ((uint)cell < (uint)water.Length && water[cell] >= visibleUnits && !_reached[cell])
        {
            _reached[cell] = true;
            _pending.Push(cell);
        }
    }
}
