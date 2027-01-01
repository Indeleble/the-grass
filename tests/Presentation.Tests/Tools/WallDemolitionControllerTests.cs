using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.Tools.RoadEditControllerTests;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 157:from pointing at a built wall to the order that takes it down, and back.</summary>
public class WallDemolitionControllerTests
{
    private const int RadiusMm = 800;

    private static readonly GridShape Shape = new(64, 64, 16);

    // Two walls along x, a section per cell of 2 m: the first at z = 10 m, the second at z = 30 m.
    private static readonly WallId South = new(3);
    private static readonly WallId North = new(7);

    private readonly FakeInbox _inbox = new();
    private readonly RoadEditNetwork _world = new();
    private readonly WallDemolitionController _walls;

    public WallDemolitionControllerTests()
    {
        _walls = new(_inbox, Shape);
        _walls.Take([.. Built(North, 30_000), .. Built(South, 10_000)]);
    }

    // CA-157: pointing at a section marks its whole wall, and sends nothing yet.
    [Theory]
    [InlineData(10_000, 10_000)]
    [InlineData(15_900, 10_000 + RadiusMm)]
    [InlineData(10_000 - RadiusMm, 10_000)]
    public void Mark_OnAWall_MarksItWhole(int x, int z)
    {
        Assert.True(_walls.Mark(new(x, z), RadiusMm));

        Assert.Equal([South], _walls.Marked);
        Assert.Empty(_inbox.Submitted);
    }

    [Theory]
    [InlineData(12_000, 10_000 + RadiusMm + 1)]
    [InlineData(20_000, 20_000)]
    public void Mark_AwayFromEveryWall_MarksNothing(int x, int z)
    {
        Assert.False(_walls.Mark(new(x, z), RadiusMm));

        Assert.Empty(_walls.Marked);
    }

    // A section saved before the lines were kept is told by the centre of its cell.
    [Fact]
    public void Mark_OnASectionWithoutLine_IsToldByItsCell()
    {
        _walls.Take([new StandingWall(Shape.IndexOf(new(20, 20)), new(0), new(10), StepDirection.East)
        {
            Wall = South,
        }]);

        Assert.True(_walls.Mark(new(41_000, 41_000), RadiusMm));

        Assert.Equal([South], _walls.Marked);
    }

    // Two walls within the radius: the nearer one, whatever their ids.
    [Theory]
    [InlineData(17_000, 7)]
    [InlineData(23_000, 3)]
    public void Mark_BetweenTwoWalls_MarksTheNearer(int z, long expected)
    {
        _walls.Take([.. Built(North, 16_000), .. Built(South, 24_000)]);

        _walls.Mark(new(12_000, z), 10_000);

        Assert.Equal([new WallId(expected)], _walls.Marked);
    }

    // CA-157: confirming sends terraforming.demolish_wall of the whole wall, one order per wall.
    [Fact]
    public void Confirm_SendsTheDemolitionOfEveryMarkedWallWhole_ByAscendingId()
    {
        _walls.Mark(new(12_000, 30_000), RadiusMm);
        _walls.Mark(new(12_000, 10_000), RadiusMm);
        _walls.Mark(new(14_000, 10_000), RadiusMm);

        _walls.Confirm();

        var sent = _inbox.Submitted.Cast<DemolishWallCommand>().ToArray();
        Assert.Equal([South, North], sent.Select(command => command.Wall));
        Assert.All(sent, command => Assert.True(command.Cells.IsDefaultOrEmpty));
        Assert.Empty(_walls.Marked);
    }

    [Fact]
    public void Confirm_WithNothingMarked_SendsNothing()
    {
        _walls.Confirm();

        Assert.Empty(_inbox.Submitted);
    }

    [Fact]
    public void Mark_AWallAlreadyInTheQueue_AddsNothing()
    {
        _walls.Mark(new(12_000, 10_000), RadiusMm);
        _walls.Confirm();

        Assert.True(_walls.Mark(new(12_000, 10_000), RadiusMm));

        Assert.Empty(_walls.Marked);
    }

    [Fact]
    public void Discard_RemovesTheMarks()
    {
        _walls.Mark(new(12_000, 10_000), RadiusMm);

        _walls.Discard();

        Assert.Empty(_walls.Marked);
    }

    // CA-157: a wall that cannot be taken down comes back marked, with why.
    [Fact]
    public void AnOrderTurnedDown_GivesTheMarkBack_AndSaysWhy()
    {
        _walls.Mark(new(12_000, 10_000), RadiusMm);
        _walls.Confirm();

        TurnDown(1, DemolishWallRejections.WallOrderUnfinished);

        Assert.Equal([South], _walls.Marked);
        Assert.Equal(DemolishWallRejections.WallOrderUnfinished, _walls.Rejection);
        _walls.Discard();
        Assert.Null(_walls.Rejection);
    }

    [Fact]
    public void AWallThatIsGone_LosesItsMark()
    {
        _walls.Mark(new(12_000, 10_000), RadiusMm);

        _walls.Take([.. Built(North, 30_000)]);

        Assert.Empty(_walls.Marked);
    }

    [Fact]
    public void AnOrderApplied_LeavesNothingMarked()
    {
        _walls.Mark(new(12_000, 10_000), RadiusMm);
        _walls.Confirm();
        _walls.Take([.. Built(North, 30_000)]);

        Publish(new CommandOutcome(FakeInbox.TicketOf(1), true, ReasonCode.None, 0));

        Assert.Empty(_walls.Marked);
        Assert.Null(_walls.Rejection);
    }

    // The wall falls a step after the order is applied: paused in between, it still stands.
    [Fact]
    public void AnOrderApplied_WithTheWallStillStanding_CannotBeMarkedAgain()
    {
        _walls.Mark(new(12_000, 10_000), RadiusMm);
        _walls.Confirm();
        Publish(new CommandOutcome(FakeInbox.TicketOf(1), true, ReasonCode.None, 0));

        Assert.True(_walls.Mark(new(12_000, 10_000), RadiusMm));

        Assert.Empty(_walls.Marked);
    }

    [Fact]
    public void TextOf_AReasonSharedWithTheWorkOrders_HasTheirText()
    {
        (ReasonCode Reason, string Id)[] shared =
        [
            (WorkOrderRejections.BatterDoesNotLand, "batter_does_not_land"),
            (WorkOrderRejections.BuildingInFootprint, "building_in_footprint"),
            (WorkOrderRejections.HydraulicWork, "hydraulic_work"),
            (WorkOrderRejections.OverlapsWorkOrder, "overlaps_work_order"),
        ];

        Assert.All(shared, one => Assert.Equal(
            new TextKey("tools.terrain_reason." + one.Id), WallDemolitionController.TextOf(one.Reason)));
    }

    [Fact]
    public void TextOf_EachReasonOfADemolition_HasItsOwnText()
    {
        Assert.Equal(
            new TextKey("tools.rejected.demolish.no_such_wall"),
            WallDemolitionController.TextOf(DemolishWallRejections.NoSuchWall));
        Assert.Equal(
            new TextKey("tools.rejected.demolish.unfinished"),
            WallDemolitionController.TextOf(DemolishWallRejections.WallOrderUnfinished));
        Assert.Equal(
            new TextKey("tools.rejected.demolish.holds_another"),
            WallDemolitionController.TextOf(WorkOrderRejections.WallWithoutSupport));
        Assert.Equal(new TextKey("tools.rejected.withdrawn"), WallDemolitionController.TextOf(ReasonCode.None));
        Assert.Equal(new TextKey("tools.rejected.other"), WallDemolitionController.TextOf(new(9_999)));
    }

    private static ImmutableArray<StandingWall> Built(WallId wall, int zMm) =>
    [
        .. Enumerable.Range(5, 3).Select(x => new StandingWall(
            Shape.IndexOf(new(x, zMm / 2_000)), new(0), new(10), StepDirection.South)
        {
            Wall = wall,
            Line = new WallStretch(new(x * 2_000, zMm), new((x + 1) * 2_000, zMm)),
        }),
    ];

    private void TurnDown(long ticket, ReasonCode reason) =>
        Publish(new CommandOutcome(FakeInbox.TicketOf(ticket), false, reason, 0));

    private void Publish(params CommandOutcome[] outcomes) =>
        _world.Publish((publication, _) => _walls.PublicationApplied(publication), outcomes);
}
