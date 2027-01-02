using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>A mounted game whose commands are applied at once, between two of its steps.</summary>
internal sealed class CutUnfinishedRoadGame
{
    public const int Side = 32;

    public const int Width = 4_000;

    private readonly Func<int, int, int> _lift;
    private readonly GameSession _session;
    private readonly CommandQueue _queue;
    private readonly MoveNodeHandler _move;
    private long _sent;

    public CutUnfinishedRoadGame(Func<int, int, int> lift)
        : this(lift, GameSession.Build(SessionFixture.RequestOverRelief(lift)))
    {
    }

    private CutUnfinishedRoadGame(Func<int, int, int> lift, GameSession session)
    {
        (_lift, _session) = (lift, session);
        var types = new CommandTypeRegistry();
        BuildRoads.Register(types);
        EditRoads.Register(types);
        CancelRoads.Register(types);
        _queue = new CommandQueue(types, new EmitterTable([], []));
        _queue.RegisterHandler(new BuildRoadHandler(Network, Port, session.Terrain, Rules));
        _move = new MoveNodeHandler(Network, Port, session.Terrain, Rules);
        _queue.RegisterHandler(_move);
        _queue.RegisterHandler(new DeleteSegmentHandler(Network, Port, session.Terrain, Rules));
        _queue.RegisterHandler(new DeleteSegmentsHandler(Network, Port, session.Terrain, Rules));
        _queue.RegisterHandler(new DismantleRoadHandler(Network, Port, session.Terrain, Rules));
        _queue.RegisterHandler(new CancelRoadHandler(Network, Port, session.Terrain, Rules));
    }

    public RoadNetwork Network => _session.Roads.Network;

    public WorkOrders Orders => _session.Terraforming.Orders;

    public IEnumerable<RoadSection> Live => Network.SectionIds.Select(Network.Section)
        .Where(section => !RoadSectionTransitions.IsFinal(section.Condition.State));

    private IRoadWorkOrders Port => _session.Terraforming.RoadWorkOrders;

    private RoadPlanRules Rules => _session.Roads.Rules;

    public static Mm2 CentreOf(CellIndex cell) => new(
        (cell.Value % Side * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2),
        (cell.Value / Side * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));

    public static RoadPlan Along(Mm2 start, Mm2 end, int width = Width) =>
        new([new RoadPlanSection(new Stroke([new(start), new(end)], [default(Primitive)]), width)]);

    public static RoadPlan Graded(Mm2 start, Mm2 end, int height, int width = Width) =>
        Sloped(start, end, height, height, width);

    public static RoadPlan Sloped(Mm2 start, Mm2 end, int from, int to, int width = Width) =>
        new([new RoadPlanSection(
            new Stroke([new(start, default, from), new(end, default, to)], [default(Primitive)]), width,
            ProfileMode: RoadProfileMode.FixedGrade)]);

    /// <summary>The only section of a road built where nothing was.</summary>
    public RoadSectionId Lay(RoadPlan plan)
    {
        var outcome = MustBuild(plan);

        return Assert.Single(Network.SectionsOf(new RoadId(outcome.ResultValue)).ToArray());
    }

    public CommandOutcome MustBuild(RoadPlan plan)
    {
        var reasons = Preview(plan).Parts.SelectMany(part => part.Reasons)
            .Select(reason => $"{reason.Code}({string.Join(",", reason.Parameters)})");
        var outcome = Build(plan);
        Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id} {string.Join(" ", reasons)}");

        return outcome;
    }

    public PlanEvaluation Preview(RoadPlan plan) => Preview(plan, new RoadStateReaders(Network, _session.Terrain, Port));

    public PlanEvaluation PreviewOverACapture(RoadPlan plan) => Preview(plan, _session.RoadPlanning.ReadersOf(Capture()));

    public CommandOutcome Build(RoadPlan plan) => Send(plan, Preview(plan).Fingerprint());

    public CommandOutcome Send(RoadPlan plan, PlanFingerprint seen) =>
        Send(BuildRoads.CommandOf(plan, [.. plan.Sections.Select(_ => RoadPlanMode.Straight)], seen));

    public CommandOutcome Delete(RoadSectionId section) => Send(new DeleteSegmentCommand(section));

    /// <summary>All at once, or none, by ascending id.</summary>
    public CommandOutcome Delete(params RoadSectionId[] sections) => Send(new DeleteSegmentsCommand([.. sections]));

    public CommandOutcome Cancel(RoadId road) => Send(new CancelRoadCommand(road));

    public CommandOutcome Dismantle(RoadId road) => Send(new DismantleRoadCommand(road));

    public PlanEvaluation PreviewMove(RoadNodeId node, Mm2 to) => _move.Preview(node, to);

    public CommandOutcome Move(RoadNodeId node, Mm2 to) =>
        Send(new MoveNodeCommand(node, to, _move.Preview(node, to).Fingerprint()));

    public void AssertRejected(RoadPlan plan, ReasonCode reason, RoadSectionId unfinished)
    {
        var before = Hash();

        var evaluation = Preview(plan);
        var outcome = Build(plan);

        Assert.Contains(
            evaluation.Parts.SelectMany(part => part.Reasons),
            cause => cause.Code == RoadPlanReasons.UnfinishedRoad && cause.Parameters[0] == unfinished.Value);
        Assert.False(outcome.Applied);
        Assert.Equal(reason, outcome.Reason);
        Assert.Equal(before, Hash());
    }

    public RoadSectionSurface Surface(RoadPlan plan) => Assert.Single(
        new RoadPlanEvaluator(Rules).SurfacesOf(plan, new RoadStateReaders(Network, _session.Terrain, Port)));

    public RoadSectionState StateOf(RoadSectionId id) => Network.Section(id).Condition.State;

    /// <summary>What is left of the road of a split section, by ascending id.</summary>
    public List<RoadSection> PartsOf(RoadSectionId split) =>
        [.. Live.Where(section => section.Road == Network.Section(split).Road)];

    /// <summary>The level the orders of the live sections of a road leave each cell they change at, by ascending cell.
    /// Where two of them change the same one, the later order prevails.</summary>
    public TargetCell[] LevelsOf(RoadId road) =>
    [
        .. OrdersOf(road).SelectMany(order => TargetsOf([order]))
            .GroupBy(target => target.Cell)
            .Select(cell => cell.Last())
            .OrderBy(target => target.Cell.Value),
    ];

    /// <summary>The orders of the live sections of a road, by ascending id.</summary>
    public IEnumerable<WorkOrderId> OrdersOf(RoadId road) => Live.Where(section => section.Road == road)
        .Select(section => Network.WorkOrderOf(section.Id)).OfType<WorkOrderId>().OrderBy(order => order.Value);

    /// <summary>The node of the live sections at that position.</summary>
    public RoadNodeId NodeAt(Mm2 position) => Live.SelectMany(section => new[] { section.Start, section.End })
        .First(node => Network.Node(node).Position == position);

    public int HeightAtStart(RoadSectionId id) => Network.Node(Network.Section(id).Start).HeightTenthMm;

    public int HeightAtEnd(RoadSectionId id) => Network.Node(Network.Section(id).End).HeightTenthMm;

    public int LevelOf(CellIndex cell) => _session.Terrain.Surface(cell).Units;

    public WorkOrderState OrderStateOf(WorkOrderId order)
    {
        Assert.True(Orders.TryGetState(order, out var state));
        return state;
    }

    public Segment[] SegmentsOf(WorkOrderId order) => [.. Orders.Segments.Of(order).ToArray().Select(id =>
    {
        Assert.True(Orders.Segments.TryGet(id, out var segment));
        return segment;
    })];

    public TargetCell[] TargetsOf(IEnumerable<WorkOrderId> orders) => [.. orders.SelectMany(order =>
    {
        Assert.True(Port.TryGetFootprint(order, out var footprint));
        return footprint.TargetLevels.ToArray();
    }).OrderBy(target => target.Cell.Value)];

    public void Run(int steps) => SessionFixture.Run(_session, steps);

    public ulong Hash() => _session.World.ComputeHash().Total;

    public CutUnfinishedRoadGame SavedAndLoaded()
    {
        var load = SessionLoad.Load(
            new MemoryStream(SessionContinuityTests.SaveFile(_session)),
            _ => SessionFixture.RequestOverRelief(_lift),
            new ContentAliasTable([]));
        Assert.True(load.Result.Status == LoadStatus.Loaded, $"{load.Result}");

        return new(_lift, load.Session!);
    }

    private PlanEvaluation Preview(RoadPlan plan, IWorldReaders readers)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, readers, evaluation);

        return evaluation;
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

    private WorldCapture Capture() => CaptureOf(_session);

    // The whole map with what the last step published of the roads and the orders.
    internal static WorldCapture CaptureOf(GameSession session)
    {
        PublishedRoadNetwork? roads = null;
        PublishedEarthworks? earthworks = null;
        while (session.View.TryTakeNext(out var publication))
        {
            roads = Last(publication.Shared<PublishedRoadNetwork>(), roads);
            earthworks = Last(publication.Shared<PublishedEarthworks>(), earthworks);
            session.View.Release(publication);
        }

        Assert.NotNull(roads);
        Assert.NotNull(earthworks);
        var shape = session.Terrain.Shape;
        var chunks = Enumerable.Range(0, shape.ChunkCount).Select(chunk => ChunkOf(session.Terrain, new(chunk)));

        return new(1, shape, [.. chunks], new CapturedObjects(roads, earthworks));
    }

    private static T? Last<T>(ReadOnlySpan<T> published, T? before)
        where T : class => published.Length == 0 ? before : published[^1];

    private static CapturedChunk ChunkOf(TerrainGrid terrain, TerrainChunk chunk)
    {
        var (shape, side) = (terrain.Shape, terrain.Shape.ChunkSideCells);
        var first = (chunk.Value / shape.ChunksX * side * shape.WidthCells) + (chunk.Value % shape.ChunksX * side);
        CellIndex[] cells = [.. Enumerable.Range(0, ChunkDeltaSet.ValuesPerChunk)
            .Select(slot => new CellIndex(first + (slot / side * shape.WidthCells) + (slot % side)))];

        return new CapturedChunk(
            chunk,
            new ChunkGroundLayers(
                [.. cells.Select(cell => terrain.Surface(cell).Units)],
                [.. cells.Select(cell => (byte)terrain.Occupancy(cell))],
                [.. cells.Select(cell => terrain.IsColumnLocked(cell) ? (byte)1 : (byte)0)]),
            new ChunkColumnLayers(
                [.. cells.Select(cell => terrain.Column(cell).TopLayerSubstrate)],
                [.. cells.Select(cell => terrain.Column(cell).TopLayerThickness)],
                [.. cells.Select(cell => terrain.Column(cell).BottomSubstrate)],
                [.. cells.Select(cell => terrain.Column(cell).BottomTop.Units)],
                new ushort[cells.Length],
                []));
    }
}
