using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the soil system says the earth of a cut carries, in thousandths.</summary>
public readonly record struct SoilValues(long OrganicMatterThousandths, long PhThousandths);

/// <summary>The soil values of the excavated earth; only earth with soil carries them.</summary>
public interface IExcavatedSoil
{
    SoilValues ValuesOf(ReadOnlyMemory<CellThickness> cut, byte substrate);
}

/// <summary>The search of the free cell nearest to a point, ties by the lower cell.</summary>
public interface INearestFreeCell
{
    bool TryFind(long xMm, long zMm, Func<CellIndex, bool> isFree, out CellIndex cell);
}

/// <summary>What keeps an automatic stockpile off a cell and terraforming does not know of (CA-29a, CA-24i).
/// A player may place one on either.</summary>
public interface IAutomaticStockpileGround
{
    bool IsRoadOrWetPile(CellIndex cell);
}

/// <summary>What the excavated materials become in resources.</summary>
/// <param name="Substrates">In the order the substrate numbers of the grid point into, as
/// <paramref name="SubstrateIds"/>.</param>
public sealed record ExcavatedMaterials(
    IContentTable<ResourceDefinition> Resources,
    IReadOnlyList<Substrate> Substrates,
    IReadOnlyList<string> SubstrateIds,
    IExcavatedSoil Soil);

/// <summary>What is asked about the ground to make a new stockpile.</summary>
public sealed record SurplusGround(
    INearestFreeCell Search, IAutomaticStockpileGround Ground, IStockpileWater Water);

/// <summary>What a cut took out of the ground.</summary>
public readonly record struct Excavated(
    ReadOnlyMemory<CellThickness> Cut, ImmutableArray<MaterialVolume> Volumes);

/// <summary>Puts what is excavated in the stockpiles, making automatic ones for what fits in none (rule 5).
/// </summary>
public sealed class StockpileSurplus(
    Stockpiles stockpiles, StockpilePlacement placement, ExcavatedMaterials materials, SurplusGround ground)
{
    // The storage comes with each call: only command handlers may be given write access.

    /// <summary>Returns the stockpiles that received something, each once.</summary>
    public IReadOnlyList<StockpileId> Deposit(in Excavated excavated, IStorageSites storage) =>
        throw new NotImplementedException($"{stockpiles}{placement}{materials}{ground}");
}
