using System;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The road network and its rules mounted in the root (story montaje-019a-1), with the content of data/.
/// </summary>
public sealed class SessionRoadNetworkTests
{
    private const string NetworkSection = "roads.network";

    // CA-MON019a1-1
    [Fact]
    public void Rules_TakeTheTypeLimitsAndTheWorkFromTheTypesTable()
    {
        var rules = Rules();

        // The dirt road and the footbridge, which copies its limits.
        var limits = new RoadTypeLimits(3_000, 1_500, 4_000);
        Assert.Equal([limits, limits with { IsFootbridge = true }], rules.Types);
        Assert.Equal(4_000, rules.MaxRoadWidthMm);
        Assert.Equal([new Duration(1_800_000), new Duration(1_800_000)], rules.SurfaceWorkPerM2);
    }

    // CA-MON019a1-1
    [Fact]
    public void Rules_TakeTheJunctionsFromTheirTable()
    {
        var junctions = SessionBase.TableOf<RoadJunctionParameters>(SessionFixture.Content).Get(0);

        var rules = Rules();

        Assert.Equal(2_000, rules.JunctionShape.CornerRadiusMm);
        Assert.Equal(5, rules.JunctionLimits.MaxBranches);
        Assert.Equal(junctions.Angles, rules.JunctionLimits.Angles);
        Assert.Same(junctions.MinDistance, rules.JunctionLimits.MinDistance);
        Assert.Equal(8_000, rules.Elevation.JunctionRampMm);
    }

    // CA-MON019a1-1
    [Fact]
    public void Rules_TakeTheNodeSpacingFromTheLimitsTable()
    {
        var limits = SessionBase.TableOf<RoadLimitParameters>(SessionFixture.Content).Get(0);
        Assert.Equal(2, limits.MinNodeSpacingM);

        Assert.Equal(2_000, Rules().MinNodeSpacingMm);
    }

    // CA-MON019a1-1
    [Fact]
    public void Rules_TakeTheSmoothingLengthAndTheTerrainAdjustmentFromTheMovementTable()
    {
        var elevation = Rules().Elevation;

        Assert.Equal(8_000, elevation.SmoothingLengthMm);
        Assert.Equal(500, elevation.MaxTerrainAdjustmentMm);
    }

    // CA-MON019a1-1: tan 15° is 0.26794919..., which rounded to the nearest would let a road be steeper.
    [Fact]
    public void Rules_TheSteepestRiseIsTheFloorOfTheTangentOfTheMaxSlope()
    {
        var degrees = SessionBase.TableOf<RoadType>(SessionFixture.Content).Get(0).MaxSlopeDeg;
        var exact = WadiSection.Tangent(degrees) * 1_000_000;

        var rises = Rules().Elevation.MaxRisePpmByType;

        // The dirt road and the footbridge, with the same maximum slope.
        Assert.Equal([267_949, 267_949], rises);
        Assert.Equal((int)Math.Floor(exact), rises[0]);
        Assert.True(rises[0] <= exact);
    }

    // CA-MON019a1-1
    [Fact]
    public void Rules_HaveNoFootbridges()
    {
        var rules = Rules();

        Assert.Equal(8_000, rules.Elevation.SmoothingLengthMm);
        Assert.Null(rules.Footbridge);
    }

    // Without the rules of the footbridges its sections would be built, and saved, as a road on the ground.
    [Fact]
    public void Build_OfAFootbridgeWithoutItsRules_IsRejectedAsUnknownTypeAndChangesNothing()
    {
        var (played, untouched) = (
            GameSession.Build(SessionFixture.Request()), GameSession.Build(SessionFixture.Request()));
        var command = FootbridgeCommand(played);
        var handler = new BuildRoadHandler(
            played.Roads.Network, played.Terraforming.RoadWorkOrders, played.Terrain, played.Roads.Rules);

        var verdict = handler.Validate(command, default);
        played.Commands.SinkForSystem(SessionFixture.Creation).Emit(command);
        SessionFixture.Run(played, 1);
        SessionFixture.Run(untouched, 1);

        Assert.Equal(BuildRoadRejections.UnknownType, verdict.Reason);
        Assert.Empty(played.Roads.Network.SectionIds);
        // The queue counts the order it rejects; nothing else may have moved.
        Assert.Equal(
            untouched.World.ComputeHash().Systems.Where(system => system.SystemId != "commands"),
            played.World.ComputeHash().Systems.Where(system => system.SystemId != "commands"));
    }

    // CA-MON019a1-2
    [Fact]
    public void Build_PutsTheNetworkInTheHash()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Contains(NetworkSection, session.World.ComputeHash().Systems.Select(system => system.SystemId));
    }

    // CA-MON019a1-2
    [Fact]
    public void Build_PutsTheNetworkInTheSave()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Contains(NetworkSection, session.World.SavableStates().Select(state => state.SystemId));
    }

    // CA-MON019a1-2: the flat map of the fixture has two chunks a side, of 16 cells of 2 m.
    [Fact]
    public void Build_TheNetworkHasTheChunksOfTheTerrain()
    {
        var session = GameSession.Build(SessionFixture.Request());

        var network = Assert.Single(session.World.SavableStates().OfType<RoadNetwork>());

        Assert.Equal((2, 2, 32_000), (network.ChunksX, network.ChunksZ, network.ChunkSideMm));
    }

    // CA-MON019a1-3
    [Fact]
    public void AWorldWithASection_SavedAndLoadedByTheRoot_GivesTheSameHash()
    {
        var played = GameSession.Build(SessionFixture.Request());
        var network = Assert.Single(played.World.SavableStates().OfType<RoadNetwork>());
        Seed(network);
        var saved = SessionContinuityTests.SaveFile(played);

        var loaded = SessionLoad.Load(
            new MemoryStream(saved), _ => SessionFixture.Request(), new ContentAliasTable([]));

        Assert.True(loaded.Result.Status == LoadStatus.Loaded, $"{loaded.Result}");
        var restored = Assert.Single(loaded.Session!.World.SavableStates().OfType<RoadNetwork>());
        Assert.Single(restored.SectionIds);
        Assert.Equal(played.World.ComputeHash().Total, loaded.Session.World.ComputeHash().Total);
    }

    // CA-MON019a1-4
    [Fact]
    public void Roads_HandTheirStatesToTheHash()
    {
        var session = GameSession.Build(SessionFixture.Request());

        var state = Assert.Single(session.Roads.States);

        Assert.Same(Assert.Single(session.World.SavableStates().OfType<RoadNetwork>()), state);
    }

    // CA-MON019a1-4
    [Fact]
    public void Roads_HaveOnlyTheWorkProcess()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Single(session.Roads.States);
        var process = Assert.Single(session.Roads.Processes);
        Assert.Equal("roads.work", process.Descriptor.Id);
    }

    private static RoadPlanRules Rules() => GameSession.Build(SessionFixture.Request()).Roads.Rules;

    // A plan the player could confirm as a road, drawn with the type of the footbridges.
    private static BuildRoadCommand FootbridgeCommand(GameSession session)
    {
        var level = 97_000;
        var plan = new RoadPlan([new RoadPlanSection(
            new Stroke(
                [new(new(20_000, 32_000), default, level), new(new(44_000, 32_000), default, level)],
                [default(Primitive)]),
            3_000,
            TypeId: 1,
            ProfileMode: RoadProfileMode.FixedGrade)]);
        var evaluation = new PlanEvaluation();
        var readers = new RoadStateReaders(session.Roads.Network, session.Terrain, session.Terraforming.RoadWorkOrders);
        new RoadPlanEvaluator(session.Roads.Rules).Evaluate(plan, readers, evaluation);

        return BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint());
    }

    private static void Seed(RoadNetwork network)
    {
        var (start, end) = (new Mm2(10_000, 10_000), new Mm2(40_000, 10_000));
        network.AddSection(new(
            network.AddRoad(), network.AddNode(start, 15), network.AddNode(end, 25), 0, 2_000,
            RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new(start), new(end)], [new Primitive(0)])));
    }
}
