using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>The systems of a game that take up its cells, all of them already mounted.</summary>
internal sealed record CellOwners(
    TerrainGrid Terrain, ResourceSites Resources, CellWaterStates Water, SessionTerraforming Terraforming)
{
    public required SessionRoads Roads { get; init; }
}

/// <summary>
/// The vegetation of one game, as the root mounts it (story vegetacion-029): the spontaneous grass, its processes and
/// its state. It only connects. There are no plants yet, so vegetation stays among the absent systems.
/// </summary>
internal sealed class SessionVegetation
{
    private SessionVegetation(SessionBase game, CellOwners owners)
    {
        var parameters = game.Table<VegetationParameters>().Get(0);
        var substrates = SessionTerraforming.SubstratesOf(game, owners.Terrain);
        FreeCells = new FreeCells(SourcesOf(owners, substrates, game.Request.Ports.StockpileObstacles));
        Grass = new HerbaceousLayer(owners.Terrain.Shape);
        States = [Grass];
        if (game.Request.Ports.CellMoisture is AbsentCellMoisture)
        {
            Proximity = new WaterProximityMoisture(owners.Terrain.Shape, parameters.ProvisionalMoisture);
        }

        var fertility = FertilityOf(owners.Terrain.SubstrateIds, substrates, parameters);
        var day = new HerbaceousDayStep(
            Grass, new HerbaceousConditions(FreeCells, fertility, parameters.Herb), OrganicMatter);
        Processes =
        [
            new VegetationTerrainChangeProcess(day, owners.Terrain.ChangeRecorder.Changes),
            new VegetationDayProcess(
                day,
                runner => MoistureToday(runner, owners.Water, game.Request.Ports.CellMoisture),
                SessionWater.CpuPartitions()),
        ];
        Publisher = new HerbaceousPublisher(
            Grass, owners.Terrain.ChangeRecorder.Changes, SessionWater.CpuPartitions());
    }

    public HerbaceousPublisher Publisher { get; }

    public HerbaceousLayer Grass { get; }

    public FreeCells FreeCells { get; }

    /// <summary>The moisture by the distance to the water; null if the game has a real one.</summary>
    public WaterProximityMoisture? Proximity { get; }

    /// <summary>What the grass has given to the soil since the game was mounted. A diagnostic until there is a soil
    /// system: nobody in the game reads it, so it is neither hashed nor saved.</summary>
    public OrganicMatterTally OrganicMatter { get; } = new();

    /// <summary>What goes into the hash and the save.</summary>
    public IReadOnlyList<ISavableState> States { get; }

    public IReadOnlyList<IStepProcess> Processes { get; }

    public static SessionVegetation Mount(SessionBase game, CellOwners owners) => new(game, owners);

    private ICellMoisture MoistureToday(IPartitionRunner runner, CellWaterStates water, ICellMoisture real)
    {
        if (Proximity is null)
        {
            return real;
        }

        Proximity.Evaluate(water, runner);

        return Proximity;
    }

    // There are no decks of footbridges yet: whoever brings them hands them over here (montaje 031a).
    private static FreeCellSources SourcesOf(
        CellOwners owners, Substrate[] substrates, IStockpileObstacles obstacles) =>
        new(owners.Terrain, substrates)
        {
            // Without anything in the way, not asking spares a call per cell and day.
            Buildings = obstacles is AbsentStockpileObstacles ? null : new BuildingsOnCells(obstacles),
            Water = owners.Water,
            Resources = owners.Resources,
            Stockpiles = owners.Terraforming.Stockpiles,
            Roads = new RoadSurfaceCells(owners.Roads.Network, owners.Terrain.Shape),
            Works = owners.Terraforming.Orders,
        };

    // Rock has none in data/, and that of a rock is never read.
    private static double[] FertilityOf(
        IReadOnlyList<string> ids, Substrate[] substrates, VegetationParameters parameters) =>
        [.. ids.Select((id, at) => substrates[at].IsRock
            ? 0
            : parameters.Fertility.Single(entry => entry.SubstrateId == id).Fertility)];

    // A footbridge takes nothing: its deck passes over the cell and grass grows under it.
    private sealed class BuildingsOnCells(IStockpileObstacles obstacles) : IRoadObstacleReader
    {
        public DeckObstacle At(CellIndex cell) =>
            obstacles.At(cell) is StockpileObstacle.Building or StockpileObstacle.Storage
                ? DeckObstacle.Building
                : DeckObstacle.None;
    }
}
