using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Settlers;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using WaterWithdrawal = TheGrass.Simulation.Settlers.Needs.WaterWithdrawal;

namespace TheGrass.Simulation.Session;

// One neutral per port of a system with no code yet (ADR-0029 D7). Each says there is nothing, never that there
// is plenty, keeps no state and reads no data/. It is deleted when the real system takes its place.

/// <summary>Waits for storage, water and buildings: no candidates and no paths.</summary>
public sealed class AbsentNeedSources : INeedSources
{
    private AbsentNeedSources()
    {
    }

    public static AbsentNeedSources Instance { get; } = new();

    public ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId) => [];

    public bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs)
    {
        costMs = 0;
        return false;
    }

    public ReadOnlySpan<long> MealPlacesOf(SettlerId settler) => [];

    public bool TryGetCostFromPost(SettlerId settler, long building, out long costMs)
    {
        costMs = 0;
        return false;
    }
}

/// <summary>Waits for water: there is none to withdraw, and what is poured back is lost.</summary>
public sealed class AbsentWaterSource : IWaterSource
{
    private AbsentWaterSource()
    {
    }

    public static AbsentWaterSource Instance { get; } = new();

    public void Withdraw(in WaterWithdrawal withdrawal)
    {
    }

    public void Deposit(long cell, long units)
    {
    }
}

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

/// <summary>Waits for buildings: nobody has a home, so every settler gets the cell zero.</summary>
public sealed class AbsentHomeCellSource : IHomeCellSource
{
    private AbsentHomeCellSource()
    {
    }

    public static AbsentHomeCellSource Instance { get; } = new();

    public long HomeCellOf(SettlerId settler) => 0;
}

/// <summary>Waits for the bridge between needs and resources: no reservation is ever granted.</summary>
public sealed class AbsentNeedReservations : INeedReservations
{
    private AbsentNeedReservations()
    {
    }

    public static AbsentNeedReservations Instance { get; } = new();

    public void Reserve(in StockReservation reservation)
    {
    }

    public void Release(SettlerId settler)
    {
    }

    public bool TryGetReserved(SettlerId settler, int needId, out StockReservation reservation)
    {
        reservation = default;
        return false;
    }
}

/// <summary>Waits for settler transport: nobody ever arrives.</summary>
public sealed class AbsentSettlerMovement : ISettlerMovement
{
    private AbsentSettlerMovement()
    {
    }

    public static AbsentSettlerMovement Instance { get; } = new();

    public void HeadTo(SettlerId settler, Destination destination)
    {
    }

    public bool HasArrived(SettlerId settler, Destination destination) => false;
}

/// <summary>Waits for buildings: there are no dwellings.</summary>
public sealed class AbsentHousingPlaces : IHousingPlaces
{
    private AbsentHousingPlaces()
    {
    }

    public static AbsentHousingPlaces Instance { get; } = new();

    public ReadOnlySpan<Dwelling> Dwellings => [];
}

/// <summary>Waits for buildings: no home has a free place.</summary>
public sealed class AbsentHomeCapacity : IHomeCapacity
{
    private AbsentHomeCapacity()
    {
    }

    public static AbsentHomeCapacity Instance { get; } = new();

    public int FreePlacesAtHome(SettlerId settler) => 0;
}

/// <summary>Waits for alerts: what needs publishes is told to nobody; it keeps its own state all the same.</summary>
public sealed class AbsentNeedAlerts : INeedAlertSink
{
    private AbsentNeedAlerts()
    {
    }

    public static AbsentNeedAlerts Instance { get; } = new();

    public void Appear(in NeedAlertKey key, ReadOnlySpan<SettlerId> settlers, bool lacksWater)
    {
    }

    public void Resolve(in NeedAlertKey key)
    {
    }
}

/// <summary>
/// Waits for the bridge between needs and resources: nothing is taken from the world. With no reservation and no
/// water, nothing is served that could be.
/// </summary>
public sealed class AbsentNeedSupply : INeedSupply
{
    private AbsentNeedSupply()
    {
    }

    public static AbsentNeedSupply Instance { get; } = new();

    public void Consume(in NeedConsumption consumption)
    {
    }

    public void Burn(in FuelBurn burn)
    {
    }
}

/// <summary>Waits for attributes: no age is ever reached at which the body declines.</summary>
public sealed class AbsentDeclineAges : IDeclineAges
{
    private AbsentDeclineAges()
    {
    }

    public static AbsentDeclineAges Instance { get; } = new();

    // Beyond any life, so that it is never compared as reached; not a design value.
    public Ratio DeclineStartAgeYears => new(long.MaxValue, 1);

    public Ratio StrongDeclineAgeYears => new(long.MaxValue, 1);
}

/// <summary>Waits for health: it adds no risk of death.</summary>
public sealed class AbsentExtraDeathRisk : IExtraDeathRisk
{
    private AbsentExtraDeathRisk()
    {
    }

    public static AbsentExtraDeathRisk Instance { get; } = new();

    public Ratio ExtraYearlyRisk(SettlerId settler) => new(0, 1);
}

/// <summary>
/// Waits for attributes: everybody has the health of reference, which leaves the risk of death as it is. A health
/// cannot say "nothing", so this neutral is given that reference, from data (ADR-0029 D7, decision D23).
/// </summary>
public sealed class AbsentEffectiveHealth(Ratio referencePoints) : IEffectiveHealthSource
{
    public Ratio EffectiveHealthOf(SettlerId settler) => referencePoints;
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
