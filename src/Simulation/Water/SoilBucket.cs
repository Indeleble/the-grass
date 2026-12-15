using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>What the bucket of one cell loses in a substep, in units f.</summary>
public readonly record struct BucketFlows(long Evaporation, long Transpiration, long Percolation)
{
    public long Total => Evaporation + Transpiration + Percolation;

    /// <summary>
    /// What is wanted, cut to what is there (hydrology F3, without cuts below zero): evaporation first, then
    /// the plants, and percolation only from what is over the field capacity and fits in the aquifer.
    /// </summary>
    public static BucketFlows Limited(long water, long fieldWater, BucketFlows wanted, long aquiferRoom)
    {
        var evaporation = Math.Min(wanted.Evaporation, water);
        var transpiration = Math.Min(wanted.Transpiration, water - evaporation);
        var spare = Math.Max(0, water - evaporation - transpiration - fieldWater);
        var percolation = Math.Min(Math.Min(wanted.Percolation, spare), aquiferRoom);

        return new BucketFlows(evaporation, transpiration, percolation);
    }
}

/// <summary>What the bucket of one cell reads (hydrology F3); the amounts are per natural day, in units f.</summary>
/// <param name="Et0PerDay">Reference evapotranspiration of the season (hydrology F3).</param>
/// <param name="ShadeQ16">"sombra_veg": how much the cover reduces the evaporation.</param>
public readonly record struct BucketCell(long Et0PerDay, int ShadeQ16)
{
    /// <summary>The cover of the cell, which is none where there is visible water.</summary>
    public int CoverQ16 { get; init; }

    /// <summary>"T_plantas": what the plants ask to transpire.</summary>
    public long PlantDemandPerDay { get; init; }

    /// <summary>A cell with a sheet evaporates as free water, so its soil does not.</summary>
    public bool HasSheet { get; init; }

    /// <summary>What still fits in the aquifer of the reach, in units f.</summary>
    public long AquiferRoom { get; init; } = long.MaxValue;
}

/// <summary>What the bucket reads for every cell of the map; empty memories mean none.</summary>
public readonly record struct BucketConditions(long Et0PerDay, int ShadeVegQ16)
{
    public ReadOnlyMemory<int> CoverQ16 { get; init; }

    public ReadOnlyMemory<long> PlantDemandPerDay { get; init; }

    public ReadOnlyMemory<long> AquiferRoom { get; init; }

    /// <summary>A sheet at least this deep is visible water, which has no cover.</summary>
    public int VisibleWaterUnits { get; init; } = int.MaxValue;
}

/// <summary>
/// The exponential bucket of the soil water (hydrology F3, ADR-0013 D5): in a substep the losses are linear in
/// W, which decays to its limit, and evaporation, plants and percolation are taken with the mean W of the
/// substep, read from the two tables of <see cref="BucketTables"/>.
/// </summary>
public sealed class SoilBucket
{
    private const int Q16 = 16;

    private readonly SoilLayers _layers;
    private readonly SoilWater _soil;
    private readonly BucketTables _tables;
    private readonly int _maxTranspirationQ16;
    private readonly long[] _percolated;

    /// <param name="maxTranspirationQ16">"f_transpiracion_max": the part of the shade saving the plants can use.</param>
    public SoilBucket(SoilLayers layers, SoilWater soil, BucketTables tables, int maxTranspirationQ16)
    {
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(soil);
        ArgumentNullException.ThrowIfNull(tables);

        _layers = layers;
        _soil = soil;
        _tables = tables;
        _maxTranspirationQ16 = maxTranspirationQ16;
        _percolated = new long[soil.Water.Length];
    }

    /// <summary>What the cell has percolated since the sums were last taken, in units f.</summary>
    public long PercolatedAt(CellIndex cell) => _percolated[cell.Value];

    /// <summary>One substep of every cell, however the surface chooses its chunks.</summary>
    public void Run(int naturalDaysQ16, WaterState sheet, in BucketConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(sheet);

        for (var index = 0; index < sheet.Shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            var units = sheet.WaterAt(cell);
            var visible = units >= conditions.VisibleWaterUnits;
            var input = new BucketCell(conditions.Et0PerDay, conditions.ShadeVegQ16)
            {
                CoverQ16 = visible || conditions.CoverQ16.IsEmpty ? 0 : conditions.CoverQ16.Span[index],
                PlantDemandPerDay = conditions.PlantDemandPerDay.IsEmpty ? 0 : conditions.PlantDemandPerDay.Span[index],
                HasSheet = units > 0,
                AquiferRoom = conditions.AquiferRoom.IsEmpty ? long.MaxValue : conditions.AquiferRoom.Span[index],
            };

            _percolated[index] += Step(cell, naturalDaysQ16, input).Percolation;
        }
    }

    /// <summary>One substep of one cell: takes what it loses out of its water.</summary>
    public BucketFlows Step(CellIndex cell, int naturalDaysQ16, in BucketCell input)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(naturalDaysQ16);

        var layers = _layers.At(cell);
        long water = _soil.Water[cell.Value];
        var wanted = Wanted(water, layers, naturalDaysQ16, input);
        var flows = BucketFlows.Limited(water, layers.FieldWater, wanted, input.AquiferRoom);
        _soil.Water[cell.Value] = (uint)(water - flows.Total);

        return flows;
    }

    // The losses are rates per unit of W (Q16 per day); the plants are a fixed sink while they ask for less than
    // the shade lets them use, and linear in W when they ask for more.
    private BucketFlows Wanted(long water, in SoilCellLayers layers, int naturalDaysQ16, in BucketCell input)
    {
        var shaded = Mul(input.Et0PerDay, input.ShadeQ16);
        var evaporationRate = input.HasSheet ? 0 : ((input.Et0PerDay - Mul(shaded, input.CoverQ16)) << Q16) / layers.MaxWater;
        var plantRate = (Mul(Mul(shaded, input.CoverQ16), _maxTranspirationQ16) << Q16) / layers.MaxWater;
        var fixedPlants = input.PlantDemandPerDay <= Mul(plantRate, water);
        var percolationRate = PercolationRate(water, layers, input.AquiferRoom);

        var decay = evaporationRate + percolationRate + (fixedPlants ? 0 : plantRate);
        var source = Mul(percolationRate, layers.FieldWater) - (fixedPlants ? input.PlantDemandPerDay : 0);
        var x = Mul(decay, naturalDaysQ16);
        var mean = Math.Clamp(
            Mul(water, _tables.PhiQ16(x)) + Mul(Mul(source, naturalDaysQ16), _tables.PsiQ16(x)), 0, water);

        return new BucketFlows(
            Mul(Mul(evaporationRate, mean), naturalDaysQ16),
            Mul(Math.Min(input.PlantDemandPerDay, Mul(plantRate, mean)), naturalDaysQ16),
            Mul(Mul(percolationRate, Math.Max(0, mean - layers.FieldWater)), naturalDaysQ16));
    }

    // k_perc x (W - W_campo) / (W_max - W_campo), which is nothing under the field capacity or with no room.
    private static long PercolationRate(long water, in SoilCellLayers layers, long aquiferRoom)
    {
        var span = (long)layers.MaxWater - layers.FieldWater;

        return water <= layers.FieldWater || span <= 0 || aquiferRoom <= 0
            ? 0
            : ((long)layers.PercolationPerDay << Q16) / span;
    }

    private static long Mul(long value, long factorQ16) => checked(value * factorQ16) >> Q16;
}
