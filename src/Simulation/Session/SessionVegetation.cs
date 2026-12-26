using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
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
        var table = game.Table<Substrate>();
        var substrates = owners.Terrain.SubstrateIds.Select(id => table.Get(table.IdOf(id))).ToArray();
        FreeCells = new FreeCells(new FreeCellSources(owners.Terrain, substrates));
        Grass = new HerbaceousLayer(owners.Terrain.Shape);
        _ = (parameters, new RoadSurfaceCells(owners.Roads.Network, owners.Terrain.Shape));
    }

    public HerbaceousLayer Grass { get; }

    public FreeCells FreeCells { get; }

    /// <summary>The moisture by the distance to the water; null if the game has a real one.</summary>
    public WaterProximityMoisture? Proximity { get; }

    /// <summary>What the grass has given to the soil since the game was mounted. A diagnostic until there is a soil
    /// system: nobody in the game reads it, so it is neither hashed nor saved.</summary>
    public OrganicMatterTally OrganicMatter { get; } = new();

    /// <summary>What goes into the hash and the save.</summary>
    public IReadOnlyList<ISavableState> States { get; } = [];

    public IReadOnlyList<IStepProcess> Processes { get; } = [];

    public static SessionVegetation Mount(SessionBase game, CellOwners owners) => new(game, owners);
}
