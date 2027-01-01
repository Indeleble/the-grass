using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

// One neutral per port of a system with no code yet (ADR-0029 D7). Each says there is nothing, never that there
// is plenty, keeps no state and reads no data/. It is deleted when the real system takes its place. Those of the
// ports the settlers ask are in AbsentSettlerPorts.cs.

/// <summary>Waits for climate: it never rains.</summary>
public sealed class AbsentRain : IRainSource
{
    private AbsentRain()
    {
    }

    public static AbsentRain Instance { get; } = new();

    public bool TryGetStormStep(long worldStep, out StormStep storm)
    {
        storm = default;
        return false;
    }
}

/// <summary>Waits for climate: every year is a normal one, neither dry nor wet.</summary>
public sealed class AbsentYearType : IYearTypeSource
{
    private AbsentYearType()
    {
    }

    public static AbsentYearType Instance { get; } = new();

    public YearType CurrentYearType => YearType.Normal;
}

/// <summary>Waits for soil moisture: no soil holds any, so a cell without visible water is dry.</summary>
public sealed class AbsentCellMoisture : ICellMoisture
{
    private AbsentCellMoisture()
    {
    }

    public static AbsentCellMoisture Instance { get; } = new();

    public double PercentAt(CellIndex cell) => 0;
}

/// <summary>
/// Waits for soil: earth with soil must carry organic matter and pH, so what is dug carries the least the catalogue
/// of resources allows of each, whatever the cut.
/// </summary>
// [PREGUNTA: aplicada la recomendada — the minimum of each range, instead of values of its own in data/]
public sealed class AbsentExcavatedSoil(IContentTable<ResourceDefinition> resources) : IExcavatedSoil
{
    // Lots take their continuous values in thousandths: a unit of measure.
    private const int Thousand = 1000;

    public SoilValues ValuesOf(ReadOnlyMemory<CellThickness> cut, byte substrate) =>
        new(MinimumOf("organic_matter_pct"), MinimumOf("ph"));

    private long MinimumOf(string attributeId)
    {
        var earth = resources.Get(resources.IdOf(ExcavatedMaterials.Earth));
        var range = earth.Attributes.OfType<ContinuousAttributeDefinition>().Single(one => one.Id == attributeId);
        return (long)Math.Ceiling(range.Minimum * Thousand);
    }
}

/// <summary>Waits for buildings, storages and footbridges: nothing is in the way of a stockpile.</summary>
public sealed class AbsentStockpileObstacles : IStockpileObstacles
{
    private AbsentStockpileObstacles()
    {
    }

    public static AbsentStockpileObstacles Instance { get; } = new();

    public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
}

/// <summary>Waits for logistics: nobody carries, so what a stockpile is asked to hand over stays in it.</summary>
public sealed class AbsentStockpileHaulage : IStockpileHaulage
{
    private AbsentStockpileHaulage()
    {
    }

    public static AbsentStockpileHaulage Instance { get; } = new();

    public void Haul(in StockpileHaul haul)
    {
    }
}

/// <summary>Waits for vegetation: there are no plants to clear from the surface of a road.</summary>
public sealed class AbsentRoadPlants : IRoadPlants
{
    private AbsentRoadPlants()
    {
    }

    public static AbsentRoadPlants Instance { get; } = new();

    public int RemoveUnder(RoadSectionId section) => 0;
}

/// <summary>Waits for roads to be mounted (montaje 019a): no cell is under one.</summary>
public sealed class AbsentRoadFootprints : IRoadFootprintReader
{
    private AbsentRoadFootprints()
    {
    }

    public static AbsentRoadFootprints Instance { get; } = new();

    public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => [];
}
