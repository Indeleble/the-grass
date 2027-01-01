using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>
/// Terraforming of one game, as the root mounts it (story montaje-020b): its states, the handlers of its commands
/// and its processes. It only connects. The extraction of a cell is not here: it waits for mining.
/// </summary>
internal sealed class SessionTerraforming
{
    public const string Emitter = "world.terraforming";

    private readonly SessionBase _game;
    private readonly TerrainGrid _terrain;
    private readonly ResourceState _resources;
    private readonly WaterPublication _water;
    private readonly TerraformingParameters _parameters;
    private readonly PublishedStockpileWater _depths;
    private readonly ExcavatedMaterials _materials;
    private readonly StockpilePlacement _placement;
    private readonly StockpileSurplus _surplus;
    private readonly ClearingOfStores _clearing;
    private readonly WorkOrderValidation _validation;
    private readonly EarthReservations _reservations;
    private readonly ClosingBatters _batters;
    private readonly StockpileSheetRequests _sheetRequests;

    private SessionTerraforming(
        SessionBase game, SessionWorldStates states, WaterPublication water, IRoadFootprintReader roads)
    {
        var ports = game.Request.Ports;
        (_game, _terrain, _resources, _water) = (game, states.Terrain, states.Resources, water);
        _parameters = game.Table<TerraformingParameters>().Get(0);
        _depths = new PublishedStockpileWater(water);

        var substrates = SubstratesOf(game, _terrain);
        Orders = EmptyOrders();
        Stockpiles = EmptyStockpiles();

        // Those of generation, also in a load: the save only brings what is left of each.
        Outcrops = new LiveOutcrops(game.Request.Terrain.Outcrops);

        FootbridgeObstacles = new FootbridgeStockpileObstacles(ports.StockpileObstacles, _terrain.Shape);
        _placement = new StockpilePlacement(_terrain, FootbridgeObstacles, Orders, Stockpiles);
        _materials = MaterialsOf(substrates);
        _surplus = SurplusBeside(roads);
        _clearing = new ClearingOfStores(
            Stockpiles, _placement, new StoredReservationCarrier(_resources), AbsentStoragePort.Instance);
        _validation = new WorkOrderValidation(_terrain, substrates, _parameters, Orders, _surplus, _clearing);
        _reservations = new EarthReservations(Stockpiles, _placement, _materials, _parameters);
        _batters = BattersBeside(substrates, roads);
        RoadWorkOrders = new RoadWorkOrders(_validation, Orders, CancelHandler());
        _sheetRequests = new StockpileSheetRequests(
            Stockpiles, _terrain.Shape, water, game.Calendar, game.Request.DeferredDelaySteps);

        // The storages are empty until their owner exists: the port that answers for them is still the absent one.
        Publisher = new EarthworksPublisher(Orders, Stockpiles, () => []);
    }

    public WorkOrders Orders { get; }

    public Stockpiles Stockpiles { get; }

    public LiveOutcrops Outcrops { get; }

    /// <summary>What no stockpile is placed on; whoever mounts the roads gives it their footbridges.</summary>
    public FootbridgeStockpileObstacles FootbridgeObstacles { get; }

    /// <summary>For whoever mounts the roads, which order their earthworks through it.</summary>
    public IRoadWorkOrders RoadWorkOrders { get; }

    /// <summary>The orders, walls and stockpiles for whoever reads them. Nothing here is hashed or saved.</summary>
    public IStatePublisher Publisher { get; }

    /// <summary>What goes into the hash and the save.</summary>
    public IReadOnlyList<ISavableState> States => [Orders, Stockpiles, Outcrops, _sheetRequests];

    public static SessionTerraforming Mount(
        SessionBase game, SessionWorldStates states, WaterPublication water, IRoadFootprintReader roads) =>
        new(game, states, water, roads);

    public static void Register(CommandTypeRegistry types, LotVariantCodec variants)
    {
        ConfirmWorkOrder.Register(types);
        ApplySegment.Register(types);
        CancelWorkOrder.Register(types);
        ReserveEarth.Register(types);
        ReleaseEndedOrder.Register(types);
        ReleaseStalledEarth.Register(types);
        DemolishWall.Register(types);
        StockpileCommands.Register(types, variants);
    }

    public static void AddCodecs(CommandCodecs codecs, LotVariantCodec variants, IReadOnlyList<string> substrateIds)
    {
        ConfirmWorkOrderCodec.AddTo(codecs);
        ApplySegmentCodec.AddTo(codecs, substrateIds);
        CancelWorkOrderCodec.AddTo(codecs);
        ReserveEarthCodec.AddTo(codecs);
        ReleaseEndedOrderCodec.AddTo(codecs);
        ReleaseStalledEarthCodec.AddTo(codecs);
        DemolishWallCodec.AddTo(codecs);
        StockpileCodecs.AddTo(codecs, variants);
    }

    public void Handle(CommandQueue queue)
    {
        var storage = new StorageSites(_resources);
        var editor = new TerrainEditor(_terrain);
        queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
        queue.RegisterHandler(new ApplySegmentHandler(
            _terrain, editor, Orders, _surplus, storage, _parameters, _clearing, Outcrops, _materials.Substrates));
        queue.RegisterHandler(CancelHandler());
        queue.RegisterHandler(new ReserveEarthHandler(_terrain, Orders, _reservations, storage));
        queue.RegisterHandler(new ReleaseEndedOrderHandler(Orders, storage, _materials, _parameters));
        queue.RegisterHandler(new ReleaseStalledEarthHandler(Orders, storage, _materials, _parameters));
        queue.RegisterHandler(new DemolishWallHandler(new WallDemolition(_validation), Orders));

        var stockpiles = new StockpileHandler(
            Stockpiles, _placement, storage, editor, _depths, _game.Request.Ports.StockpileHaulage);
        queue.RegisterHandler<PlaceStockpileCommand>(stockpiles);
        queue.RegisterHandler<PrepareStockpileCommand>(stockpiles);
        queue.RegisterHandler<StockpileReceiveCommand>(stockpiles);
        queue.RegisterHandler<EmptyStockpileCommand>(stockpiles);
        queue.RegisterHandler<RetireStockpileCommand>(stockpiles);
    }

    public IReadOnlyList<IStepProcess> Processes(CommandQueue queue)
    {
        var commands = queue.SinkForSystem(Emitter);
        return
        [
            new ValidationModeExecutor(Orders, commands, FillSubstrate(), hasSoil: false),
            new UnderwaterProcess(Orders, _terrain, Stockpiles, _depths, _parameters, commands),
            _sheetRequests,
        ];
    }

    private WorkOrders EmptyOrders() =>
        new(new WorkOrderSaveContent(
            _game.Table<ResourceDefinition>(),
            _terrain.SubstrateIds,
            [.. _parameters.WallMaterials.Select(wall => wall.ResourceId)]));

    private Stockpiles EmptyStockpiles() =>
        new(_resources.Sites, _terrain, _parameters, _parameters.UnderwaterMinDepthM);

    private ExcavatedMaterials MaterialsOf(Substrate[] substrates)
    {
        var resources = _game.Table<ResourceDefinition>();

        return new(
            resources, substrates, _terrain.SubstrateIds, _game.Request.Ports.ExcavatedSoilFor(resources));
    }

    private StockpileSurplus SurplusBeside(IRoadFootprintReader roads) =>
        new(
            Stockpiles,
            _placement,
            _materials,
            new SurplusGround(
                new GridNearestFreeCell(_terrain.Shape),
                new AutomaticStockpileGround(roads, Stockpiles),
                _depths,
                Stockpiles.Millimetres(_game.Table<HydrologyParameters>().Get(0).Surface.VisibleMinDepthM)));

    private ClosingBatters BattersBeside(Substrate[] substrates, IRoadFootprintReader roads) =>
        new(
            _terrain,
            substrates,
            _parameters,
            new ClosingSurroundings(
                _terrain, roads, _game.Request.Ports.StockpileObstacles, Orders, Stockpiles, _depths, _parameters));

    private CancelWorkOrderHandler CancelHandler() =>
        new(Orders, new StorageSites(_resources), _reservations, _batters, _clearing);

    /// <summary>In the order of the substrate bytes of the terrain.</summary>
    internal static Substrate[] SubstratesOf(SessionBase game, TerrainGrid terrain)
    {
        var table = game.Table<Substrate>();
        return [.. terrain.SubstrateIds.Select(id => table.Get(table.IdOf(id)))];
    }

    // [PREGUNTA: aplicada la recomendada — the validation mode fills with the first substrate of the map that is
    // not rock, without soil]
    private byte FillSubstrate()
    {
        for (var index = 0; index < _materials.Substrates.Count; index++)
        {
            if (_materials.Substrates[index].Type != SubstrateType.Rock)
            {
                return (byte)index;
            }
        }

        throw new InvalidOperationException("The map has no substrate to fill with: all of them are rock.");
    }
}
