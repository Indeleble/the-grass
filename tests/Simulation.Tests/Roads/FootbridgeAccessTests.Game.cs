using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 042, CA-H042-10, over a mounted game with the real orders. A footbridge 1.5 m up from x = 24 m to
// x = 40 m, along the centres of a row of cells, and its access from x = 12 m.
public sealed partial class FootbridgeAccessTests
{
    private const int Ground = 100_000;
    private const int Row = 16;
    private const int RowZ = 33_000;
    private const int Rise = 3 * Metre / 2;
    private const int EndColumn = 12;
    private const int StepsToBuild = 10;

    // max_walkable_slope_deg of data/: tan 30 degrees.
    private static readonly Ratio MaxWalkable = new(577_350, 1_000_000);

    [Fact]
    public void Build_OfAnAccess_SharesTheNodeAndShapesAWalkableRamp()
    {
        var game = new Game();
        var deck = game.Build(game.Footbridge());
        var node = game.Network.Section(deck).Start;

        var access = game.Build(Game.Access(node));
        game.Run(StepsToBuild);

        Assert.Equal(node, game.Network.Section(access).End);
        // The cell that bears the end is at the deck (story 042b); 3 m from it, 1.5 m less 3 m of ramp at 15 degrees;
        // 7 m from it, the ground.
        Assert.Equal(Ground + Rise, game.HeightOf(EndColumn - 1));
        Assert.InRange(game.HeightOf(EndColumn - 2), Ground + 6_850, Ground + 7_100);
        Assert.Equal(Ground, game.HeightOf(EndColumn - 4));
        var steps = new StepPassability(new TerrainSurface(game), MaxWalkable);
        Assert.All(
            Enumerable.Range(EndColumn - 6, 5),
            column => Assert.True(steps.CanStep(column, Row, StepDirection.East)));
        var onTheDeck = new StepPassability(
            new TerrainSurface(game), MaxWalkable, new(new NoDecks(), MinClearanceTenthMm: 20_000));
        Assert.True(onTheDeck.CanStepBetweenGroundAndDeck(
            EndColumn - 1, Row, new DeckSite(EndColumn, Row, Ground + Rise, IsEnd: true)));
    }

    private sealed class Game
    {
        private readonly GameSession _session;
        private readonly CommandQueue _queue;
        private readonly RoadPlanRules _rules;
        private readonly int _deckType;
        private long _sent;

        public Game(Func<int, int, int>? lift = null)
        {
            _session = GameSession.Build(SessionFixture.RequestOverRelief(lift ?? ((_, _) => 0)));
            var roads = _session.Roads.Rules;
            _deckType = Enumerable.Range(0, roads.Types.Length).Single(type => roads.Types[type].IsFootbridge);
            _rules = FootbridgeRules(roads, _deckType);
            var types = new CommandTypeRegistry();
            BuildRoads.Register(types);
            EditRoads.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _queue.RegisterHandler(new BuildRoadHandler(
                Network, _session.Terraforming.RoadWorkOrders, _session.Terrain, _rules));
            _queue.RegisterHandler(new DeleteSegmentsHandler(
                Network, _session.Terraforming.RoadWorkOrders, _session.Terrain, _rules));
        }

        public RoadNetwork Network => _session.Roads.Network;

        public TerrainGrid Terrain => _session.Terrain;

        private RoadStateReaders Readers =>
            new(Network, _session.Terrain, _session.Terraforming.RoadWorkOrders);

        public RoadPlan Footbridge() => Footbridge(new(24_000, RowZ), 16_000, Ground + Rise, Ground + Rise);

        // It goes east from its end, which is what the accesses start from.
        public RoadPlan Footbridge(Mm2 end, int lengthMm, int endTenthMm, int farTenthMm) =>
            Footbridge(end, new Mm2(end.X + lengthMm, end.Z), endTenthMm, farTenthMm);

        public RoadPlan Footbridge(Mm2 end, Mm2 far, int endTenthMm, int farTenthMm) => Plan(new RoadPlanSection(
            new Stroke(
                [new StrokePoint(end, HeightTenthMm: endTenthMm), new StrokePoint(far, HeightTenthMm: farTenthMm)],
                [default(Primitive)]),
            _rules.Types[_deckType].MinWidthMm,
            _deckType,
            RoadProfileMode.FixedGrade));

        public static RoadPlan Access(RoadNodeId node) => Access(node, new(24_000, RowZ), Ground + Rise);

        // From the west; from the east with a length less than zero.
        public static RoadPlan Access(
            RoadNodeId node, Mm2 end, int endTenthMm, int lengthMm = 12_000, int widthMm = Width) =>
            Access(node, new(end.X - lengthMm, end.Z), end, endTenthMm, widthMm);

        public static RoadPlan Access(
            RoadNodeId node, Mm2 from, Mm2 end, int endTenthMm, int widthMm = Width) => Plan(new RoadPlanSection(
            new Stroke(
                [new StrokePoint(from),
                    new StrokePoint(end, new Anchor(AnchorKind.Node, node.Value), endTenthMm)],
                [default(Primitive)]),
            widthMm,
            Dirt));

        public RoadSectionId Build(RoadPlan plan)
        {
            var evaluation = Evaluated(plan);
            Assert.Equal("", WhyNotBuildable(evaluation));
            Send(BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint()));

            return Network.SectionIds.ToArray().Max();
        }

        // The order with the fingerprint of the preview, and why it was rejected, or nothing.
        public (PlanEvaluation Preview, ReasonCode Rejection) SendAsShown(RoadPlan plan)
        {
            var evaluation = Evaluated(plan);
            var command = BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint());

            return (evaluation, Outcome(command));
        }

        // Nothing if it is.
        public string WhyNotBuildable(RoadPlan plan) => WhyNotBuildable(Evaluated(plan));

        private static string WhyNotBuildable(PlanEvaluation evaluation) => string.Join(
            ", ",
            evaluation.Parts.Where(part => part.Class == PlanPartClass.NotBuildable).SelectMany(part => part.Reasons)
                .Select(reason => $"{reason.Code} {string.Join(' ', reason.Parameters)}"));

        private PlanEvaluation Evaluated(RoadPlan plan)
        {
            var evaluation = new PlanEvaluation();
            new RoadPlanEvaluator(_rules).Evaluate(plan, Readers, evaluation);

            return evaluation;
        }

        public RoadSectionSurface PreviewSurface(RoadPlan plan) =>
            new RoadPlanEvaluator(_rules).SurfacesOf(plan, Readers)[0];

        public RoadWorkOrderFootprint OrderOf(RoadSectionId section)
        {
            var order = Network.WorkOrderOf(section);
            Assert.NotNull(order);
            Assert.True(_session.Terraforming.RoadWorkOrders.TryGetFootprint(order.Value, out var footprint));

            return footprint;
        }

        public void Delete(RoadSectionId section) => Send(new DeleteSegmentsCommand([section]));

        private void Send<TCommand>(TCommand command)
            where TCommand : struct, ICommand<RoadNetwork> =>
            Assert.Equal(ReasonCode.None, Outcome(command));

        private ReasonCode Outcome<TCommand>(TCommand command)
            where TCommand : struct, ICommand<RoadNetwork>
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            _queue.Enqueue(ticket, command);
            _queue.ApplyPending(_sent);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));

            return outcome.Reason;
        }

        public void Run(int steps) => SessionFixture.Run(_session, steps);

        public int HeightOf(int column) => HeightOf(column, Row);

        public int HeightOf(int column, int row) =>
            _session.Terrain.Surface(_session.Terrain.Shape.IndexOf(new(column, row))).Units;
    }

    private sealed class NoDecks : IDeckSurface
    {
        public int? LowestDeckTenthMm(int x, int z) => null;
    }

    // The bare ground of the game: no walls, no water and no road surface to lift the slope limit.
    private sealed class TerrainSurface(Game game) : IRouteSurface
    {
        public int WalkedHeightTenthMm(int x, int z) => game.HeightOf(x, z);

        public bool HasEastWall(int x, int z) => false;

        public bool HasSouthWall(int x, int z) => false;

        public CellOccupancy Occupancy(int x, int z) => CellOccupancy.None;

        public bool IsWaterImpassable(int x, int z) => false;

        public bool IsSameBuiltRoad(int x, int z, int otherX, int otherZ) => false;
    }
}
