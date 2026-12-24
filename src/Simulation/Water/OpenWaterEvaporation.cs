using System;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>What free evaporation reads (hydrology F4); the amounts are per natural day, in units f.</summary>
/// <param name="Et0PerDay">Reference evapotranspiration of the season (hydrology F3).</param>
/// <param name="ShadeShoreQ16">"sombra_orilla": how much the cover of the shore reduces it.</param>
public readonly record struct EvaporationConditions(long Et0PerDay, int ShadeShoreQ16)
{
    /// <summary>The published cover of every cell; empty on a bare map.</summary>
    public ReadOnlyMemory<int> CoverQ16 { get; init; }

    /// <summary>"radio_orilla_m" in cells.</summary>
    public int ShoreRadiusCells { get; init; } = 1;

    /// <summary>A sheet at least this deep is visible water, which has no cover.</summary>
    public int VisibleWaterUnits { get; init; } = int.MaxValue;
}

/// <summary>
/// The evaporation of the sheet as free water, in every substep and over every cell of the map, whatever
/// chunks the surface computes (ADR-0013 D12). What does not make a whole unit of 0.1 L waits in the
/// remainder of the cell, which is part of the sheet.
/// </summary>
public sealed class OpenWaterEvaporation
{
    private const int Q16 = 16;
    private const long Unit = 1L << Q16;

    private readonly SoilWater _soil;

    public OpenWaterEvaporation(SoilWater soil)
    {
        ArgumentNullException.ThrowIfNull(soil);

        _soil = soil;
    }

    /// <returns>The water that left the map, in units f.</returns>
    public long Run(int naturalDaysQ16, WaterState sheet, EvaporationConditions conditions, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentOutOfRangeException.ThrowIfNegative(naturalDaysQ16);

        long evaporated = 0;
        for (var index = 0; index < sheet.Shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            if (sheet.WaterAt(cell) > 0)
            {
                evaporated += Evaporate(cell, sheet, naturalDaysQ16, conditions);
            }
        }

        return evaporated;
    }

    private long Evaporate(CellIndex cell, WaterState sheet, int naturalDaysQ16, in EvaporationConditions conditions)
    {
        var held = (sheet.WaterAt(cell) * Unit) + _soil.Remainders[cell.Value];
        var taken = Math.Min(held, DemandOf(cell, sheet, naturalDaysQ16, conditions));
        var left = held - taken;

        sheet.SetWater(cell, (int)(left >> Q16));
        _soil.Remainders[cell.Value] = (ushort)(left & (Unit - 1));

        return taken;
    }

    // ET0 x (1 - shade x shore cover) over the natural days of the substep.
    private static long DemandOf(CellIndex cell, WaterState sheet, int naturalDaysQ16, in EvaporationConditions conditions)
    {
        long shore = 0;
        if (!conditions.CoverQ16.IsEmpty)
        {
            shore = ShoreCover.At(
                sheet.Shape, cell, conditions.ShoreRadiusCells, conditions.CoverQ16.Span, sheet, conditions.VisibleWaterUnits);
        }

        var open = Unit - ((conditions.ShadeShoreQ16 * shore) >> Q16);
        var perDay = (conditions.Et0PerDay * open) >> Q16;

        return (perDay * naturalDaysQ16) >> Q16;
    }
}
