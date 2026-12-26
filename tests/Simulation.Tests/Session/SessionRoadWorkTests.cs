using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The work of a road from the root (story montaje-019b): a confirmed road reaches Built on its own.</summary>
public sealed class SessionRoadWorkTests
{
    private const int Ground = 100_000;
    private const int RoadLevel = Ground - 3_000;
    private const int RoadWidthMm = 3_000;
    private const int RoadZ = 32_000;
    private const int Side = 32;

    // Steps the test allows for a road over this ground to be built: the order is applied in one and the surface
    // laid in the next, so a handful is already generous.
    private const int StepsToBuild = 10;

    // CA-MON019b-1
    [Fact]
    public void Processes_HaveTheRoadWorkInThePerStepPhase()
    {
        var session = GameSession.Build(SessionFixture.Request());

        var work = Assert.Single(session.Processes, process => process.Descriptor.Id == "roads.work");
        Assert.Equal(StepPhase.PerStep, work.Descriptor.Phase);
    }

    // CA-MON019b-2
    [Fact]
    public void Build_InAMountedWorld_ReachesBuiltWithoutHelp()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);

        SessionFixture.Run(session, StepsToBuild);

        var id = Assert.Single(session.Roads.Network.SectionIds);
        Assert.Equal(RoadSectionState.Built, session.Roads.Network.Section(id).Condition.State);
    }

    // CA-MON019b-3
    [Fact]
    public void Built_HasItsOrderFinished()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);

        SessionFixture.Run(session, StepsToBuild);

        var id = Assert.Single(session.Roads.Network.SectionIds);
        var order = Assert.NotNull(session.Roads.Network.WorkOrderOf(id));
        Assert.True(session.Terraforming.RoadWorkOrders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.Finished, state);
    }

    // CA-MON019b-4 (what is dug has a place, and not on the road)
    [Fact]
    public void Build_WithACut_LeavesAutomaticStockpilesOffTheRoad()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);

        SessionFixture.Run(session, StepsToBuild);

        var piles = session.Terraforming.Stockpiles;
        Assert.NotEmpty(piles.Ids);
        foreach (var pile in piles.Ids.Select(id => Stockpile(piles, id)))
        {
            Assert.True(pile.IsAutomatic);
            Assert.All(pile.Cells, cell => Assert.Empty(session.RoadFootprints.At(cell)));
        }
    }

    // CA-H146-4: cutting a built road with a T leaves its parts without an order, and they are still seen.
    [Fact]
    public void Build_ATeeOnABuiltRoad_StillSeesEveryCellOfTheRoadThatWasCut()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);
        SessionFixture.Run(session, StepsToBuild);
        var network = session.Roads.Network;
        var whole = Assert.Single(network.SectionIds);
        var strip = session.RoadFootprints.At(new CellIndex((RoadZ / 2_000 * Side) + 16)).Single().Strip;

        Emit(session, BuildCommand(session, new(32_000, 44_000), new(32_000, RoadZ)));
        SessionFixture.Run(session, 1);

        var road = network.Section(whole).Road;
        var parts = network.SectionsOf(road).ToArray().Where(network.HasLiveSection).ToArray();
        Assert.Equal(2, parts.Length);
        Assert.All(parts, part => Assert.Null(network.WorkOrderOf(part)));
        Assert.All(strip, cell => Assert.NotEmpty(session.RoadFootprints.At(cell)));
    }

    // CA-MON019b-7
    [Fact]
    public void Cancel_BeforeTheOrderEnds_DoesNotLeaveTheSectionBuilt()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Emit(session, BuildCommand(session));
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(new CancelRoadCommand(new RoadId(1)));

        SessionFixture.Run(session, StepsToBuild);

        Assert.DoesNotContain(
            session.Roads.Network.SectionIds,
            id => session.Roads.Network.Section(id).Condition.State == RoadSectionState.Built);
    }

    // CA-MON019b-8
    [Fact]
    public void UnderConstruction_SavedLoadedAndContinued_GivesTheSameHash()
    {
        var played = GameSession.Build(SessionFixture.Request());
        Confirm(played);
        var saved = SessionContinuityTests.SaveFile(played);

        var result = SessionLoad.Load(
            new MemoryStream(saved), _ => SessionFixture.Request(), new ContentAliasTable([]));
        Assert.True(result.Result.Status == LoadStatus.Loaded, $"{result.Result}");
        var loaded = result.Session!;
        SessionFixture.Run(played, StepsToBuild);
        SessionFixture.Run(loaded, StepsToBuild);

        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-MON019b-9
    [Fact]
    public void AbsentSystems_ListVegetation_AndThePlantsPortIsNeutral()
    {
        Assert.IsType<AbsentRoadPlants>(new SessionPorts().RoadPlants);
        Assert.Contains("vegetation", new SessionPorts().AbsentSystems);
        Assert.Contains("vegetation", GameSession.Build(SessionFixture.Request()).AbsentSystems);
        Assert.Equal(0, AbsentRoadPlants.Instance.RemoveUnder(new RoadSectionId(1)));
    }

    private static Stockpile Stockpile(Stockpiles piles, StockpileId id) =>
        piles.TryGet(id, out var pile) ? pile : throw new Xunit.Sdk.XunitException($"No stockpile {id}.");

    // What a player does: look at the plan, confirm what was seen, and let the step that applies it go by.
    private static void Confirm(GameSession session)
    {
        Emit(session, BuildCommand(session));
        SessionFixture.Run(session, 1);
    }

    private static void Emit(GameSession session, BuildRoadCommand command) =>
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(command);

    private static BuildRoadCommand BuildCommand(GameSession session) =>
        BuildCommand(session, new(20_000, RoadZ), new(44_000, RoadZ));

    private static BuildRoadCommand BuildCommand(GameSession session, Mm2 from, Mm2 to)
    {
        var plan = new RoadPlan([new RoadPlanSection(
            new Stroke(
                [new(from, default, RoadLevel), new(to, default, RoadLevel)],
                [default(Primitive)]),
            RoadWidthMm,
            ProfileMode: RoadProfileMode.FixedGrade)]);
        var evaluation = new PlanEvaluation();
        var readers = new RoadStateReaders(session.Roads.Network, session.Terrain, session.Terraforming.RoadWorkOrders);
        new RoadPlanEvaluator(session.Roads.Rules).Evaluate(plan, readers, evaluation);
        return BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint());
    }
}
