using System;

namespace TheGrass.Simulation.Water;

/// <summary>
/// What roads and vegetation change of the capacity to infiltrate (hydrology F2), with fractions in Q16.
/// </summary>
/// <param name="VegetationBoostQ16">"mejora_veg": how much a full cover adds to the capacity.</param>
public readonly record struct InfiltrationConditions(int VegetationBoostQ16)
{
    /// <summary>The road factor of every cell; empty where there is no road on the map.</summary>
    public ReadOnlyMemory<int> RoadFactorQ16 { get; init; }

    /// <summary>The plant cover of every cell; empty on a bare map.</summary>
    public ReadOnlyMemory<int> CoverQ16 { get; init; }

    /// <summary>A sheet at least this deep is visible water, which has no cover.</summary>
    public int VisibleWaterUnits { get; init; } = int.MaxValue;
}

/// <summary>The two classes of infiltration (hydrology F2, ADR-0013 D4).</summary>
public sealed class Infiltration
{
    public Infiltration(SoilLayers layers, SoilWater soil) => throw new NotImplementedException();

    /// <summary>
    /// One step of a storm. On its first step the soil takes what it can of the whole storm, unscaled by the
    /// calendar, and the excess is left pending; every step pours its share of it on the sheet.
    /// </summary>
    public void RunStorm(in StormStep storm, WaterState sheet, in InfiltrationConditions conditions) =>
        throw new NotImplementedException();

    /// <summary>The sheet already there infiltrates at the capacity over the natural days of the substep.</summary>
    public void RunSheet(int naturalDaysQ16, WaterState sheet, in InfiltrationConditions conditions) =>
        throw new NotImplementedException();
}
