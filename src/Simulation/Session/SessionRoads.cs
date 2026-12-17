using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>
/// The roads of one game, as the root mounts them (story montaje-019a-1): their rules, what of them goes into the
/// hash and the save, and their processes. It only connects. Nothing lays a road yet.
/// </summary>
internal sealed class SessionRoads
{
    private SessionRoads(SessionBase game, GridShape shape)
    {
        Rules = SessionRoadRules.From(game);
        Network = RoadNetwork.Create(
            shape.ChunksX, shape.ChunksZ, shape.ChunkSideCells * GridResolve.CellSizeMm, game.Table<RoadType>());
        States = [Network];
    }

    public RoadPlanRules Rules { get; }

    public RoadNetwork Network { get; }

    public IReadOnlyList<IHashableState> States { get; }

    public IReadOnlyList<IStepProcess> Processes { get; } = [];

    public static SessionRoads Mount(SessionBase game, GridShape shape) => new(game, shape);
}
