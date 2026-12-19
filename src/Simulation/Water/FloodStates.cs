using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary><c>flood_margin_m</c> and <c>flood_hysteresis_m</c> (hydrology rule 14).</summary>
public readonly record struct FloodLimits(double MarginM, double HysteresisM);

/// <summary>
/// Which cells are Flooded on the day (hydrology rule 14) and the lists of those that entered and left the state,
/// by cell index, for the alerts (ADR-0022 D5).
/// </summary>
public sealed class FloodStates
{
    public FloodStates(
        BankElevation banks, IReadOnlyList<CellIndex> channel, Func<CellIndex, Elevation> bed, FloodLimits limits)
    {
    }

    /// <summary>The cells that became Flooded on the last day evaluated, ascending.</summary>
    public IReadOnlyList<CellIndex> Entered { get; } = [];

    /// <summary>The cells that stopped being Flooded on the last day evaluated, ascending.</summary>
    public IReadOnlyList<CellIndex> Left { get; } = [];
}
