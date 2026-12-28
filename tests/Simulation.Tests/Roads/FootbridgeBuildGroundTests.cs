using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 010d-1: a footbridge is built on a fixed grade, over a mounted game with the real orders, and leaves
// the ground under its deck as it was. Map of 64 m with a dry channel 1 m deep along z, from x = 28 m to x = 36 m.
public sealed class FootbridgeBuildGroundTests
{
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100_000;
    private const int Z = 32_000;
    private const int DeckFrom = 24_000;
    private const int DeckTo = 40_000;
    private const int HalfMetre = Metre / 2;
    private const int StepsToBuild = 10;

    [Theory]
    [InlineData(RoadProfileMode.FollowTerrain)]
    [InlineData(RoadProfileMode.FixedGrade)]
    public void Build_OfAFootbridge_KeepsItOnAFixedGradeWhateverWasAsked(RoadProfileMode asked)
    {
        var game = new Game();

        var deck = game.Build(game.Footbridge(HalfMetre, asked));

        Assert.Equal(RoadProfileMode.FixedGrade, game.Network.Section(deck).ProfileMode);
    }

    // CA-41 and rule 9.
    [Fact]
    public void Build_OfAFootbridge_AsksForNoOrderAndLeavesTheGroundAsItWas()
    {
        var game = new Game();
        var before = game.Levels();

        var deck = game.Build(game.Footbridge(HalfMetre));
        var order = game.Network.WorkOrderOf(deck);
        game.Run(StepsToBuild);

        Assert.Null(order);
        Assert.Equal(before, game.Levels());
    }

    [Fact]
    public void Build_OfAFootbridge_IsBuiltInTheValidationMode()
    {
        var game = new Game();

        var deck = game.Build(game.Footbridge(HalfMetre));
        game.Run(1);

        Assert.Equal(RoadSectionState.Built, game.Network.Section(deck).Condition.State);
    }

    // CA-70, the footbridge 0.5 m over the dry channel, and CA-64: buildable and without notice.
    [Fact]
    public void Preview_OfAFootbridgeOverADryChannel_IsBuildableWithoutReasons()
    {
        var game = new Game();

        var part = Assert.Single(game.Preview(game.Footbridge(HalfMetre)).Parts);

        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
    }

    // CA-40e (1.25 m of fill) and CA-40f (1.00 m): the accesses are buildable without notice, and the plan shows
    // their earthworks beside the wood of the footbridge.
    [Theory]
    [InlineData(5 * Metre / 4)]
    [InlineData(Metre)]
    public void Accesses_OfAFootbridge_AreBuildableWithoutReasonsAndPriceTheirEarthworks(int fill)
    {
        var game = new Game();
        var footbridge = game.Preview(game.Footbridge(fill));
        var deck = game.Build(game.Footbridge(fill));
        var end = new StrokePoint(
            new(DeckFrom, Z), new Anchor(AnchorKind.Node, game.Network.Section(deck).Start.Value), Ground + fill);
        var access = new RoadPlan(
        [
            new RoadPlanSection(
                new Stroke([new StrokePoint(new(12_000, Z), HeightTenthMm: Ground), end], [default(Primitive)]),
                CutUnfinishedRoadGame.Width,
                ProfileMode: RoadProfileMode.FixedGrade),
        ]);

        var evaluation = game.Preview(access);

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
        Assert.True(footbridge.Costs.Single(cost => cost.ItemId == FootbridgePlan.WoodCost).Amount > 0);
        Assert.True(evaluation.Costs.Single(cost => cost.ItemId == RoadPlanCosts.Work).Amount > 0);
    }

    [Fact]
    public void DecksByType_LeaveTheCellsUnderTheDeckToTheGround()
    {
        var game = new Game();
        var deck = game.Build(game.Footbridge(HalfMetre));
        game.Run(1);

        var cells = new RoadSurfaceCells(game.Network, game.Shape, new RoadDecksByType(game.Network, game.Rules));

        Assert.True(new RoadDecksByType(game.Network, game.Rules).IsFootbridge(deck));
        Assert.Empty(cells.CoveredCells);
        Assert.NotEmpty(new RoadSurfaceCells(game.Network, game.Shape).CoveredCells);
    }

    private sealed class Game
    {
        private readonly GameSession _session = GameSession.Build(SessionFixture.RequestOverRelief(
            (x, _) => x is >= 28_000 and < 36_000 ? -Metre : 0));

        private readonly CommandQueue _queue;
        private readonly int _deckType;
        private long _sent;

        public Game()
        {
            Rules = WithFootbridges(_session.Roads.Rules);
            _deckType = Rules.Footbridge!.TypeId;
            var types = new CommandTypeRegistry();
            BuildRoads.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _queue.RegisterHandler(new BuildRoadHandler(
                Network, _session.Terraforming.RoadWorkOrders, _session.Terrain, Rules));
        }

        public RoadPlanRules Rules { get; }

        public RoadNetwork Network => _session.Roads.Network;

        public GridShape Shape => _session.Terrain.Shape;

        // A deck of one type, with its two ends the same height over the flat banks.
        public RoadPlan Footbridge(int rise, RoadProfileMode asked = RoadProfileMode.FixedGrade) => new(
        [
            new RoadPlanSection(
                new Stroke(
                    [new StrokePoint(new(DeckFrom, Z), HeightTenthMm: Ground + rise),
                        new StrokePoint(new(DeckTo, Z), HeightTenthMm: Ground + rise)],
                    [default(Primitive)]),
                Rules.Types[_deckType].MinWidthMm,
                _deckType,
                asked),
        ]);

        public PlanEvaluation Preview(RoadPlan plan)
        {
            var evaluation = new PlanEvaluation();
            new RoadPlanEvaluator(Rules).Evaluate(
                plan, new RoadStateReaders(Network, _session.Terrain, _session.Terraforming.RoadWorkOrders), evaluation);

            return evaluation;
        }

        public RoadSectionId Build(RoadPlan plan)
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            _queue.Enqueue(ticket, BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], Preview(plan).Fingerprint()));
            _queue.ApplyPending(_sent);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.Equal(ReasonCode.None, outcome.Reason);

            return Network.SectionIds.ToArray().Max();
        }

        public void Run(int steps) => SessionFixture.Run(_session, steps);

        public int[] Levels() =>
        [
            .. Enumerable.Range(0, Shape.WidthCells * Shape.HeightCells)
                .Select(cell => _session.Terrain.Surface(new(cell)).Units),
        ];

        // The mounted game has no footbridges until montaje 031a: its rules with the pillars of data/.
        private static RoadPlanRules WithFootbridges(RoadPlanRules rules)
        {
            var deck = Enumerable.Range(0, rules.Types.Length).Single(type => rules.Types[type].IsFootbridge);
            var rates = new RoadWorkRates(
                default, new Duration(1_000), new Duration(1_000), new Volume(1_000), new Volume(1_000));

            return new(
                rules.MaxRoadWidthMm, rules.JunctionShape, rules.JunctionLimits, rules.Elevation, rules.Types,
                rules.SurfaceWorkPerM2)
            {
                Footbridge = new(deck, MaxPierHeightMm: 8_000, MaxPierSpacingMm: 3_000, MinClearanceMm: 2_000, rates),
            };
        }
    }
}
