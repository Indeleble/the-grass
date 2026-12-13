using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The state of a cell for the day (hydrology, «Estados y transiciones»). Flooded comes with historia 026.</summary>
public enum CellWaterState : byte
{
    Dry,
    Damp,
    Wet,
}

/// <summary>The moisture of the soil by cell, in percent, until the photo of H exists (historia 025).</summary>
public interface ICellMoisture
{
    double PercentAt(CellIndex cell);
}

/// <summary>
/// The states of the last day evaluated and the game days each cell has been without visible water (hydrology F0,
/// step 7; W10).
/// </summary>
public sealed class CellWaterStates
{
    /// <summary>The days without visible water of a cell that has had none since the game began.</summary>
    public const int NeverWet = int.MaxValue;

    public CellWaterStates(GridShape shape, double visibleMinDepthM, double dryMaxMoisturePct, int mudStripDays) =>
        throw new NotImplementedException();

    public CellWaterState At(CellIndex cell) => throw new NotImplementedException();

    public int DaysWithoutSheetAt(CellIndex cell) => throw new NotImplementedException();

    public bool IsInMudStrip(CellIndex cell) => throw new NotImplementedException();

    internal void Evaluate(WaterSheet photo, ICellMoisture moisture) => throw new NotImplementedException();
}
