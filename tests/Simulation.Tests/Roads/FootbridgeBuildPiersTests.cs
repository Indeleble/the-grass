using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 029c-3: building a footbridge fixes its pillars, and the plan reads the fixed ones.
public sealed class FootbridgeBuildPiersTests
{
    private const int Dirt = 0;
    private const int Deck = 1;
    private const int Z = 101_000;
    private const int Ground = 1_000_000;
    private const int Up = Ground + 30_000;
    private const int Side = 128;

    private static readonly GridShape Shape = new(Side, Side, 16);
    private static readonly RoadPlanRules Rules = FootbridgeCrossingTests.FootbridgeRulesOfData();
    private static readonly ITerrainReader Flat = TestTerrain.Of((_, _) => Ground);

    // CA-62g and CA-62i.
    [Theory]
    [InlineData(9_000, new long[] { 0, 30_000, 60_000, 90_000 })]
    [InlineData(9_010, new long[] { 0, 22_525, 45_050, 67_575, 90_100 })]
    public void Build_OfAFootbridge_KeepsThePillarsOfThePlan(int lengthMm, long[] distancesTenthMm)
    {
        var game = new Game();
        var plan = Footbridge(60_000, 60_000 + lengthMm);
        var expected = game.PiersOf(plan);

        var section = game.Build(plan);

        Assert.Equal(distancesTenthMm, game.Network.PiersOf(section).ToArray().Select(pier => pier.DistanceTenthMm));
        Assert.Equal(expected, game.Network.PiersOf(section).ToArray());
    }

    [Fact]
    public void Build_OfAFootbridgeOverARoad_KeepsThePillarsThatStandOffIt()
    {
        var game = new Game();
        game.Road(new(63_000, 81_000), new(63_000, 121_000));
        var expected = game.PiersOf(Footbridge(60_000, 69_000));

        var section = game.Build(Footbridge(60_000, 69_000));

        Assert.Equal(expected, game.Network.PiersOf(section).ToArray());
        Assert.DoesNotContain(expected, pier => pier.Cell.Value % Side == 31);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PillarsOfAFootbridge_DoNotChangeWhenTheRoadUnderItIsSplitOrDeleted(bool isDeleted)
    {
        var (game, deck, road) = DeckOverARoad();
        var before = game.Network.PiersOf(deck).ToArray();

        var outcome = isDeleted
            ? game.Send(new DeleteSegmentCommand(road))
            : game.Send(new SplitSectionCommand(road, new(63_000, 88_000)));

        Assert.Equal(ReasonCode.None, outcome.Reason);
        Assert.NotEmpty(before);
        Assert.Equal(before, game.Network.PiersOf(deck).ToArray());
    }

    // CA-62k once the road that moved the pillars is gone: column 33 keeps its pillar, and column 31, where one
    // would stand if they were worked out again, has none.
    [Theory]
    [InlineData(67_000, false)]
    [InlineData(63_000, true)]
    public void Road_UnderADeckWhoseRoadWasDeleted_KeepsOffTheStoredPillars(int roadX, bool isBuildable)
    {
        var (game, _, road) = DeckOverARoad();
        game.Send(new DeleteSegmentCommand(road));

        var part = Assert.Single(game.Evaluate(RoadAlongZ(roadX)).Parts);

        Assert.Equal(isBuildable, part.Class != PlanPartClass.NotBuildable);
        Assert.Equal(!isBuildable, part.Reasons.Any(reason => reason.Code == FootbridgePlan.CrossesPier));
    }

    [Theory]
    [InlineData(67_000, false)]
    [InlineData(63_000, true)]
    public void Build_AndTheCapturedPreview_AgreeOnTheStoredPillars(int roadX, bool isBuildable)
    {
        var (game, _, road) = DeckOverARoad();
        game.Send(new DeleteSegmentCommand(road));
        var plan = RoadAlongZ(roadX);
        var seen = game.EvaluateCaptured(plan).Fingerprint();

        var outcome = game.Send(BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], seen));

        Assert.Equal(isBuildable ? ReasonCode.None : BuildRoadRejections.NotBuildable, outcome.Reason);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void MoveNode_OfAnUnfinishedFootbridge_KeepsThePillarsOfTheNewStroke(bool isStarted, bool hasRoadAtTheNode)
    {
        var game = new Game();
        var deck = game.Build(Footbridge(60_000, 69_000));
        var end = game.Network.Section(deck).End;
        if (isStarted)
        {
            game.Network.Transition(deck, RoadSectionState.UnderConstruction);
        }

        // Before the road is there: it moves with the node, so it is under no pillar of the new stroke.
        var expected = game.PiersOf(Footbridge(60_000, 72_000));
        if (hasRoadAtTheNode)
        {
            game.RoadFrom(end, new(69_000, 121_000));
        }


        var reasons = game.Preview(end, new(72_000, Z)).Parts.SelectMany(part => part.Reasons)
            .Select(reason => reason.Code).ToArray();
        var outcome = game.Move(end, new(72_000, Z));

        Assert.True(outcome.Reason == ReasonCode.None, string.Join(',', reasons));
        var moved = Assert.Single(game.LiveOfType(Deck));
        Assert.NotEqual(deck, moved);
        Assert.Equal(expected, game.Network.PiersOf(moved).ToArray());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void MoveNode_OfAFinishedOrCutFootbridge_IsRejectedAndChangesNothing(bool isCut, bool hasRoadAtTheNode)
    {
        var game = new Game();
        var deck = game.Build(Footbridge(60_000, 69_000));
        var end = game.Network.Section(deck).End;
        game.Finish(deck);
        if (isCut)
        {
            game.Network.Transition(deck, RoadSectionState.Cut);
        }

        if (hasRoadAtTheNode)
        {
            game.RoadFrom(end, new(69_000, 121_000));
        }

        var (sections, hash, piers) =
            (game.Network.SectionIds.ToArray(), game.Hash(), game.Network.PiersOf(deck).ToArray());

        var outcome = game.Move(end, new(72_000, Z));

        Assert.Equal(EditRoadRejections.NotEditable, outcome.Reason);
        Assert.Equal(sections, game.Network.SectionIds.ToArray());
        Assert.Equal(hash, game.Hash());
        Assert.Equal(piers, game.Network.PiersOf(deck).ToArray());
    }

    // The network without the road being moved still says where the pillars of the footbridges are.
    [Fact]
    public void MoveNode_OfARoadOntoAStoredPillar_IsNotBuildable()
    {
        var (game, _, road) = DeckOverARoad();
        game.Send(new DeleteSegmentCommand(road));
        var moved = game.Road(new(67_000, 81_000), new(75_000, 121_000));

        var preview = game.Preview(game.Network.Section(moved).End, new(67_000, 121_000));

        var reasons = Assert.Single(preview.Parts).Reasons.Select(reason => reason.Code);
        Assert.Contains(FootbridgePlan.CrossesPier, reasons);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void CancellingAnUnfinishedFootbridge_FreesTheCellsOfItsPillars(int command)
    {
        var game = new Game();
        var deck = game.Build(Footbridge(60_000, 69_000));
        var road = game.Network.Section(deck).Road;
        Assert.Equal(PlanPartClass.NotBuildable, Assert.Single(game.Evaluate(RoadAlongZ(63_000)).Parts).Class);

        var outcome = command switch
        {
            0 => game.Send(new CancelRoadCommand(road)),
            1 => game.Send(new DeleteSegmentCommand(deck)),
            _ => game.Send(new DismantleRoadCommand(road)),
        };

        Assert.Equal(ReasonCode.None, outcome.Reason);
        Assert.NotEqual(PlanPartClass.NotBuildable, Assert.Single(game.Evaluate(RoadAlongZ(63_000)).Parts).Class);
    }

    // A built road along z at x = 63 m, then a footbridge built over it: its pillars keep off column 31.
    private static (Game Game, RoadSectionId Deck, RoadSectionId Road) DeckOverARoad()
    {
        var game = new Game();
        var road = game.Road(new(63_000, 81_000), new(63_000, 121_000));
        var deck = game.Build(Footbridge(60_000, 69_000));
        game.Finish(deck);

        return (game, deck, road);
    }

    private static RoadPlan Footbridge(int fromX, int toX) => new(
    [
        new RoadPlanSection(
            new Stroke(
                [new StrokePoint(new(fromX, Z), HeightTenthMm: Up), new StrokePoint(new(toX, Z), HeightTenthMm: Up)],
                [default(Primitive)]),
            3_000,
            Deck,
            RoadProfileMode.FixedGrade),
    ]);

    private static RoadPlan RoadAlongZ(int x) => new(
    [
        new RoadPlanSection(
            new Stroke(
                [new StrokePoint(new(x, 81_000), HeightTenthMm: Ground),
                    new StrokePoint(new(x, 121_000), HeightTenthMm: Ground)],
                [default(Primitive)]),
            1_500,
            Dirt,
            RoadProfileMode.FixedGrade),
    ]);

    private sealed class Game
    {
        private readonly CommandQueue _queue;
        private readonly MoveNodeHandler _move;
        private long _sent;

        public Game()
        {
            var types = new CommandTypeRegistry();
            BuildRoads.Register(types);
            EditRoads.Register(types);
            CancelRoads.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _move = new MoveNodeHandler(Network, Orders, Flat, Rules);
            _queue.RegisterHandler(_move);
            _queue.RegisterHandler(new BuildRoadHandler(Network, Orders, Flat, Rules));
            _queue.RegisterHandler(new SplitSectionHandler(Network, Flat, Rules));
            _queue.RegisterHandler(new DeleteSegmentHandler(Network, Orders, Flat, Rules));
            _queue.RegisterHandler(new DismantleRoadHandler(Network, Orders, Flat, Rules));
            _queue.RegisterHandler(new CancelRoadHandler(Network, Orders, Flat, Rules));
        }

        public RoadNetwork Network { get; } = new(4, 4, 64_000);

        private FakeRoadOrders Orders { get; } = new();

        public PlanEvaluation Evaluate(RoadPlan plan) => Evaluate(plan, new RoadStateReaders(Network, Flat, Orders));

        // The network of the capture with the ground and the orders of the state, so that only the network differs.
        public PlanEvaluation EvaluateCaptured(RoadPlan plan) =>
            Evaluate(plan, new RoadStateReaders(new CaptureRoadReader(Capture()), Flat, Orders));

        public FootbridgePier[] PiersOf(RoadPlan plan) =>
            [.. new RoadPlanEvaluator(Rules).PiersOf(plan, new RoadStateReaders(Network, Flat, Orders))[0]];

        public RoadSectionId Build(RoadPlan plan)
        {
            var outcome = Send(BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], Evaluate(plan).Fingerprint()));
            Assert.Equal(ReasonCode.None, outcome.Reason);

            return Network.SectionIds.ToArray().Max();
        }

        // A built road on the ground, on a road of its own.
        public RoadSectionId Road(Mm2 from, Mm2 to) => RoadFrom(Network.AddNode(from, Ground), to);

        public RoadSectionId RoadFrom(RoadNodeId start, Mm2 to)
        {
            var from = Network.Node(start);
            var id = Network.AddSection(new(
                Network.AddRoad(), start, Network.AddNode(to, Ground), Dirt, 1_500, RoadPlanMode.Straight,
                RoadProfileMode.FixedGrade,
                new Stroke(
                    [new StrokePoint(from.Position, HeightTenthMm: from.HeightTenthMm),
                        new StrokePoint(to, HeightTenthMm: Ground)],
                    [default(Primitive)])));
            Finish(id);

            return id;
        }

        public void Finish(RoadSectionId id)
        {
            if (Network.Section(id).Condition.State != RoadSectionState.UnderConstruction)
            {
                Network.Transition(id, RoadSectionState.UnderConstruction);
            }

            Network.Transition(id, RoadSectionState.Built);
        }

        public List<RoadSectionId> LiveOfType(int typeId) =>
        [
            .. Network.SectionIds.ToArray().Where(id =>
                Network.HasLiveSection(id) && Network.Section(id).TypeId == typeId),
        ];

        public PlanEvaluation Preview(RoadNodeId node, Mm2 to) => _move.Preview(node, to);

        public CommandOutcome Move(RoadNodeId node, Mm2 to) =>
            Send(new MoveNodeCommand(node, to, _move.Preview(node, to).Fingerprint()));

        public ulong Hash()
        {
            var writer = new CanonicalWriter();
            Network.WriteState(writer, new FootbridgePierStorageTests.RoadTypes("dirt_road", "footbridge"));
            return writer.ComputeHash();
        }

        public CommandOutcome Send<T>(T command)
            where T : struct, ICommand<RoadNetwork>
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            _queue.Enqueue(ticket, command);
            _queue.ApplyPending(_sent);

            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world)
        {
            var evaluation = new PlanEvaluation();
            new RoadPlanEvaluator(Rules).Evaluate(plan, world, evaluation);
            return evaluation;
        }

        private WorldCapture Capture()
        {
            var registry = new PublisherRegistry();
            registry.Register(new RoadNetworkPublisher(Network));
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

            return new(
                1, Shape, chunks,
                new CapturedObjects(roads, new PublishedEarthworks([], [], ImmutableArray<PublishedStockpile>.Empty, [], 1)));
        }
    }
}
