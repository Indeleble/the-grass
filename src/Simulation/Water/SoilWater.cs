using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The water of the soil of every cell. A new one is dry. Nothing is ever lost between the sheet and it: what
/// is not yet a whole unit of 0.1 L stays in the remainder of the cell (ADR-0013 D3).
/// </summary>
public sealed class SoilWater
{
    // Only the infiltration moves water in and out of these.
    internal readonly uint[] Water;
    internal readonly ushort[] Remainders;

    // The excess of the storm as it was set, which the hyetograph shares out, and what is left of it.
    internal readonly int[] StormExcess;
    internal readonly int[] PendingRain;

    public SoilWater(GridShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Water = new uint[shape.CellCount];
        Remainders = new ushort[shape.CellCount];
        StormExcess = new int[shape.CellCount];
        PendingRain = new int[shape.CellCount];
    }

    /// <summary>The water of the active layer, in units f of 0.1 L / 65,536.</summary>
    public uint WaterAt(CellIndex cell) => Water[cell.Value];

    public void SetWater(CellIndex cell, uint water) => Water[cell.Value] = water;

    /// <summary>Water off the sheet that the layer has not taken yet, under one unit of 0.1 L, in units f.</summary>
    public int RemainderAt(CellIndex cell) => Remainders[cell.Value];

    /// <summary>The rain of the storm still to fall on the sheet, in units of 0.1 L.</summary>
    public int PendingRainAt(CellIndex cell) => PendingRain[cell.Value];
}
