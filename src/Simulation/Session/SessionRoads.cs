using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>What a view needs to evaluate a roads plan as the owner does (ADR-0016 D7 and D8).</summary>
/// <param name="Rules">The very rules the handlers of the commands evaluate with: data/ is not read again.</param>
/// <param name="ReadersOf">The readers of a capture, with what prices the earthworks of a road.</param>
/// <param name="Shape">The map, to know which chunks a plan touches.</param>
public sealed record RoadPlanning(
    IRoadRulesReader Rules, Func<WorldCapture, IWorldReaders> ReadersOf, GridShape Shape);

/// <summary>
/// The roads of one game, as the root mounts them (stories montaje-019a-1 and 019a-2): their rules, what of them
/// goes into the hash and the save, the handlers of their commands and the footprints terraforming reads. It only
/// connects. Nothing builds a road yet.
/// </summary>
internal sealed class SessionRoads
{
    private readonly ITerrainReader _terrain;
    private readonly IRoadWorkOrders _orders;

    // The states and the terraforming come here for the 019b, which needs them for the work of the roads.
    private SessionRoads(SessionBase game, SessionWorldStates states, SessionTerraforming terraforming)
    {
        var shape = states.Terrain.Shape;
        _terrain = states.Terrain;
        _orders = terraforming.RoadWorkOrders;
        Rules = SessionRoadRules.From(game);
        Network = RoadNetwork.Create(
            shape.ChunksX, shape.ChunksZ, shape.ChunkSideCells * GridResolve.CellSizeMm, game.Table<RoadType>());
        States = [Network];
        Footprints = new RoadFootprints(Network, _orders, _terrain);
        Processes =
        [
            new RoadWorkProcess(
                Network,
                new RoadWorkProgress(
                    Network, _orders, game.Request.Ports.RoadPlants, SessionRoadRules.WorkRatesOf(game))),
        ];
    }

    public RoadPlanRules Rules { get; }

    // Stub of story herramientas 025: the red test comes first.
    public RoadPlanning Planning { get; } = new(null!, _ => null!, null!);

    public RoadNetwork Network { get; }

    /// <summary>What terraforming reads of the roads.</summary>
    public RoadFootprints Footprints { get; }

    public IReadOnlyList<IHashableState> States { get; }

    public IReadOnlyList<IStepProcess> Processes { get; }

    public static SessionRoads Mount(SessionBase game, SessionWorldStates states, SessionTerraforming terraforming) =>
        new(game, states, terraforming);

    public void Handle(CommandQueue queue)
    {
        queue.RegisterHandler(new BuildRoadHandler(Network, _orders, _terrain, Rules));
        queue.RegisterHandler(new CancelRoadHandler(Network, _orders));
        queue.RegisterHandler(new MoveNodeHandler(Network, _orders, _terrain, Rules));
        queue.RegisterHandler(new SplitSectionHandler(Network, Rules));
        queue.RegisterHandler(new DeleteSegmentHandler(Network, _orders, Rules));
        queue.RegisterHandler(new DismantleRoadHandler(Network, _orders, Rules));
    }
}
