using System;
using System.Collections.Generic;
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

/// <summary>The commands and the footprints of the roads mounted in the root (story montaje-019a-2), with the content
/// of data/ and no doubles of terraforming.</summary>
public sealed class SessionRoadsTests
{
    private const int Ground = 100_000;
    private const int RoadLevel = Ground - 3_000;
    private const int RoadWidthMm = 3_000;
    private const int Side = 32;
    private const int RoadZ = 32_000;

    // CA-MON019a2-1
    [Fact]
    public void Build_GivesEveryCommandOfRoadsAHandler()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var missing = new List<string>();

        void Sendable<TCommand>(TCommand command)
            where TCommand : struct
        {
            var error = Record.Exception(() => session.Commands.CheckSendable(CommandOrigin.System, in command));
            if (error is InvalidOperationException)
            {
                missing.Add(error.Message);
            }
        }

        var road = new RoadId(1);
        var section = new RoadSectionId(1);
        Sendable(new BuildRoadCommand([], new PlanFingerprint(1)));
        Sendable(new CancelRoadCommand(road));
        Sendable(new MoveNodeCommand(new RoadNodeId(1), new Mm2(0, 0), new PlanFingerprint(1)));
        Sendable(new SplitSectionCommand(section, new Mm2(0, 0)));
        Sendable(new DeleteSegmentCommand(section));
        Sendable(new DeleteSegmentsCommand([section]));
        Sendable(new DismantleRoadCommand(road));

        Assert.Empty(missing);
    }

    // CA-MON019a2-1: the check Build makes, on the registry of the game.
    [Theory]
    [InlineData("roads.build")]
    [InlineData("roads.cancel")]
    [InlineData("roads.move_node")]
    [InlineData("roads.split_section")]
    [InlineData("roads.delete_segment")]
    [InlineData("roads.delete_segments")]
    [InlineData("roads.dismantle")]
    public void RequireCodecs_WithoutThoseOfRoads_NamesTheCommand(string textId)
    {
        var types = GameSession.Build(SessionFixture.Request()).CommandTypes;

        var error = Assert.Throws<InvalidOperationException>(
            () => SessionCommands.RequireCodecs(types, new CommandCodecs(types)));

        Assert.Contains($"'{textId}'", error.Message, StringComparison.Ordinal);
    }

    // CA-MON019a2-2
    [Fact]
    public void Build_OverGroundThatAsksForACut_CreatesTheSectionAndItsOrder()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Send(session);

        var id = Assert.Single(session.Roads.Network.SectionIds);
        Assert.Equal(RoadSectionState.ConfirmedNotStarted, session.Roads.Network.Section(id).Condition.State);
        var order = Assert.NotNull(session.Roads.Network.WorkOrderOf(id));
        Assert.True(session.Terraforming.RoadWorkOrders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.ConfirmedNotStarted, state);
    }

    // CA-MON019a2-3
    [Fact]
    public void AConfirmedRoad_SavedLoadedAndContinued_GivesTheSameHash()
    {
        var played = GameSession.Build(SessionFixture.Request());
        Send(played);
        var saved = SessionContinuityTests.SaveFile(played);

        var result = SessionLoad.Load(
            new MemoryStream(saved), _ => SessionFixture.Request(), new ContentAliasTable([]));
        Assert.True(result.Result.Status == LoadStatus.Loaded, $"{result.Result}");
        var loaded = result.Session!;
        SessionFixture.Run(played, 5);
        SessionFixture.Run(loaded, 5);

        Assert.Single(loaded.Roads.Network.SectionIds);
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-MON019a2-5
    [Fact]
    public void RoadFootprints_AreTheOnesOfTheRootAndSeeTheRoadThatWasConfirmed()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Assert.IsType<RoadFootprints>(session.RoadFootprints.Target);
        Send(session);
        var id = Assert.Single(session.Roads.Network.SectionIds);

        var found = session.RoadFootprints.At(new CellIndex((RoadZ / 2_000 * Side) + 16));

        var footprint = Assert.Single(found);
        Assert.Equal(id.Value, footprint.SegmentId);
        Assert.Equal(RoadSegmentStatus.NotStarted, footprint.Status);
    }

    // CA-MON019a2-6
    [Fact]
    public void AbsentSystems_NoLongerListRoads()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.DoesNotContain("roads", session.AbsentSystems);
        Assert.DoesNotContain("roads", new SessionPorts().AbsentSystems);
    }

    // CA-H031-1 in a real session: the split handler of the root reads the ground, so the new node keeps the profile.
    [Fact]
    public void SplitSection_OnASectionFollowingTheTerrain_TheNodeOfTheSessionTakesTheHeightOfTheProfile()
    {
        const int peakX = 33_000; // the centre of a cell, where the fixture samples the relief
        var session = GameSession.Build(SessionFixture.RequestOverRelief(
            (x, _) => Math.Max(0, 3 * Elevation.UnitsPerMetre - (Math.Abs(x - peakX) * 3 * Elevation.UnitsPerMetre / 10_000))));
        var network = session.Roads.Network;
        var (west, east) = (network.AddNode(new(12_000, RoadZ), Ground), network.AddNode(new(52_000, RoadZ), Ground));
        var stroke = new Stroke([new(new(12_000, RoadZ)), new(new(52_000, RoadZ))], [default(Primitive)]);
        var section = network.AddSection(new(
            network.AddRoad(), west, east, 0, RoadWidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, stroke));
        network.Transition(section, RoadSectionState.UnderConstruction);
        network.Transition(section, RoadSectionState.Built);

        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(new SplitSectionCommand(section, new(peakX, RoadZ)));
        SessionFixture.Run(session, 1);

        var nodes = new List<RoadNodeId>();
        foreach (var id in network.NodeIds)
        {
            nodes.Add(id);
        }

        Assert.Equal(3, nodes.Count);
        var node = nodes.Single(id => id != west && id != east);
        Assert.InRange(
            network.Node(node).HeightTenthMm, Ground + (2 * Elevation.UnitsPerMetre), Ground + (3 * Elevation.UnitsPerMetre));
    }

    // What a player does: look at the plan and confirm what was seen, then let the step that applies it go by.
    private static void Send(GameSession session)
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
        var command = BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint());

        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(command);
        SessionFixture.Run(session, 1);
    }
}
