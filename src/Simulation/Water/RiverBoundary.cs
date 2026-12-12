using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Where the river enters the map and where it leaves it (hydrology rules 2 and 13).</summary>
public sealed class RiverBoundary
{
    public RiverBoundary(IReadOnlyList<CellIndex> inletCells, IReadOnlyList<CellIndex> outletCells)
    {
        throw new NotImplementedException();
    }

    public IReadOnlyList<CellIndex> Outlets => throw new NotImplementedException();

    /// <summary>Units not yet dealt to the inlets. Part of the state of the water.</summary>
    public long Remainder => throw new NotImplementedException();

    public void Restore(long remainder) => throw new NotImplementedException();

    /// <summary>The share of each inlet in the river water of one step.</summary>
    public IReadOnlyList<WaterDeposit> Split(WaterVolume stepVolume) => throw new NotImplementedException();
}
