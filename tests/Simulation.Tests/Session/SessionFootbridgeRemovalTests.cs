using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>A footbridge that is built or cut is deleted at once, in the mounted game (story roads 040).</summary>
public sealed class SessionFootbridgeRemovalTests
{
    private const int Side = 32;
    private const int Ground = 100_000;
    private const int Deck = Ground + (2 * Elevation.UnitsPerMetre);

    // The centre of the row 16 of cells.
    private const int Z = 33_000;

    // 06:00 to the close of the first day.
    private const int FirstClose = 1_080;

    private static readonly CellIndex UnderTheDeck = new((16 * Side) + 16);

    // CA1 and CA3: the deck and its pillars leave the network in the step that applies the order.
    [Theory]
    [InlineData(RoadSectionState.Built)]
    [InlineData(RoadSectionState.Cut)]
    public void Delete_AFootbridge_RemovesItAndItsMeshInThatStep(RoadSectionState state)
    {
        var session = GameSession.Build(SessionFixture.Request());
        var section = BuildDeck(session);
        if (state == RoadSectionState.Cut)
        {
            session.Roads.Network.Transition(section, state);
        }

        SessionFixture.Run(session, 1);
        Assert.NotEmpty(MeshesOfTheLastPublication(session));

        var outcome = Delete(session, section);

        Assert.Equal(ReasonCode.None, outcome);
        Assert.Equal(RoadSectionState.Dismantled, session.Roads.Network.Section(section).Condition.State);
        Assert.False(session.Roads.Network.HasLiveSection(section));
        Assert.Empty(MeshesOfTheLastPublication(session));
    }

    // CA2: grass grows where it stood, pillars included.
    [Fact]
    public void AfterDeleting_GrassGrowsWhereItStood()
    {
        var request = SessionFixture.Request();
        var session = GameSession.Build(
            request with { Ports = request.Ports with { CellMoisture = new EvenMoisture() } });
        var section = BuildDeck(session);
        var cells = session.Roads.Network.PiersOf(section).ToArray().Select(pier => pier.Cell)
            .Append(UnderTheDeck)
            .ToArray();

        Assert.Equal(ReasonCode.None, Delete(session, section));
        SessionFixture.Run(session, FirstClose);

        Assert.All(cells, cell =>
        {
            Assert.True(session.Vegetation.FreeCells.IsFree(cell));
            Assert.True(session.Vegetation.Grass.CoverAt(cell) > 0);
        });
    }

    // CA2
    [Fact]
    public void AfterDeleting_AStockpileCanBePlacedWhereTheDeckWas()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Assert.Equal(ReasonCode.None, Delete(session, BuildDeck(session)));

        var outcome = Send(session, new PlaceStockpileCommand([UnderTheDeck]));

        Assert.Equal(ReasonCode.None, outcome);
        Assert.True(session.Terraforming.Stockpiles.Covers(UnderTheDeck));
    }

    // CA2
    [Fact]
    public void AfterDeleting_AnotherFootbridgeCanBeBuiltInTheSamePlace()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var first = BuildDeck(session);
        Assert.Equal(ReasonCode.None, Delete(session, first));

        var second = BuildDeck(session);

        Assert.NotEqual(first, second);
        Assert.Equal(RoadSectionState.Built, session.Roads.Network.Section(second).Condition.State);
    }

    // CA5
    [Fact]
    public void ADeletedFootbridge_SavedLoadedAndContinued_GivesTheSameHash()
    {
        var played = GameSession.Build(SessionFixture.Request());
        Assert.Equal(ReasonCode.None, Delete(played, BuildDeck(played)));
        var saved = SessionContinuityTests.SaveFile(played);

        var result = SessionLoad.Load(new MemoryStream(saved), _ => SessionFixture.Request(), new ContentAliasTable([]));
        Assert.True(result.Result.Status == LoadStatus.Loaded, $"{result.Result}");
        var loaded = result.Session!;
        SessionFixture.Run(played, 5);
        SessionFixture.Run(loaded, 5);

        Assert.DoesNotContain(loaded.Roads.Network.SectionIds, loaded.Roads.Network.HasLiveSection);
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA1 and CA5: the paths that ended at the node of a deck are what is left there, joined in one straight road.
    [Fact]
    public void ADeletedFootbridgeWithPathsAtItsNode_LeavesOneRoad_ThatSavesAndContinuesTheSame()
    {
        var played = GameSession.Build(SessionFixture.Request());
        // Level with the ground, so that the paths reach its node without a slope.
        var deck = BuildDeck(played, Ground);
        var node = played.Roads.Network.Section(deck).End;
        BuildPathFrom(played, node, new(40_000, Z + 8_000));
        BuildPathFrom(played, node, new(40_000, Z - 8_000));

        Assert.Equal(ReasonCode.None, Delete(played, deck));

        var left = Assert.Single(played.Roads.Network.SectionIds, played.Roads.Network.HasLiveSection);
        Assert.False(played.Roads.Rules.Types[played.Roads.Network.Section(left).TypeId].IsFootbridge);
        var saved = SessionContinuityTests.SaveFile(played);
        var result = SessionLoad.Load(new MemoryStream(saved), _ => SessionFixture.Request(), new ContentAliasTable([]));
        Assert.True(result.Result.Status == LoadStatus.Loaded, $"{result.Result}");
        SessionFixture.Run(played, 5);
        SessionFixture.Run(result.Session!, 5);

        Assert.Equal(played.World.ComputeHash().Total, result.Session!.World.ComputeHash().Total);
    }

    // A path straight from a node of the network, on the ground.
    private static void BuildPathFrom(GameSession session, RoadNodeId node, Mm2 to)
    {
        var type = Enumerable.Range(0, session.Roads.Rules.Types.Length)
            .First(index => !session.Roads.Rules.Types[index].IsFootbridge);
        var from = session.Roads.Network.Node(node).Position;
        var plan = new RoadPlan(
        [
            new RoadPlanSection(
                new Stroke([new StrokePoint(from), new StrokePoint(to)], [default(Primitive)]),
                session.Roads.Rules.Types[type].MinWidthMm,
                type,
                RoadProfileMode.FollowTerrain),
        ]);
        var evaluation = new PlanEvaluation();
        var readers = new RoadStateReaders(session.Roads.Network, session.Terrain, session.Terraforming.RoadWorkOrders);
        new RoadPlanEvaluator(session.Roads.Rules).Evaluate(plan, readers, evaluation);

        Assert.Equal(
            ReasonCode.None,
            Send(session, BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint())));
    }

    private static ImmutableArray<FootbridgeSectionMesh> MeshesOfTheLastPublication(GameSession session)
    {
        PublishedRoadNetwork? last = null;
        while (session.View.TryTakeNext(out var publication))
        {
            var shared = publication.Shared<PublishedRoadNetwork>().ToArray();
            last = shared.Length > 0 ? shared[0] : last;
            session.View.Release(publication);
        }

        Assert.NotNull(last);

        return FootbridgeMesh.Of(last, DeckType(session), new FootbridgeShape(200, 400, 0), _ => 0f);
    }

    private static int DeckType(GameSession session) => Enumerable
        .Range(0, session.Roads.Rules.Types.Length)
        .Single(type => session.Roads.Rules.Types[type].IsFootbridge);

    // 16 m along x, level, 2 m over the flat ground unless another height is given.
    private static RoadSectionId BuildDeck(GameSession session, int height = Deck)
    {
        var type = DeckType(session);
        var plan = new RoadPlan(
        [
            new RoadPlanSection(
                new Stroke(
                    [new StrokePoint(new(24_000, Z), HeightTenthMm: height),
                        new StrokePoint(new(40_000, Z), HeightTenthMm: height)],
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

        return session.Roads.Network.SectionIds.Single(session.Roads.Network.HasLiveSection);
    }

    private static ReasonCode Delete(GameSession session, RoadSectionId section) =>
        Send(session, new DeleteSegmentsCommand([section]));

    private static ReasonCode Send<TCommand>(GameSession session, TCommand command)
        where TCommand : struct
    {
        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), (int)session.World.StepCount + 1);
        session.Commands.Enqueue(ticket, command);
        SessionFixture.Run(session, 1);
        Assert.True(session.Commands.Outcomes.TryGet(ticket, out var outcome));

        return outcome.Reason;
    }

    private sealed class EvenMoisture : ICellMoisture
    {
        public double PercentAt(CellIndex cell) => 50;
    }
}
