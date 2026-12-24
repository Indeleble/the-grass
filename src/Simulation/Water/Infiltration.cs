using System;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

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

/// <summary>
/// The two classes of infiltration (hydrology F2, ADR-0013 D4), in integers over every cell of the map,
/// whatever chunks the surface water computes. The road factor and the cover are read for each cell.
/// </summary>
public sealed class Infiltration
{
    private const int Q16 = 16;
    private const long Unit = 1L << Q16;

    private readonly SoilLayers _layers;
    private readonly SoilWater _soil;

    public Infiltration(SoilLayers layers, SoilWater soil)
    {
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(soil);

        _layers = layers;
        _soil = soil;
    }

    /// <summary>
    /// One step of a storm. On its first step the soil takes what it can of the whole storm, unscaled by the
    /// calendar, and the excess is left pending; every step pours its share of it on the sheet.
    /// </summary>
    public void RunStorm(in StormStep storm, WaterState sheet, in InfiltrationConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (storm.IsFirstStep)
        {
            TakeStorm(storm.TotalDepth, sheet, conditions);
        }

        StormRain.Pour(storm, _soil, sheet);
    }

    /// <summary>The sheet already there infiltrates at the capacity over the natural days of the substep.</summary>
    public void RunSheet(
        int naturalDaysQ16, WaterState sheet, InfiltrationConditions conditions, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentOutOfRangeException.ThrowIfNegative(naturalDaysQ16);

        // One partition per row: the count comes from the map, never from the threads. Each cell only writes itself.
        var width = sheet.Shape.WidthCells;
        runner.Run(sheet.Shape.HeightCells, row =>
        {
            for (var index = row * width; index < (row + 1) * width; index++)
            {
                TakeSheet(new CellIndex(index), naturalDaysQ16, sheet, conditions);
            }
        });
    }

    private void TakeSheet(
        CellIndex cell, int naturalDaysQ16, WaterState sheet, in InfiltrationConditions conditions)
    {
        var index = cell.Value;
        var units = sheet.WaterAt(cell);
        if (units == 0)
        {
            return;
        }

        var available = (units * Unit) + _soil.Remainders[index];
        var capacity = checked(CapacityPerDay(cell, units, conditions) * naturalDaysQ16) >> Q16;
        var taken = Math.Min(Math.Min(available, capacity), RoomOf(cell));
        if (taken == 0)
        {
            return;
        }

        // Whole units leave the sheet; what the layer does not take of the last one waits in the remainder.
        var drawn = (Math.Max(0, taken - _soil.Remainders[index]) + Unit - 1) >> Q16;
        sheet.SetWater(cell, units - (int)drawn);
        _soil.Water[index] += (uint)taken;
        _soil.Remainders[index] = (ushort)(_soil.Remainders[index] + (drawn << Q16) - taken);
    }

    private void TakeStorm(long rainUnits, WaterState sheet, in InfiltrationConditions conditions)
    {
        for (var index = 0; index < sheet.Shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            var rain = checked(rainUnits * Unit);
            var capacity = CapacityPerDay(cell, sheet.WaterAt(cell), conditions);
            var taken = Math.Min(Math.Min(rain, capacity), RoomOf(cell));
            var left = rain + _soil.Remainders[index] - taken;

            _soil.Water[index] += (uint)taken;
            _soil.Remainders[index] = (ushort)(left & (Unit - 1));
            _soil.PendingRain[index] = checked(_soil.PendingRain[index] + (int)(left >> Q16));
            _soil.StormExcess[index] = _soil.PendingRain[index];
        }
    }

    // A layer may hold more than its retention after its column changes, and then it has no room.
    private long RoomOf(CellIndex cell) => Math.Max(0, (long)_layers.At(cell).MaxWater - _soil.Water[cell.Value]);

    // k x road factor x (1 + boost x cover), in units f a natural day.
    private long CapacityPerDay(CellIndex cell, int sheetUnits, in InfiltrationConditions conditions)
    {
        long capacity = _layers.At(cell).InfiltrationPerDay;
        if (!conditions.RoadFactorQ16.IsEmpty)
        {
            capacity = capacity * conditions.RoadFactorQ16.Span[cell.Value] >> Q16;
        }

        if (conditions.CoverQ16.IsEmpty || sheetUnits >= conditions.VisibleWaterUnits)
        {
            return capacity;
        }

        var boost = (long)conditions.VegetationBoostQ16 * conditions.CoverQ16.Span[cell.Value] >> Q16;

        return capacity * (Unit + boost) >> Q16;
    }
}
