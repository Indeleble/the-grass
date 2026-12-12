using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Where the river enters the map and where it leaves it (hydrology rules 2 and 13).</summary>
public sealed class RiverBoundary
{
    private readonly CellIndex[] _inlets;

    /// <exception cref="ArgumentException">No inlet, or cells not in increasing order.</exception>
    public RiverBoundary(IReadOnlyList<CellIndex> inletCells, IReadOnlyList<CellIndex> outletCells)
    {
        ArgumentNullException.ThrowIfNull(inletCells);
        ArgumentNullException.ThrowIfNull(outletCells);
        if (inletCells.Count == 0)
        {
            throw new ArgumentException("A river without inlet cells would lose its water.", nameof(inletCells));
        }

        _inlets = [.. InOrder(inletCells, nameof(inletCells))];
        Outlets = Array.AsReadOnly(InOrder(outletCells, nameof(outletCells)).ToArray());
    }

    public IReadOnlyList<CellIndex> Outlets { get; }

    /// <summary>Units not yet dealt to the inlets. Part of the state of the water.</summary>
    public long Remainder { get; private set; }

    /// <summary>Continues from a <see cref="Remainder"/> read before, with the same inlets.</summary>
    public void Restore(long remainder)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(remainder);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(remainder, _inlets.Length);

        Remainder = remainder;
    }

    /// <summary>The share of each inlet in the river water of one step: the same for all of them.</summary>
    public IReadOnlyList<WaterDeposit> Split(WaterVolume stepVolume)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stepVolume.TenthsOfLitre, nameof(stepVolume));

        var due = checked(Remainder + stepVolume.TenthsOfLitre);
        var share = checked((int)(due / _inlets.Length));
        Remainder = due % _inlets.Length;

        return Array.AsReadOnly(Array.ConvertAll(_inlets, cell => new WaterDeposit(cell, share)));
    }

    private static IReadOnlyList<CellIndex> InOrder(IReadOnlyList<CellIndex> cells, string name)
    {
        for (var i = 1; i < cells.Count; i++)
        {
            if (cells[i - 1].Value >= cells[i].Value)
            {
                throw new ArgumentException($"{name} is not in canonical order at position {i}.", name);
            }
        }

        return cells;
    }
}
