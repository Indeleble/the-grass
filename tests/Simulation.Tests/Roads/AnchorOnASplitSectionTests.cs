using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using Anchor = TheGrass.Simulation.Geometry.Anchor;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 119: a plan anchored to a road that another plan of the player splits before it is
// applied joins the part of the road that holds the point.
public sealed class AnchorOnASplitSectionTests
{
    private const int Width = 4_000;
    private const int RoadStartX = 40_000;
    private const int RoadEndX = 200_000;
    private const int RoadStartZ = 100_000;

    // Falls 13 m along the road, so that no cut lies exactly on its axis.
    private const int SkewedEndZ = 113_000;

    private const int UndulationHeight = 2_000;

    // The cells along a side of the map of CurveNodeGame.
    private const int TerrainSide = 128;

    // CA-H119-1.
    [Theory]
    [InlineData(RoadStartZ)]
    [InlineData(SkewedEndZ)]
    public void Build_AnchoredToARoadThatAnotherPlanSplitsInTheSameStep_JoinsThePartWithThePoint(int endZ)
    {
        var game = GameWithARoad(endZ, out var road);
        var (across, branch) = (Across(80_000), Branch(game, road, 140_000));

        var outcomes = game.ConfirmInOneStep(Seen(game, across), Seen(game, branch));

        Assert.All(outcomes, outcome => Assert.True(outcome.Applied, $"Rejected: {outcome.Reason}"));
        AssertJoined(game, branch);
    }

    // CA-H119-2: split twice, once by each plan, with the anchor on each of the three parts.
    [Theory]
    [InlineData(60_000, RoadStartZ)]
    [InlineData(120_000, RoadStartZ)]
    [InlineData(180_000, RoadStartZ)]
    [InlineData(60_000, SkewedEndZ)]
    [InlineData(120_000, SkewedEndZ)]
    [InlineData(180_000, SkewedEndZ)]
    public void Build_AnchoredToARoadSplitTwice_JoinsThePartWithThePoint(int x, int endZ)
    {
        var game = GameWithARoad(endZ, out var road);
        var branch = Branch(game, road, x);

        var outcomes = game.ConfirmInOneStep(
            Seen(game, Across(80_000)), Seen(game, Across(160_000)), Seen(game, branch));

        Assert.All(outcomes, outcome => Assert.True(outcome.Applied, $"Rejected: {outcome.Reason}"));
        AssertJoined(game, branch);
    }

    // CA-H119-3: the preview reads the published network and the handler that of the state.
    [Fact]
    public void Preview_AnchoredToARoadAlreadySplit_IsWhatTheHandlerWorksOut()
    {
        var game = GameWithARoad(SkewedEndZ, out var road);
        var branch = Branch(game, road, 140_000);
        Assert.True(game.Build(Across(80_000)).Applied);

        var shown = game.Preview(branch, new CaptureRoadReader(Published(game.Network)));

        Assert.Equal(game.Preview(branch).Fingerprint(), shown.Fingerprint());
        Assert.True(Assert.Single(game.ConfirmInOneStep((branch, shown.Fingerprint()))).Applied);
        AssertJoined(game, branch);
    }

    // CA-H119-3 on uneven ground and with the real work orders, where the cost of the works enters the fingerprint:
    // what story 115 needs. It only holds once the road is split; see the limit in the record of story 119.
    [Theory]
    [InlineData(RoadStartZ, 92_000)]
    [InlineData(SkewedEndZ, 125_000)]
    public void Preview_AnchoredToASplitRoadOnUnevenGround_IsWhatTheHandlerWorksOut(int endZ, int x)
    {
        var game = GameWithARoad(endZ, out var road, new CurveNodeGame(Undulating, ordersOn: RealOrders));
        // FinishAll builds the road in the network only: its order has to let go of the cells for another to cross.
        game.Orders.Cancel(game.Network.WorkOrderOf(road)!.Value);
        var branch = Branch(game, road, x);
        Assert.True(game.Build(Across(80_000)).Applied);

        var shown = game.Preview(branch, new CaptureRoadReader(Published(game.Network)));

        Assert.Equal(game.Preview(branch).Fingerprint(), shown.Fingerprint());
        var outcome = Assert.Single(game.ConfirmInOneStep((branch, shown.Fingerprint())));
        Assert.True(outcome.Applied, $"Rejected: {outcome.Reason}");
        AssertJoined(game, branch);
    }

    // CA-H119-4: a road that is gone for another reason, dismantled if it was finished and cancelled if it was not.
    [Theory]
    [InlineData(true, RoadSectionState.Dismantled)]
    [InlineData(false, RoadSectionState.Cancelled)]
    public void Build_AnchoredToARoadThatIsGone_IsRejectedAsChanged(bool isFinished, RoadSectionState gone)
    {
        var game = new CurveNodeGame();
        Assert.True(game.Build(Plan(new(new(RoadStartX, RoadStartZ)), new(new(RoadEndX, RoadStartZ)))).Applied);
        if (isFinished)
        {
            game.FinishAll();
        }

        var road = Assert.Single(game.Network.SectionIds);
        var seen = Seen(game, Branch(game, road, 140_000));
        Assert.True(game.Delete(road).Applied);
        Assert.Equal(gone, game.Network.Section(road).Condition.State);

        AssertRejectedAsChanged(game, seen);
    }

    // CA-H119-4: the part that held the point is gone and the others stay, also a metre away from the point.
    [Theory]
    [InlineData(140_000)]
    [InlineData(81_000)]
    public void Build_AnchoredToARoadWhosePartWithThePointIsGone_IsRejectedAsChanged(int x)
    {
        var game = GameWithARoad(RoadStartZ, out var road);
        var branch = Branch(game, road, x);
        Assert.True(game.Build(Across(80_000)).Applied);
        var part = game.Live.Single(section => section.Road == game.Network.Section(road).Road
            && game.Network.Node(section.End).Position.X == RoadEndX);
        Assert.True(game.Delete(part.Id).Applied);

        AssertRejectedAsChanged(game, (branch, game.Preview(branch).Fingerprint()));
    }

    // CA-H119-5: with the cut closer than the spacing, the branch would be made at the node of the other plan.
    [Fact]
    public void Build_AnchoredCloserThanTheSpacingToTheNewCut_IsRejectedAsChanged()
    {
        var game = GameWithARoad(RoadStartZ, out var road);
        var seen = Seen(game, Branch(game, road, 81_000));
        Assert.True(game.Build(Plan(new(new(80_000, 60_000)), new(new(80_000, RoadStartZ)))).Applied);

        AssertRejectedAsChanged(game, seen);
    }

    // Waves of 0.2 m, in units of elevation: triangular, so that they are worked out with integers.
    private static int Undulating(int x, int z) => Wave(x, 24_000) + Wave(z, 16_000);

    private static int Wave(int at, int period) =>
        (int)(Math.Abs((at % period) - (period / 2)) * 4L * UndulationHeight / period) - UndulationHeight;

    private static RoadWorkOrders RealOrders(TerrainGrid terrain)
    {
        IReadOnlyList<Substrate> substrates = [Soil()];
        var orders = new WorkOrders();
        var stockpiles = SurplusDoubles.Empty(new ResourceState(SurplusDoubles.Catalogue));
        var surplus = SurplusDoubles.Surplus(terrain, orders, stockpiles, ["silt"], substrates, TerrainSide);
        var validation = new WorkOrderValidation(
            terrain, substrates, TerraformingSamples.Parameters, orders, surplus);

        return new(validation, orders, SurplusDoubles.CancelHandler(terrain, orders, ["silt"], substrates));
    }

    private static Substrate Soil() => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new(1, 1),
        RetentionMmPerM = new(1, 1),
        PercolationMmPerDay = new(1, 1),
        LateralMmPerDay = new(1, 1),
        FieldCapacityPct = new(1, 1),
        MaxBatterAngleDeg = 25,
    };

    // A finished road from (40; 100), straight.
    private static CurveNodeGame GameWithARoad(int endZ, out RoadSectionId road, CurveNodeGame? on = null)
    {
        var game = on ?? new CurveNodeGame();
        Assert.True(game.Build(Plan(new(new(RoadStartX, RoadStartZ)), new(new(RoadEndX, endZ)))).Applied);
        game.FinishAll();
        road = Assert.Single(game.Network.SectionIds);

        return game;
    }

    private static RoadPlan Plan(StrokePoint start, StrokePoint end) =>
        new([new RoadPlanSection(new Stroke([start, end], [default(Primitive)]), Width)]);

    private static RoadPlan Across(int x) => Plan(new(new(x, 60_000)), new(new(x, 150_000)));

    // From the south to the road, with the magnet: at the foot it gives, anchored to the section.
    private static RoadPlan Branch(CurveNodeGame game, RoadSectionId road, int x)
    {
        var foot = RoadPlanTopology.ClosestOn(game.Network.Axis(road), new(x, 105_000)).Position;

        return Plan(new(new(x, 150_000)), new(foot, new Anchor(AnchorKind.Segment, road.Value)));
    }

    private static (RoadPlan Plan, PlanFingerprint Seen) Seen(CurveNodeGame game, RoadPlan plan)
    {
        var shown = game.Preview(plan);

        return (plan, shown.Fingerprint());
    }

    // At the point the player saw: the end of the branch and the two parts of the road on its sides.
    private static void AssertJoined(CurveNodeGame game, RoadPlan branch)
    {
        var end = branch.Sections[0].Stroke.Points[^1].Position;

        Assert.Contains(end, game.Nodes);
        Assert.Equal(3, game.BranchesAt(end));
    }

    private static void AssertRejectedAsChanged(CurveNodeGame game, (RoadPlan Plan, PlanFingerprint Seen) confirmed)
    {
        var before = game.StateHash();

        var outcome = Assert.Single(game.ConfirmInOneStep(confirmed));

        Assert.False(outcome.Applied);
        Assert.Equal(RejectionReasons.ResultChanged, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    private static PublishedRoadNetwork Published(RoadNetwork network)
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(network));
        var context = default(StepContext) with { Step = 1 };
        registry.Publish(in context);
        Assert.True(registry.View.TryTakeNext(out var publication));

        return Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
    }
}
