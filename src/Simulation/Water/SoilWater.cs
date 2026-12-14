using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The water of the soil of every cell. A new one is dry. Nothing is ever lost between the sheet and it: what
/// is not yet a whole unit of 0.1 L stays in the remainder of the cell (ADR-0013 D3).
/// </summary>
public sealed class SoilWater
{
    public SoilWater(GridShape shape) => throw new NotImplementedException();

    /// <summary>The water of the active layer, in units f of 0.1 L / 65,536.</summary>
    public uint WaterAt(CellIndex cell) => throw new NotImplementedException();

    public void SetWater(CellIndex cell, uint water) => throw new NotImplementedException();

    /// <summary>Water off the sheet that the layer has not taken yet, under one unit of 0.1 L, in units f.</summary>
    public int RemainderAt(CellIndex cell) => throw new NotImplementedException();

    /// <summary>The rain of the storm still to fall on the sheet, in units of 0.1 L.</summary>
    public int PendingRainAt(CellIndex cell) => throw new NotImplementedException();
}
