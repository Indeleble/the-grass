using System;
using System.Linq;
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

    // Scratch of one run, not state: what each row evaporated, and the shore cover of each cell with a sheet, which
    // is only kept on a map with cover.
    private long[] _takenOfRow = [];
    private int[] _shoreQ16 = [];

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

        // One partition per row: the count comes from the map, never from the threads. The shores of the whole map
        // are read before any cell dries, as the shore of a cell goes over other rows.
        var shape = sheet.Shape;
        if (_takenOfRow.Length != shape.HeightCells)
        {
            _takenOfRow = new long[shape.HeightCells];
        }

        var hasCover = !conditions.CoverQ16.IsEmpty;
        if (hasCover)
        {
            _shoreQ16 = _shoreQ16.Length == shape.CellCount ? _shoreQ16 : new int[shape.CellCount];
            runner.Run(shape.HeightCells, row => ReadShores(row, sheet, conditions));
        }

        runner.Run(
            shape.HeightCells, row => _takenOfRow[row] = EvaporateRow(row, sheet, naturalDaysQ16, conditions, hasCover));

        return _takenOfRow.Sum();
    }

    private void ReadShores(int row, WaterState sheet, in EvaporationConditions conditions)
    {
        var shape = sheet.Shape;
        for (var index = row * shape.WidthCells; index < (row + 1) * shape.WidthCells; index++)
        {
            var cell = new CellIndex(index);
            if (sheet.WaterAt(cell) > 0)
            {
                _shoreQ16[index] = ShoreCover.At(
                    shape, cell, conditions.ShoreRadiusCells, conditions.CoverQ16.Span, sheet, conditions.VisibleWaterUnits);
            }
        }
    }

    private long EvaporateRow(
        int row, WaterState sheet, int naturalDaysQ16, in EvaporationConditions conditions, bool hasCover)
    {
        long evaporated = 0;
        var width = sheet.Shape.WidthCells;
        for (var index = row * width; index < (row + 1) * width; index++)
        {
            var cell = new CellIndex(index);
            if (sheet.WaterAt(cell) > 0)
            {
                evaporated += Evaporate(cell, sheet, DemandOf(hasCover ? _shoreQ16[index] : 0, naturalDaysQ16, conditions));
            }
        }

        return evaporated;
    }

    private long Evaporate(CellIndex cell, WaterState sheet, long demand)
    {
        var held = (sheet.WaterAt(cell) * Unit) + _soil.Remainders[cell.Value];
        var taken = Math.Min(held, demand);
        var left = held - taken;

        sheet.SetWater(cell, (int)(left >> Q16));
        _soil.Remainders[cell.Value] = (ushort)(left & (Unit - 1));

        return taken;
    }

    // ET0 x (1 - shade x shore cover) over the natural days of the substep.
    private static long DemandOf(long shoreQ16, int naturalDaysQ16, in EvaporationConditions conditions)
    {
        var open = Unit - ((conditions.ShadeShoreQ16 * shoreQ16) >> Q16);
        var perDay = (conditions.Et0PerDay * open) >> Q16;

        return (perDay * naturalDaysQ16) >> Q16;
    }
}
