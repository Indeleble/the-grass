using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>No stockpile under the deck of a footbridge, in the mounted game (story montaje 048).</summary>
public sealed class SessionFootbridgeStockpileTests
{
    private const int Side = 32;
    private const int CellMm = 2_000;
    private const int Ground = 100_000;
    private const int Deck = Ground + (2 * Elevation.UnitsPerMetre);
    private const int TargetLevel = Ground - 3_000;

    // The deck runs along x over the centres of one row, from the cell 12 to the cell 19.
    private const int DeckFromMm = 24_000;
    private const int DeckToMm = 40_000;
    private const int DeckRow = 16;

    private static readonly CellIndex UnderTheDeck = Cell(16, DeckRow);

    [Theory]
    [InlineData(12)]
    [InlineData(16)]
    [InlineData(19)]
    public void Place_UnderABuiltFootbridge_IsRejectedWithFootbridgeOverhead(int x)
    {
        var session = GameSession.Build(SessionFixture.Request());
        BuildDeck(session, DeckRow);

        var outcome = Place(session, Cell(x, DeckRow));

        Assert.Equal(StockpileRejections.FootbridgeOverhead, outcome);
        Assert.Empty(session.Terraforming.Stockpiles.Ids);
    }

    [Fact]
    public void Place_WithOneCellOfSeveralUnderTheDeck_IsRejected()
    {
        var session = GameSession.Build(SessionFixture.Request());
        BuildDeck(session, DeckRow);

        var outcome = Place(session, Cell(16, DeckRow - 1), UnderTheDeck);

        Assert.Equal(StockpileRejections.FootbridgeOverhead, outcome);
        Assert.Empty(session.Terraforming.Stockpiles.Ids);
    }

    // Both sides of the deck and beyond both ends.
    [Theory]
    [InlineData(16, DeckRow - 1)]
    [InlineData(16, DeckRow + 1)]
    [InlineData(10, DeckRow)]
    [InlineData(21, DeckRow)]
    public void Place_BesideTheFootbridge_IsAccepted(int x, int z)
    {
        var session = GameSession.Build(SessionFixture.Request());
        BuildDeck(session, DeckRow);

        var outcome = Place(session, Cell(x, z));

        Assert.Equal(ReasonCode.None, outcome);
        Assert.True(session.Terraforming.Stockpiles.Covers(Cell(x, z)));
    }

    // A deck confirmed and not built yet already refused to pass over a stockpile, so none may arrive after it.
    [Fact]
    public void Place_UnderAFootbridgeNotBegun_IsRejected()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var section = AddDeckNotBegun(session);
        Assert.Equal(
            RoadSectionState.ConfirmedNotStarted, session.Roads.Network.Section(section).Condition.State);

        Assert.Equal(StockpileRejections.FootbridgeOverhead, Place(session, UnderTheDeck));
    }

    [Fact]
    public void Place_UnderAFootbridgeThatWasCancelled_IsAccepted()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var section = AddDeckNotBegun(session);

        // On the network itself: laid by hand, it has no order for a command to give up.
        session.Roads.Network.Transition(section, RoadSectionState.Cancelled);

        Assert.Equal(ReasonCode.None, Place(session, UnderTheDeck));
    }

    // Alive too: the works may be going on, or stopped, under the deck.
    [Theory]
    [InlineData(RoadSectionState.UnderConstruction)]
    [InlineData(RoadSectionState.Blocked)]
    public void Place_UnderAFootbridgeUnderWorksOrBlocked_IsRejected(RoadSectionState state)
    {
        var session = GameSession.Build(SessionFixture.Request());
        var section = AddDeckNotBegun(session);
        session.Roads.Network.Transition(section, RoadSectionState.UnderConstruction);
        if (state != RoadSectionState.UnderConstruction)
        {
            session.Roads.Network.Transition(section, state);
        }

        Assert.Equal(state, session.Roads.Network.Section(section).Condition.State);
        Assert.Equal(StockpileRejections.FootbridgeOverhead, Place(session, UnderTheDeck));
    }

    // The axis lies past a chunk border from the centre of the cell, which its width still covers.
    [Fact]
    public void Place_UnderTheSideOfADeckWhoseAxisIsInTheNextChunk_IsRejected()
    {
        var session = GameSession.Build(SessionFixture.Request());
        AddDeckNotBegun(session, axisZMm: 32_500, widthMm: 4_000);

        Assert.Equal(StockpileRejections.FootbridgeOverhead, Place(session, Cell(16, 15)));
    }

    // The automatic stockpile asks of tens of thousands of cells: one far from every deck must cost none of them.
    [Fact]
    public void At_FarFromEveryFootbridge_AsksOfNoSection()
    {
        var session = GameSession.Build(SessionFixture.Request());
        BuildDeck(session, DeckRow);
        var decks = new CountingDecks(new RoadDecksByType(session.Roads.Network, session.Roads.Rules));
        var obstacles = new FootbridgeStockpileObstacles(
            new OneObstacle(default, StockpileObstacle.None), session.Terrain.Shape);
        obstacles.Read(session.Roads.Network, decks, session.Roads.Rules.MaxRoadWidthMm);

        Assert.Equal(StockpileObstacle.None, obstacles.At(Cell(2, 2)));
        Assert.Equal(0, decks.Questions);
    }

    // Of what the trench digs: the automatic stockpile goes to another cell, it is not rejected.
    [Fact]
    public void ATrench_WhoseStockpileWouldFallUnderTheDeck_MakesItOnAnotherCell()
    {
        var free = GameSession.Build(SessionFixture.Request());
        Dig(free);
        var chosen = Assert.Single(PileCells(free));
        var shape = free.Terrain.Shape;
        var (x, z) = (shape.CellAt(chosen).X, shape.CellAt(chosen).Z);
        Assert.InRange(x, DeckFromMm / CellMm, (DeckToMm / CellMm) - 1);

        var session = GameSession.Build(SessionFixture.Request());
        BuildDeck(session, z);
        Dig(session);

        Assert.True(session.Terraforming.Orders.TryGetState(new WorkOrderId(TrenchOrder(session)), out var state));
        Assert.Equal(WorkOrderState.Finished, state);
        var made = PileCells(session);
        Assert.NotEmpty(made);
        Assert.All(made, cell => Assert.False(IsUnderADeckOnRow(shape, cell, z)));
    }

    // What the port already answered is still answered, also where a deck passes over the same cell.
    [Theory]
    [InlineData(StockpileObstacle.Building, DeckRow)]
    [InlineData(StockpileObstacle.Storage, DeckRow)]
    [InlineData(StockpileObstacle.Building, DeckRow + 3)]
    [InlineData(StockpileObstacle.Storage, DeckRow + 3)]
    public void Place_OnWhatThePortOfTheHostAnswers_KeepsItsReason(StockpileObstacle obstacle, int z)
    {
        var request = SessionFixture.Request();
        var session = GameSession.Build(request with
        {
            Ports = request.Ports with { StockpileObstacles = new OneObstacle(Cell(16, z), obstacle) },
        });
        BuildDeck(session, DeckRow);

        var outcome = Place(session, Cell(16, z));

        Assert.Equal(
            obstacle == StockpileObstacle.Building
                ? StockpileRejections.BuildingInFootprint
                : StockpileRejections.StorageInFootprint,
            outcome);
    }

    [Fact]
    public void AGameWithAFootbridge_SavedLoadedAndContinued_RefusesAlikeAndGivesTheSameHash()
    {
        var played = GameSession.Build(SessionFixture.Request());
        BuildDeck(played, DeckRow);
        var saved = SessionContinuityTests.SaveFile(played);

        var result = SessionLoad.Load(new MemoryStream(saved), _ => SessionFixture.Request(), new ContentAliasTable([]));
        Assert.True(result.Result.Status == LoadStatus.Loaded, $"{result.Result}");
        var loaded = result.Session!;

        Assert.Equal(StockpileRejections.FootbridgeOverhead, Place(played, UnderTheDeck));
        Assert.Equal(StockpileRejections.FootbridgeOverhead, Place(loaded, UnderTheDeck));
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static bool IsUnderADeckOnRow(GridShape shape, CellIndex cell, int row) =>
        shape.CellAt(cell).Z == row
        && shape.CellAt(cell).X >= DeckFromMm / CellMm
        && shape.CellAt(cell).X < DeckToMm / CellMm;

    private static int DeckType(GameSession session) => Enumerable
        .Range(0, session.Roads.Rules.Types.Length)
        .Single(type => session.Roads.Rules.Types[type].IsFootbridge);

    private static int RowCentreMm(int row) => (row * CellMm) + (CellMm / 2);

    private static void BuildDeck(GameSession session, int row)
    {
        var type = DeckType(session);
        var z = RowCentreMm(row);
        var plan = new RoadPlan(
        [
            new RoadPlanSection(
                new Stroke(
                    [new StrokePoint(new(DeckFromMm, z), HeightTenthMm: Deck),
                        new StrokePoint(new(DeckToMm, z), HeightTenthMm: Deck)],
                    [default(Primitive)]),
                session.Roads.Rules.Types[type].MinWidthMm,
                type,
                RoadProfileMode.FixedGrade),
        ]);
        var evaluation = new PlanEvaluation();
        var readers = new RoadStateReaders(session.Roads.Network, session.Terrain, session.Terraforming.RoadWorkOrders);
        new RoadPlanEvaluator(session.Roads.Rules).Evaluate(plan, readers, evaluation);

        Assert.Equal(
            ReasonCode.None,
            Send(session, BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint())));
    }

    // Laid on the network as confirmed and not begun: a confirmed one is built at once.
    private static RoadSectionId AddDeckNotBegun(GameSession session, int? axisZMm = null, int? widthMm = null)
    {
        var network = session.Roads.Network;
        var type = DeckType(session);
        var z = axisZMm ?? RowCentreMm(DeckRow);
        var (from, to) = (new Mm2(DeckFromMm, z), new Mm2(DeckToMm, z));

        return network.AddSection(new(
            network.AddRoad(), network.AddNode(from, Deck), network.AddNode(to, Deck), type,
            widthMm ?? session.Roads.Rules.Types[type].MinWidthMm, RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke(
                [new StrokePoint(from, HeightTenthMm: Deck), new StrokePoint(to, HeightTenthMm: Deck)],
                [default(Primitive)])));
    }

    private static void Dig(GameSession session)
    {
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new ConfirmWorkOrderCommand([new TargetCell(Cell(16, 16), new Elevation(TargetLevel))]));
        SessionFixture.Run(session, 10);
        Assert.Equal(TargetLevel, session.Terrain.Surface(Cell(16, 16)).Units);
    }

    // The deck of the game may have taken an order of its own, which would be the first.
    private static long TrenchOrder(GameSession session) => Enumerable
        .Range(1, 4)
        .Last(id => session.Terraforming.Orders.TryGetState(new WorkOrderId(id), out _));

    private static CellIndex[] PileCells(GameSession session) =>
    [
        .. session.Terraforming.Stockpiles.Ids.SelectMany(id =>
            session.Terraforming.Stockpiles.TryGet(id, out var pile) ? pile.Cells : ImmutableArray<CellIndex>.Empty),
    ];

    private static ReasonCode Place(GameSession session, params CellIndex[] cells) =>
        Send(session, new PlaceStockpileCommand([.. cells]));

    private static ReasonCode Send<TCommand>(GameSession session, TCommand command)
        where TCommand : struct
    {
        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), (int)session.World.StepCount + 1);
        session.Commands.Enqueue(ticket, command);
        SessionFixture.Run(session, 1);
        Assert.True(session.Commands.Outcomes.TryGet(ticket, out var outcome));

        return outcome.Reason;
    }

    private sealed class CountingDecks(IRoadDecks decks) : IRoadDecks
    {
        public int Questions { get; private set; }

        public bool IsFootbridge(RoadSectionId id)
        {
            Questions++;

            return decks.IsFootbridge(id);
        }
    }

    private sealed class OneObstacle(CellIndex cell, StockpileObstacle obstacle) : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex asked) => asked == cell ? obstacle : StockpileObstacle.None;
    }
}
