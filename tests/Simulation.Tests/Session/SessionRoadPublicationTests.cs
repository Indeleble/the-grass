using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The road network published from the root (story herramientas-013b).</summary>
public sealed class SessionRoadPublicationTests
{
    private const int Ground = 100_000;
    private const int RoadLevel = Ground - 3_000;
    private const int RoadWidthMm = 3_000;
    private const int RoadZ = 32_000;

    // CA-H013b-1
    [Fact]
    public void Build_Accepted_AppearsInTheNextPublicationWithItsSectionTypeAndState()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Emit(session, BuildCommand(session));
        SessionFixture.Run(session, 1);

        var published = LastNetwork(session);

        var row = Assert.Single(published.Sections);
        var section = session.Roads.Network.Section(session.Roads.Network.SectionIds.Single());
        Assert.Equal(section.Id.Value, row.Id);
        Assert.Equal(section.TypeId, row.TypeId);
        Assert.Equal(RoadPlanningState(section), row.State);
    }

    // CA-H013b-2
    [Fact]
    public void AStepThatDoesNotTouchTheNetwork_PublishesTheSameReference()
    {
        var session = GameSession.Build(SessionFixture.Request());
        SessionFixture.Run(session, 1);
        var before = LastNetwork(session);

        SessionFixture.Run(session, 1);

        Assert.Same(before, LastNetwork(session));
    }

    // CA-H013b-3
    [Fact]
    public void ALoadedGame_IsDeliveredWithTheNetworkItWasSavedWith()
    {
        var played = GameSession.Build(SessionFixture.Request());
        Emit(played, BuildCommand(played));
        SessionFixture.Run(played, 1);
        var saved = SessionContinuityTests.SaveFile(played);

        var result = SessionLoad.Load(
            new MemoryStream(saved), _ => SessionFixture.Request(), new ContentAliasTable([]));
        Assert.True(result.Result.Status == LoadStatus.Loaded, $"{result.Result}");

        var published = LastNetwork(result.Session!);

        var row = Assert.Single(published.Sections);
        Assert.Equal(played.Roads.Network.SectionIds.Single().Value, row.Id);
    }

    // The state the section is in when the step that applies the command ends: it is read from the state itself.
    private static PublishedRoadSectionState RoadPlanningState(RoadSection section) =>
        RoadNetworkPublisher.StateOf(section.Condition.State);

    // The newest publication waiting in the view, as the view would take it.
    private static PublishedRoadNetwork LastNetwork(GameSession session)
    {
        PublishedRoadNetwork? last = null;
        while (session.View.TryTakeNext(out var publication))
        {
            var shared = publication.Shared<PublishedRoadNetwork>().ToArray();
            last = shared.Length > 0 ? shared[0] : last;
            session.View.Release(publication);
        }

        Assert.NotNull(last);
        return last;
    }

    private static void Emit(GameSession session, BuildRoadCommand command) =>
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(command);

    private static BuildRoadCommand BuildCommand(GameSession session)
    {
        var plan = new RoadPlan([new RoadPlanSection(
            new Stroke(
                [new(new(20_000, RoadZ), default, RoadLevel), new(new(44_000, RoadZ), default, RoadLevel)],
                [default(Primitive)]),
            RoadWidthMm,
            ProfileMode: RoadProfileMode.FixedGrade)]);
        var evaluation = new PlanEvaluation();
        var readers = new RoadStateReaders(session.Roads.Network, session.Terrain, session.Terraforming.RoadWorkOrders);
        new RoadPlanEvaluator(session.Roads.Rules).Evaluate(plan, readers, evaluation);
        return BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint());
    }
}
