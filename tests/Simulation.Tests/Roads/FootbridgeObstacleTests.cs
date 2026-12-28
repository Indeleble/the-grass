using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 029d-2: stockpiles and buildings are obstacles of a footbridge, in the command and in the preview.
public sealed class FootbridgeObstacleTests
{
    private const int Z = 101_000;
    private const int Ground = 1_000_000;
    private const int Side = 128;

    private static readonly GridShape Shape = new(Side, Side, 16);
    private static readonly RoadPlanRules Rules = FootbridgeCrossingTests.FootbridgeRulesOfData();
    private static readonly ITerrainReader Flat = TestTerrain.Of((_, _) => Ground);
    private static readonly CellIndex Under = new((50 * Side) + 32);
    private static readonly CellIndex Free = new((54 * Side) + 32);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Obstacles_AnswerStockpileOnItsCellAndNothingOnAFreeOne(bool isPublished)
    {
        var stockpiles = StockpileOn(Under);
        var reader = isPublished ? RoadObstacles.Over(Published(Under)) : RoadObstacles.Over(stockpiles);

        Assert.Equal(DeckObstacle.Stockpile, reader.At(Under));
        Assert.Equal(DeckObstacle.None, reader.At(Free));
    }

    // CA-62c.
    [Theory]
    [InlineData(20_000, true)]
    [InlineData(60_000, true)]
    [InlineData(20_000, false)]
    [InlineData(60_000, false)]
    public void Deck_OverAStockpile_IsNotBuildableAtAnyHeight(int heightTenthMm, bool hasStockpile)
    {
        var obstacles = RoadObstacles.Over(hasStockpile ? StockpileOn(Under) : StockpileOn(Free));

        var part = Assert.Single(Evaluate(Plan(heightTenthMm), Readers(new RoadNetwork(4, 4, 64_000), obstacles)).Parts);

        if (hasStockpile)
        {
            Assert.Equal(PlanPartClass.NotBuildable, part.Class);
            Assert.Contains(FootbridgePlan.DeckOverStockpile, part.Reasons.Select(reason => reason.Code));
            return;
        }

        Assert.Equal(PlanPartClass.Buildable, part.Class);
    }

    [Fact]
    public void Buildings_WithoutTheirSystem_AreNone() =>
        Assert.Equal(DeckObstacle.None, NoRoadBuildings.Instance.At(Under));

    [Fact]
    public void Deck_OverABuildingOfTheSource_IsNotBuildable()
    {
        var obstacles = RoadObstacles.Over(StockpileOn(Free), new OneBuilding(Under));

        var part = Assert.Single(Evaluate(Plan(20_000), Readers(new RoadNetwork(4, 4, 64_000), obstacles)).Parts);

        Assert.Contains(FootbridgePlan.DeckOverBuilding, part.Reasons.Select(reason => reason.Code));
    }

    // The command sees the same stockpile as the preview: it is rejected for it, not for a changed result.
    [Fact]
    public void Build_AndThePreview_GiveTheSameFingerprintWithAStockpileUnderThePlan()
    {
        var network = new RoadNetwork(4, 4, 64_000);
        var plan = Plan(20_000);
        var seen = Evaluate(plan, new CaptureReaders(Capture(Published(Under)))).Fingerprint();
        var types = new CommandTypeRegistry();
        BuildRoads.Register(types);
        var queue = new CommandQueue(types, new EmitterTable([], []));
        queue.RegisterHandler(new BuildRoadHandler(
            network, new NoOrders(), Flat, Rules, RoadObstacles.Over(StockpileOn(Under))));
        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), 1);

        queue.Enqueue(ticket, BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], seen));
        queue.ApplyPending(1);

        Assert.True(queue.Outcomes.TryGet(ticket, out var outcome));
        Assert.Equal(BuildRoadRejections.NotBuildable, outcome.Reason);
    }

    // Roads rule 9 holds for a footbridge moved before its works, as for one just drawn.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MoveNode_DraggingAFootbridgeOverAStockpile_IsRejected(bool hasStockpile)
    {
        var network = new RoadNetwork(4, 4, 64_000);
        var (start, end) = (new Mm2(60_000, Z), new Mm2(62_000, Z));
        const int Deck = Ground + 20_000;
        var endNode = network.AddNode(end, Deck);
        network.AddSection(new(
            network.AddRoad(), network.AddNode(start, Deck), endNode, 1, 3_000,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke(
                [new StrokePoint(start, HeightTenthMm: Deck), new StrokePoint(end, HeightTenthMm: Deck)],
                [default(Primitive)])));
        var types = new CommandTypeRegistry();
        EditRoads.Register(types);
        var queue = new CommandQueue(types, new EmitterTable([], []));
        var move = new MoveNodeHandler(
            network, new FakeRoadOrders(), Flat, Rules,
            RoadObstacles.Over(StockpileOn(hasStockpile ? Under : Free)));
        queue.RegisterHandler(move);
        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), 1);
        var to = new Mm2(69_000, Z);

        var preview = move.Preview(endNode, to);
        queue.Enqueue(ticket, new MoveNodeCommand(endNode, to, preview.Fingerprint()));
        queue.ApplyPending(1);

        var reasons = Assert.Single(preview.Parts).Reasons.Select(reason => reason.Code);
        Assert.Equal(hasStockpile, reasons.Contains(FootbridgePlan.DeckOverStockpile));
        Assert.True(queue.Outcomes.TryGet(ticket, out var outcome));
        Assert.Equal(hasStockpile ? EditRoadRejections.NotBuildable : ReasonCode.None, outcome.Reason);
    }

    [Fact]
    public void Preview_ChangesNeitherTheNetworkNorTheStockpiles()
    {
        var network = RoadNetwork.Create(
            4, 4, 64_000, new FootbridgePierStorageTests.RoadTypes("dirt_road", "footbridge"), RoadRulesOfData.Rules);
        var stockpiles = StockpileOn(Under);
        var before = (HashOf(network), HashOf(stockpiles));

        Evaluate(Plan(20_000), Readers(network, RoadObstacles.Over(stockpiles)));

        Assert.Equal(before, (HashOf(network), HashOf(stockpiles)));
    }

    private static ulong HashOf(IHashableState state)
    {
        var writer = new CanonicalWriter();
        state.WriteState(writer);
        return writer.ComputeHash();
    }

    private static RoadStateReaders Readers(RoadNetwork network, IRoadObstacleReader obstacles) =>
        new(network, Flat, new NoOrders(), obstacles);

    private static Stockpiles StockpileOn(CellIndex cell)
    {
        var resources = new ResourceState(SurplusDoubles.Catalogue);
        var stockpiles = SurplusDoubles.Empty(resources);
        stockpiles.Add([cell], new StorageSites(resources).Create());
        return stockpiles;
    }

    private static ImmutableArray<PublishedStockpile> Published(CellIndex cell) => [new(1, 1, [cell], true, false, 0)];

    private static WorldCapture Capture(ImmutableArray<PublishedStockpile> stockpiles)
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(new RoadNetwork(4, 4, 64_000)));
        registry.Publish(default(StepContext) with { Step = 1 });
        Assert.True(registry.View.TryTakeNext(out var publication));
        var roads = Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
        registry.View.Release(publication);
        var values = ChunkDeltaSet.ValuesPerChunk;
        var chunks = Enumerable.Range(0, Shape.ChunkCount).Select(chunk => new CapturedChunk(
            new TerrainChunk(chunk),
            new ChunkGroundLayers(Enumerable.Repeat(Ground, values).ToArray(), new byte[values], new byte[values]),
            new ChunkColumnLayers(
                new byte[values], new int[values], new byte[values], new int[values], new ushort[values], [])));

        return new(1, Shape, chunks, new CapturedObjects(roads, new PublishedEarthworks([], [], stockpiles, [], 1)));
    }

    // Level, 9 m along x over the cells of row 50.
    private static RoadPlan Plan(int heightTenthMm) => new(
    [
        new RoadPlanSection(
            new Stroke(
                [new StrokePoint(new(60_000, Z), HeightTenthMm: Ground + heightTenthMm),
                    new StrokePoint(new(69_000, Z), HeightTenthMm: Ground + heightTenthMm)],
                [default(Primitive)]),
            3_000,
            1),
    ]);

    private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, world, evaluation);
        return evaluation;
    }

    private sealed class OneBuilding(CellIndex at) : IRoadObstacleReader
    {
        public DeckObstacle At(CellIndex cell) => cell == at ? DeckObstacle.Building : DeckObstacle.None;
    }

    // A footbridge asks for no earthworks and cuts no road.
    private sealed class NoOrders : IRoadWorkOrders
    {
        public WorkOrderEvaluation Evaluate(
            RoadGroupId group,
            System.ReadOnlySpan<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) => throw new System.NotSupportedException();

        public WorkOrderId? Order(RoadOrderRequest request) => throw new System.NotSupportedException();

        public WorkOrderId Create(
            RoadGroupId group,
            ImmutableArray<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) => throw new System.NotSupportedException();

        public bool CanCancel(WorkOrderId order) => throw new System.NotSupportedException();

        public bool TryGetFootprint(
            WorkOrderId order, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
            throw new System.NotSupportedException();

        public RoadOrderRequest AskedOf(WorkOrderId order, System.Collections.Generic.IReadOnlyCollection<CellIndex> strip) =>
            throw new System.NotSupportedException();

        public void Cancel(WorkOrderId order) => throw new System.NotSupportedException();

        public bool TryGetState(WorkOrderId order, out WorkOrderState state) =>
            throw new System.NotSupportedException();

        public bool CanReplace(System.Collections.Generic.IReadOnlyList<RoadOrderRequest> requests) =>
            throw new System.NotSupportedException();

        public ReasonCode RejectionToReplace(System.Collections.Generic.IReadOnlyList<RoadOrderRequest> requests) =>
            throw new System.NotSupportedException();
    }
}
