using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>A network of roads and the handlers that edit it, over orders that only remember their state.</summary>
internal sealed class EditRoadGame
{
    public const int Width = 4_000;
    public const int Ground = 200 * Elevation.UnitsPerMetre;

    public const int FootbridgeType = 1;

    private const int Side = 128;

    private readonly TerrainGrid _terrain;
    private readonly CommandQueue _queue;
    private readonly MoveNodeHandler _move;
    private long _sent;

    public EditRoadGame(Func<int, int, int>? heightAt = null)
    {
        _terrain = Terrain(heightAt ?? ((_, _) => 0));
        var data = RoadRulesOfData.Rules;
        var rules = new RoadPlanRules(
            data.MaxRoadWidthMm, data.JunctionShape, data.JunctionLimits, data.Elevation, data.Types,
            data.SurfaceWorkPerM2)
        {
            Footbridge = new(FootbridgeType, 8_000, 3_000, 2_000, default!),
        };

        var types = new CommandTypeRegistry();
        EditRoads.Register(types);
        CancelRoads.Register(types);
        _queue = new CommandQueue(types, new EmitterTable([], []));
        _move = new MoveNodeHandler(Network, Orders, _terrain, rules);
        _queue.RegisterHandler(_move);
        _queue.RegisterHandler(new SplitSectionHandler(Network, _terrain, rules));
        _queue.RegisterHandler(new DeleteSegmentHandler(Network, Orders, _terrain, rules));
        _queue.RegisterHandler(new DeleteSegmentsHandler(Network, Orders, _terrain, rules));
        _queue.RegisterHandler(new DismantleRoadHandler(Network, Orders, _terrain, rules));
        _queue.RegisterHandler(new CancelRoadHandler(Network, Orders, _terrain, rules));
    }

    public RoadNetwork Network { get; } = new(4, 4, 64_000);

    public FakeRoadOrders Orders { get; } = new();

    public PlanEvaluation Preview(RoadPlan plan)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules)
            .Evaluate(plan, new RoadStateReaders(Network, _terrain, Orders), evaluation);
        return evaluation;
    }

    public static RoadSectionDraft Draft(
        EditRoadGame game, RoadId road, RoadNodeId start, RoadNodeId end,
        RoadProfileMode profile = RoadProfileMode.FollowTerrain, int typeId = 0)
    {
        var (from, to) = (game.Network.Node(start), game.Network.Node(end));
        var isFixed = profile == RoadProfileMode.FixedGrade;
        var stroke = new Stroke(
            [
                new(from.Position, default, isFixed ? from.HeightTenthMm : null),
                new(to.Position, default, isFixed ? to.HeightTenthMm : null),
            ],
            [default(Primitive)]);

        return new(road, start, end, typeId, Width, RoadPlanMode.Straight, profile, stroke);
    }

    public RoadNodeId Node(Mm2 position, int heightTenthMm = Ground) => Network.AddNode(position, heightTenthMm);

    public RoadSectionId Built(
        RoadNodeId start, RoadNodeId end, RoadProfileMode profile = RoadProfileMode.FollowTerrain, int typeId = 0)
    {
        var id = Network.AddSection(Draft(this, Network.AddRoad(), start, end, profile, typeId));
        Network.Transition(id, RoadSectionState.UnderConstruction);
        Network.Transition(id, RoadSectionState.Built);
        return id;
    }

    // A built section straight between each two points, on a road of its own.
    public RoadSectionId Laid(
        Mm2[] points, RoadProfileMode profile = RoadProfileMode.FollowTerrain, int endHeight = Ground)
    {
        int? HeightOf(int i) =>
            profile != RoadProfileMode.FixedGrade ? null : i == 0 ? Ground : i == points.Length - 1 ? endHeight : null;
        var stroke = new Stroke(
            [.. points.Select((point, i) => new StrokePoint(point, default, HeightOf(i)))],
            new Primitive[points.Length - 1]);
        var id = Network.AddSection(new(
            Network.AddRoad(), Node(points[0]), Node(points[^1], endHeight), 0, Width, RoadPlanMode.Straight,
            profile, stroke));
        Network.Transition(id, RoadSectionState.UnderConstruction);
        Network.Transition(id, RoadSectionState.Built);
        return id;
    }

    public RoadSectionId UnderConstruction(
        RoadNodeId start, RoadNodeId end, out WorkOrderId order, RoadId? road = null)
    {
        var id = Network.AddSection(Draft(this, road ?? Network.AddRoad(), start, end));
        order = Begin(id);
        return id;
    }

    public WorkOrderId Begin(RoadSectionId id)
    {
        Network.Transition(id, RoadSectionState.UnderConstruction);
        var order = Orders.Add(WorkOrderState.Started);
        Network.RememberWorkOrder(id, order);
        return order;
    }

    public RoadSectionState StateOf(RoadSectionId id) => Network.Section(id).Condition.State;

    // What a player does: look at the edit and confirm what was seen.
    public CommandOutcome Move(RoadNodeId node, Mm2 to) =>
        Send(new MoveNodeCommand(node, to, _move.Preview(node, to).Fingerprint()));

    public CommandOutcome Send<T>(T command)
        where T : struct, ICommand<RoadNetwork>
    {
        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
        _queue.Enqueue(ticket, command);
        _queue.ApplyPending(_sent);

        Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
        return outcome;
    }

    // What the network says of one section and of its nodes.
    public ulong HashOf(RoadSectionId id)
    {
        var writer = new CanonicalWriter();
        var section = Network.Section(id);
        writer.Write(section.Road.Value);
        writer.Write(section.WidthMm);
        writer.Write((byte)section.Condition.State);
        foreach (var node in new[] { section.Start, section.End })
        {
            writer.Write(node.Value);
            writer.Write(Network.Node(node).Position.X);
            writer.Write(Network.Node(node).Position.Z);
            writer.Write(Network.Node(node).HeightTenthMm);
        }

        foreach (var vertex in Network.Axis(id).Span)
        {
            writer.Write(vertex.X);
            writer.Write(vertex.Z);
        }

        writer.Write(Network.WorkOrderOf(id)?.Value ?? 0);
        return writer.ComputeHash();
    }

    public ulong StateHash()
    {
        var writer = new CanonicalWriter();
        Network.WriteState(writer, new RoadTypes());
        foreach (var (order, state) in Orders.States)
        {
            writer.Write(order);
            writer.Write((byte)state);
        }

        return writer.ComputeHash();
    }

    private static TerrainGrid Terrain(Func<int, int, int> heightAt)
    {
        const int CellMm = 2_000;
        var shape = new GridShape(Side, Side, chunkSideCells: 32);
        var surface = Enumerable.Range(0, shape.CellCount)
            .Select(cell => Ground + heightAt(
                (cell % Side * CellMm) + (CellMm / 2), (cell / Side * CellMm) + (CellMm / 2)))
            .ToArray();

        return new TerrainGrid(new InitialTerrain
        {
            Shape = shape,
            SubstrateIds = ["silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[shape.CellCount],
            BottomSubstrate = new byte[shape.CellCount],
            BottomTop = surface.Select(level => level - (10 * Elevation.UnitsPerMetre)).ToArray(),
            Occupancy = new byte[shape.CellCount],
        });
    }

    private sealed class RoadTypes : IContentTable<int>
    {
        public int Count => 2;

        public bool Contains(int id) => id is 0 or 1;

        public int IdOf(string textId) => 0;

        public int Get(int id) => id;

        public string TextIdOf(int id) => id == 0 ? "dirt_road" : "footbridge";

        public string OriginOf(int id) => "base";
    }
}

/// <summary>Orders with a state and nothing else: every one can be built and replaced.</summary>
internal sealed class FakeRoadOrders : IRoadWorkOrders
{
    public Dictionary<long, WorkOrderState> States { get; } = [];

    public List<long> Cancelled { get; } = [];

    public List<(RoadGroupId Group, WorkOrderId Order)> Created { get; } = [];

    public WorkOrderId Add(WorkOrderState state)
    {
        var order = new WorkOrderId(States.Count + 1);
        States[order.Value] = state;
        return order;
    }

    public WorkOrderEvaluation Evaluate(
        RoadGroupId group,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default) =>
        new(ReasonCode.None, [], [new SegmentDefinition(SegmentTask.Cut, new Duration(1_000))], []);

    public WorkOrderId Create(
        RoadGroupId group,
        ImmutableArray<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default)
    {
        var order = Add(WorkOrderState.ConfirmedNotStarted);
        Created.Add((group, order));
        return order;
    }

    public bool TryGetState(WorkOrderId order, out WorkOrderState state) =>
        States.TryGetValue(order.Value, out state);

    public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
        throw new NotSupportedException();

    public bool CanCancel(WorkOrderId order) =>
        States.TryGetValue(order.Value, out var state)
        && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;

    public void Cancel(WorkOrderId order)
    {
        Cancelled.Add(order.Value);
        States[order.Value] = WorkOrderState.Cancelled;
    }

    public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip) =>
        throw new NotSupportedException();

    public ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests) =>
        ReasonCode.None;
}
