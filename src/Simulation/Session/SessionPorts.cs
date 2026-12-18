using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Session;

/// <summary>
/// The ports of the game whose systems have no code yet: neutral by default, replaced one by one (ADR-0029 D7).
/// </summary>
public sealed record SessionPorts
{
    public INeedSources Sources { get; init; } = AbsentNeedSources.Instance;

    public IWaterSource Water { get; init; } = AbsentWaterSource.Instance;

    public IHomeCellSource HomeCells { get; init; } = AbsentHomeCellSource.Instance;

    public INeedReservations Reservations { get; init; } = AbsentNeedReservations.Instance;

    public ISettlerMovement Movement { get; init; } = AbsentSettlerMovement.Instance;

    public IHousingPlaces HousingPlaces { get; init; } = AbsentHousingPlaces.Instance;

    public IHomeCapacity HomeCapacity { get; init; } = AbsentHomeCapacity.Instance;

    public INeedSupply Supply { get; init; } = AbsentNeedSupply.Instance;

    public IExtraDeathRisk ExtraDeathRisk { get; init; } = AbsentExtraDeathRisk.Instance;

    /// <summary>The CPU twin unless the host gives another, such as that of the GPU (hydrology 029).</summary>
    public WaterSolverFactory WaterSolver { get; init; } = SessionWater.CpuSolver;

    public IRainSource Rain { get; init; } = AbsentRain.Instance;

    public IYearTypeSource YearTypes { get; init; } = AbsentYearType.Instance;

    public ICellMoisture CellMoisture { get; init; } = AbsentCellMoisture.Instance;

    /// <summary>Null while there is no soil system: its neutral is made with the catalogue.</summary>
    public IExcavatedSoil? ExcavatedSoil { get; init; }

    public IStockpileObstacles StockpileObstacles { get; init; } = AbsentStockpileObstacles.Instance;

    public IStockpileHaulage StockpileHaulage { get; init; } = AbsentStockpileHaulage.Instance;

    public IRoadFootprintReader RoadFootprints { get; init; } = AbsentRoadFootprints.Instance;

    public IRoadPlants RoadPlants { get; init; } = AbsentRoadPlants.Instance;

    public IExcavatedSoil ExcavatedSoilFor(IContentTable<ResourceDefinition> resources) =>
        ExcavatedSoil ?? new AbsentExcavatedSoil(resources);

    /// <summary>
    /// The systems a neutral stands for, in ordinal order, so that two runs can be compared knowing what world
    /// each one was. Attributes and work have no port: their neutrals are processes; campsite and founders have
    /// none either: theirs are creation steps.
    /// </summary>
    public IReadOnlyList<string> AbsentSystems =>
        new (string System, bool IsAbsent)[]
        {
            ("attributes", true),
            ("buildings",
                HomeCells is AbsentHomeCellSource
                || HousingPlaces is AbsentHousingPlaces
                || HomeCapacity is AbsentHomeCapacity
                || StockpileObstacles is AbsentStockpileObstacles),
            ("campsite", true),

            // [PREGUNTA: aplicada la recomendada — the type of year is of climate, as the rain]
            ("climate", Rain is AbsentRain || YearTypes is AbsentYearType),
            ("founders", true),
            ("health", ExtraDeathRisk is AbsentExtraDeathRisk),
            ("logistics", StockpileHaulage is AbsentStockpileHaulage),
            ("needs_resources_bridge", Reservations is AbsentNeedReservations || Supply is AbsentNeedSupply),

            // The drinking water of needs, not hydrology, which is mounted.
            ("needs_water_source", Water is AbsentWaterSource),
            ("settler_transport", Movement is AbsentSettlerMovement),
            ("soil", ExcavatedSoil is null),
            ("soil_moisture", CellMoisture is AbsentCellMoisture),
            ("storage", Sources is AbsentNeedSources),
            ("vegetation", RoadPlants is AbsentRoadPlants),
            ("work", true),
        }
        .Where(entry => entry.IsAbsent)
        .Select(entry => entry.System)
        .ToArray();
}
