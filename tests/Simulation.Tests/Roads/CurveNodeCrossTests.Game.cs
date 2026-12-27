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
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>
/// A network that builds, moves and deletes through its commands, on a map of 256 m (story 078). Every work order is
/// accepted unless another port is given; the ground is flat unless a height is given.
/// </summary>
internal sealed class CurveNodeGame
{
    private const int Side = 128;
    private const int CellMm = 2_000;
    private const int ChunksPerSide = 4;
    private const int ChunkSideMm = 64_000;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 200 * Metre;

    private static readonly RoadTypes Types = new();

    private readonly TerrainGrid _terrain;
    private readonly Func<int, int, int> _heightAt;
    private readonly IRoadRulesReader _rules;
    private readonly CommandQueue _queue;
    private readonly MoveNodeHandler _move;
    private long _sent;

    /// <param name="heightAt">Metres times <see cref="Elevation.UnitsPerMetre"/> over the ground, by x and z in mm.</param>
    /// <param name="ordersOn">The port of the work orders, made on the ground of the game.</param>
    public CurveNodeGame(
        Func<int, int, int>? heightAt = null,
        IRoadRulesReader? rules = null,
        Func<TerrainGrid, IRoadWorkOrders>? ordersOn = null)
        : this(
            RoadNetwork.Create(ChunksPerSide, ChunksPerSide, ChunkSideMm, Types, rules ?? RoadRulesOfData.Rules), heightAt, rules, ordersOn)
    {
    }

    private CurveNodeGame(
        RoadNetwork network,
        Func<int, int, int>? heightAt,
        IRoadRulesReader? rules,
        Func<TerrainGrid, IRoadWorkOrders>? ordersOn)
    {
        Network = network;
        _heightAt = heightAt ?? ((_, _) => 0);
        _terrain = Terrain(_heightAt);
        Orders = ordersOn?.Invoke(_terrain) ?? new AcceptingOrders();
        _rules = rules ?? RoadRulesOfData.Rules;
        var types = new CommandTypeRegistry();
        BuildRoads.Register(types);
        EditRoads.Register(types);
        _queue = new CommandQueue(types, new EmitterTable([], []));
        _queue.RegisterHandler(new BuildRoadHandler(Network, Orders, _terrain, _rules));
        _move = new MoveNodeHandler(Network, Orders, _terrain, _rules);
        _queue.RegisterHandler(_move);
        _queue.RegisterHandler(new DeleteSegmentHandler(Network, Orders, _terrain, _rules));
    }

    public RoadNetwork Network { get; }

    public IRoadWorkOrders Orders { get; }

    public IEnumerable<RoadSection> Live => Network.SectionIds.Select(Network.Section)
        .Where(section => !RoadSectionTransitions.IsFinal(section.Condition.State)
            && section.Condition.State is not (RoadSectionState.BeingReplaced or RoadSectionState.Dismantling));

    /// <summary>The positions of the nodes of the live sections, each once, in (x, z) order.</summary>
    public Mm2[] Nodes => [.. Live.SelectMany(section => new[] { section.Start, section.End }).Distinct()
        .Select(node => Network.Node(node).Position).OrderBy(position => (position.X, position.Z))];

    public int BranchesAt(Mm2 position) =>
        Live.Count(section => Network.Node(section.Start).Position == position || Network.Node(section.End).Position == position);

    public RoadNodeId NodeAt(Mm2 position) => Live.SelectMany(section => new[] { section.Start, section.End })
        .First(node => Network.Node(node).Position == position);

    public PlanEvaluation Preview(RoadPlan plan) => Preview(plan, Network);

    /// <summary>The checks the evaluator makes of a plan on this network, to count what they cost.</summary>
    public RoadPlanChecks Checks(RoadPlan plan) => new(plan, new RoadStateReaders(Network, _terrain, Orders), _rules);

    /// <summary>What a player does: look at the plan and confirm what was seen.</summary>
    public CommandOutcome Build(RoadPlan plan)
    {
        var modes = plan.Sections.Select(_ => RoadPlanMode.Straight).ToImmutableArray();

        return Send(BuildRoads.CommandOf(plan, modes, Preview(plan).Fingerprint()));
    }

    /// <summary>A plan evaluated over the network as another reader gives it, on the same ground.</summary>
    public PlanEvaluation Preview(RoadPlan plan, IRoadNetworkReader roads)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(_rules).Evaluate(plan, new RoadStateReaders(roads, _terrain, Orders), evaluation);

        return evaluation;
    }

    /// <summary>Plans confirmed in pause, each with what the player saw of it: all of them applied in one step.</summary>
    public CommandOutcome[] ConfirmInOneStep(params (RoadPlan Plan, PlanFingerprint Seen)[] confirmed)
    {
        var tickets = confirmed.Select(_ => new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent)).ToArray();
        for (var i = 0; i < tickets.Length; i++)
        {
            var modes = confirmed[i].Plan.Sections.Select(_ => RoadPlanMode.Straight).ToImmutableArray();
            _queue.Enqueue(tickets[i], BuildRoads.CommandOf(confirmed[i].Plan, modes, confirmed[i].Seen));
        }

        _queue.ApplyPending(_sent);

        return [.. tickets.Select(ticket => _queue.Outcomes.TryGet(ticket, out var outcome)
            ? outcome
            : throw new InvalidOperationException("A confirmed plan had no outcome."))];
    }

    public PlanEvaluation PreviewMove(RoadNodeId node, Mm2 to) => _move.Preview(node, to);

    public CommandOutcome Move(RoadNodeId node, Mm2 to) => Move(node, to, _move.Preview(node, to).Fingerprint());

    /// <summary>A move confirmed with what the player saw of it before.</summary>
    public CommandOutcome Move(RoadNodeId node, Mm2 to, PlanFingerprint seen) => Send(new MoveNodeCommand(node, to, seen));

    public CommandOutcome Delete(RoadSectionId section) => Send(new DeleteSegmentCommand(section));

    /// <summary>Every section whose works have not started, finished: the port of these tests cannot split an order.</summary>
    public void FinishAll()
    {
        foreach (var id in Network.SectionIds.Where(id => Network.Section(id).Condition.State == RoadSectionState.ConfirmedNotStarted).ToList())
        {
            Network.Transition(id, RoadSectionState.UnderConstruction);
            Network.Transition(id, RoadSectionState.Built);
        }
    }

    public RoadPieces Pieces() => RoadPlanPieces.OfNetwork(Network, [.. Live.Select(section => section.Id)], _rules);

    public ulong PiecesHash() => RoadPieces.CanonicalHash(_rules.JunctionShape.ToleranceMm, [Pieces()]);

    public ulong StateHash()
    {
        var writer = new CanonicalWriter();
        Network.WriteState(writer);

        return writer.ComputeHash();
    }

    /// <summary>The network saved and loaded into a new game on the same ground (CU-19).</summary>
    public CurveNodeGame SavedAndLoaded()
    {
        var loaded = RoadNetwork.Create(ChunksPerSide, ChunksPerSide, ChunkSideMm, Types, _rules);
        LoadInto(loaded);

        return new(loaded, _heightAt, _rules, ordersOn: null);
    }

    /// <summary>The network saved and loaded over another one, which may have roads of its own.</summary>
    public void LoadInto(RoadNetwork other)
    {
        var writer = new CanonicalWriter();
        ((ISavableState)Network).ExportState(writer);
        var context = new TypesLoadContext(Types);
        ((ISavableState)other).ImportState(new CanonicalReader(writer.WrittenBytes.ToArray()), 1, context);
        ((ISavableState)other).RebuildDerived(context);
    }

    private CommandOutcome Send<T>(T command)
        where T : struct, ICommand<RoadNetwork>
    {
        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
        _queue.Enqueue(ticket, command);
        _queue.ApplyPending(_sent);

        Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));

        return outcome;
    }

    private static TerrainGrid Terrain(Func<int, int, int> heightAt)
    {
        var shape = new GridShape(Side, Side, chunkSideCells: 32);
        var surface = Enumerable.Range(0, shape.CellCount)
            .Select(cell => Ground + heightAt((cell % Side * CellMm) + (CellMm / 2), (cell / Side * CellMm) + (CellMm / 2)))
            .ToArray();

        return new TerrainGrid(new InitialTerrain
        {
            Shape = shape,
            SubstrateIds = ["silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[shape.CellCount],
            BottomSubstrate = new byte[shape.CellCount],
            BottomTop = surface.Select(level => level - (10 * Metre)).ToArray(),
            Occupancy = new byte[shape.CellCount],
        });
    }

    /// <summary>Accepts every order, which starts confirmed and can be cancelled.</summary>
    internal sealed class AcceptingOrders : IRoadWorkOrders
    {
        private readonly Dictionary<long, WorkOrderState> _states = [];

        /// <summary>The work of the earthworks of every piece, without preparing stockpiles.</summary>
        public Duration Earthworks { get; set; } = new(1_000);

        /// <summary>The preparing of the stockpiles forecast, part of the work of every piece.</summary>
        public Duration StockpilePreparation { get; set; }

        public WorkOrderEvaluation Evaluate(
            RoadGroupId group,
            ReadOnlySpan<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) =>
            new(ReasonCode.None, [], [new SegmentDefinition(SegmentTask.Cut, Earthworks + StockpilePreparation)], [])
            {
                StockpilePreparation = StockpilePreparation,
            };

        public WorkOrderId Create(
            RoadGroupId group,
            ImmutableArray<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default)
        {
            var order = new WorkOrderId(_states.Count + 1);
            _states[order.Value] = WorkOrderState.ConfirmedNotStarted;

            return order;
        }

        public bool TryGetState(WorkOrderId order, out WorkOrderState state) => _states.TryGetValue(order.Value, out state);

        public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
            throw new NotSupportedException();

        public bool CanCancel(WorkOrderId order) =>
            _states.TryGetValue(order.Value, out var state) && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;

        public void Cancel(WorkOrderId order) => _states[order.Value] = WorkOrderState.Cancelled;

        public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip) =>
            throw new NotSupportedException();

        public ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests) =>
            ReasonCode.None;
    }

    private sealed class RoadTypes : IContentTable<int>
    {
        public int Count => 2;

        public bool Contains(int id) => id is 0 or 1;

        public int IdOf(string textId) => textId == "footbridge" ? 1 : 0;

        public int Get(int id) => id;

        public string TextIdOf(int id) => id == 0 ? "dirt_road" : "footbridge";

        public string OriginOf(int id) => "base";
    }

    private sealed class TypesLoadContext(RoadTypes types) : ILoadContext
    {
        public ContentIdResolver Resolver { get; } = ResolverOf(types);

        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            Resolver.Resolve("roads.network", table, savedTextIds);

        private static ContentIdResolver ResolverOf(RoadTypes types)
        {
            var resolver = new ContentIdResolver(new ContentAliasTable([]));
            resolver.Register("road_types", types);

            return resolver;
        }
    }
}
