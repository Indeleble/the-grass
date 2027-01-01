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
/// <param name="Terraforming">The evaluator of a terrain plan, which prices its cut by the substrates of this map.</param>
/// <param name="MaxBatterWidthM">How far a bank may run from the band, from the data of the terraforming.</param>
public sealed record RoadPlanning(
    IRoadRulesReader Rules, Func<WorldCapture, IWorldReaders> ReadersOf, GridShape Shape,
    TerraformingPlanEvaluator Terraforming, double MaxBatterWidthM);

/// <summary>
/// The roads of one game, as the root mounts them (stories montaje-019a-1 and 019a-2): their rules, what of them
/// goes into the hash and the save, the handlers of their commands and the footprints terraforming reads. It only
/// connects.
/// </summary>
internal sealed class SessionRoads
{
    private readonly ITerrainReader _terrain;
    private readonly IRoadWorkOrders _orders;

    // What no deck may pass over. There is no system of buildings yet: with its source, the capture of the preview
    // needs it too, or it would not give the fingerprint of the command.
    private readonly RoadObstacles _obstacles;

    private SessionRoads(SessionBase game, SessionWorldStates states, SessionTerraforming terraforming)
    {
        var shape = states.Terrain.Shape;
        _terrain = states.Terrain;
        _orders = terraforming.RoadWorkOrders;
        _obstacles = RoadObstacles.Over(terraforming.Stockpiles);
        Rules = SessionRoadRules.From(game);
        Network = RoadNetwork.Create(
            shape.ChunksX, shape.ChunksZ, shape.ChunkSideCells * GridResolve.CellSizeMm, game.Table<RoadType>(), Rules);
        Planning = PlanningOf(game, states, shape);
        States = [Network];
        Publisher = new RoadNetworkPublisher(Network);
        Footprints = new RoadFootprints(Network, _orders, _terrain, Rules);
        Processes =
        [
            new RoadWorkProcess(
                Network,
                new RoadWorkProgress(
                    Network, _orders, game.Request.Ports.RoadPlants, SessionRoadRules.WorkRatesOf(game))),
        ];
    }

    public RoadPlanRules Rules { get; }

    /// <summary>What a view evaluates a plan with: the same rules as the handlers and the readers of a capture.</summary>
    public RoadPlanning Planning { get; }

    public RoadNetwork Network { get; }

    /// <summary>What terraforming reads of the roads.</summary>
    public RoadFootprints Footprints { get; }

    /// <summary>Publishes the network; the root registers it. It is no state: the hash does not see it.</summary>
    public RoadNetworkPublisher Publisher { get; }

    public IReadOnlyList<IHashableState> States { get; }

    public IReadOnlyList<IStepProcess> Processes { get; }

    // The earthworks of a capture are priced with the substrates in the order of the bytes of the terrain.
    private RoadPlanning PlanningOf(SessionBase game, SessionWorldStates states, GridShape shape)
    {
        var substrates = SessionTerraforming.SubstratesOf(game, states.Terrain);
        var parameters = game.Table<TerraformingParameters>().Get(0);

        var catalogue = new SubstrateCatalogue(substrates, states.Terrain.SubstrateIds);
        return new RoadPlanning(
            Rules, capture => new CaptureReaders(capture, substrates, parameters), shape,
            new TerraformingPlanEvaluator(catalogue), parameters.MaxBatterWidthM);
    }

    public static SessionRoads Mount(SessionBase game, SessionWorldStates states, SessionTerraforming terraforming) =>
        new(game, states, terraforming);

    public void Handle(CommandQueue queue)
    {
        queue.RegisterHandler(new BuildRoadHandler(Network, _orders, _terrain, Rules, _obstacles));
        queue.RegisterHandler(new CancelRoadHandler(Network, _orders, _terrain, Rules));
        queue.RegisterHandler(new MoveNodeHandler(Network, _orders, _terrain, Rules, _obstacles));
        queue.RegisterHandler(new SplitSectionHandler(Network, _terrain, Rules));
        queue.RegisterHandler(new DeleteSegmentHandler(Network, _orders, _terrain, Rules));
        queue.RegisterHandler(new DeleteSegmentsHandler(Network, _orders, _terrain, Rules));
        queue.RegisterHandler(new DismantleRoadHandler(Network, _orders, _terrain, Rules));
    }
}
