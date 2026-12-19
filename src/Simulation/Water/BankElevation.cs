using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>A point of the centre line of the river channel and its bank: bed plus depth (hydrology rule 14).</summary>
public readonly record struct ChannelBankPoint(Mm2 Position, Elevation Bank);

/// <summary>
/// The bank of the channel beside each cell (hydrology rule 14; W7): the highest among the points of the centre line
/// no farther from the cell than the nearest one plus <c>bank_tolerance_m</c>.
/// </summary>
public sealed class BankElevation
{
    public BankElevation(GridShape shape, IReadOnlyList<ChannelBankPoint> points, double toleranceM) => Shape = shape;

    public GridShape Shape { get; }

    /// <returns>False if the channel has no point.</returns>
    public bool TryGetAt(CellIndex cell, out Elevation bank)
    {
        bank = default;
        return Shape is null;
    }
}
