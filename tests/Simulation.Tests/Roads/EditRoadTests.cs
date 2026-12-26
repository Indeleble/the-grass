using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 011: editing and dismantling the network.
public sealed class EditRoadTests
{
    private const int Width = 4_000;
    private const int Side = 128;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 200 * Metre;

    private static readonly Mm2 West = new(60_000, 100_000);
    private static readonly Mm2 Centre = new(100_000, 100_000);
    private static readonly Mm2 East = new(140_000, 100_000);
    private static readonly Mm2 South = new(100_000, 140_000);
    private static readonly Mm2 Moved = new(100_000, 94_000);

    // A dry river bed, a metre deep, running north to south between x = 90 m and x = 110 m.
    private static readonly Func<int, int, int> Bed = (x, _) => x is > 90_000 and < 110_000 ? -Metre : 0;

    // CA-45: an end, a node between two sections and a junction of three branches.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void MoveNode_ReplacesOnlyTheSectionsOfTheNode(int branches)
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var touching = new[] { West, East, South }.Take(branches)
            .Select(far => game.Built(game.Node(far), centre)).ToList();
        var elsewhere = game.Built(game.Node(new(60_000, 200_000)), game.Node(new(140_000, 200_000)));
        var untouched = game.HashOf(elsewhere);

        var outcome = game.Move(centre, Moved);

        Assert.True(outcome.Applied);
        var node = new RoadNodeId(outcome.ResultValue);
        Assert.Equal(Moved, game.Network.Node(node).Position);
        Assert.Equal(Centre, game.Network.Node(centre).Position);
        Assert.All(touching, id => Assert.Equal(RoadSectionState.BeingReplaced, game.StateOf(id)));
        var added = game.Network.SectionIds.Where(id => id.Value > elsewhere.Value).ToList();
        Assert.Equal(branches, added.Count);
        Assert.Equal(added, touching.Select(id => game.Network.ReplacementOf(id)!.Value));
        Assert.All(added, id =>
        {
            Assert.Equal(RoadSectionState.ConfirmedNotStarted, game.StateOf(id));
            Assert.Equal(node, game.Network.Section(id).End);
        });
        Assert.Equal(untouched, game.HashOf(elsewhere));
    }

    [Fact]
    public void MoveNode_TheReplacementKeepsTheRoadTheFarNodeAndTheWidth()
    {
        var game = new Game();
        var (west, centre) = (game.Node(West), game.Node(Centre));
        var old = game.Built(west, centre);

        game.Move(centre, Moved);

        var replacement = game.Network.Section(game.Network.ReplacementOf(old)!.Value);
        var original = game.Network.Section(old);
        Assert.Equal(original.Road, replacement.Road);
        Assert.Equal(west, replacement.Start);
        Assert.Equal(original.WidthMm, replacement.WidthMm);
        Assert.Equal(original.TypeId, replacement.TypeId);
    }

    [Fact]
    public void MoveNode_TheStartOfASection_MovesThatEnd()
    {
        var game = new Game();
        var (centre, east) = (game.Node(Centre), game.Node(East));
        var old = game.Built(centre, east);

        var outcome = game.Move(centre, Moved);

        var replacement = game.Network.Section(game.Network.ReplacementOf(old)!.Value);
        Assert.Equal(outcome.ResultValue, replacement.Start.Value);
        Assert.Equal(east, replacement.End);
    }

    [Fact]
    public void MoveNode_WithTheFingerprintOfAnotherState_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        game.Built(game.Node(West), centre);
        var before = game.StateHash();

        var outcome = game.Send(new MoveNodeCommand(centre, Moved, new PlanFingerprint(1)));

        Assert.False(outcome.Applied);
        Assert.Equal(RejectionReasons.ResultChanged, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    // Beside another road without a common node, off the map, and onto a node of another road.
    [Theory]
    [InlineData(100_000, 197_000)]
    [InlineData(100_000, 300_000)]
    [InlineData(140_000, 200_000)]
    public void MoveNode_WhereItCannotBeBuilt_IsRejectedAndNothingChanges(int x, int z)
    {
        var game = new Game();
        var centre = game.Node(Centre);
        game.Built(game.Node(West), centre);
        game.Built(game.Node(new(60_000, 200_000)), game.Node(new(140_000, 200_000)));
        var before = game.StateHash();

        var outcome = game.Move(centre, new(x, z));

        Assert.False(outcome.Applied);
        Assert.Equal(EditRoadRejections.NotBuildable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void MoveNode_ToWhereItAlreadyIs_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        game.Built(game.Node(West), centre);
        var before = game.StateHash();

        var outcome = game.Move(centre, Centre);

        Assert.False(outcome.Applied);
        Assert.Equal(EditRoadRejections.NotBuildable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void MoveNode_ANodeWithoutSections_IsRejected()
    {
        var game = new Game();
        var alone = game.Node(Centre);

        var outcome = game.Send(new MoveNodeCommand(alone, Moved, new PlanFingerprint(1)));

        Assert.Equal(EditRoadRejections.NoSuchTarget, outcome.Reason);
    }

    [Fact]
    public void MoveNode_ANodeThatDoesNotExist_IsRejected()
    {
        var game = new Game();

        var outcome = game.Send(new MoveNodeCommand(new RoadNodeId(99), Moved, new PlanFingerprint(1)));

        Assert.Equal(EditRoadRejections.NoSuchTarget, outcome.Reason);
    }

    [Fact]
    public void MoveNode_OfASectionAlreadyBeingReplaced_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        game.Built(game.Node(West), centre);
        game.Move(centre, Moved);
        var before = game.StateHash();

        var outcome = game.Send(new MoveNodeCommand(centre, new(100_000, 106_000), new PlanFingerprint(1)));

        Assert.Equal(EditRoadRejections.NotEditable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    // The order of a section that has begun closes (terraforming rule 12).
    [Fact]
    public void MoveNode_OfASectionUnderConstruction_CancelsItAndGivesUpItsOrder()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var begun = game.UnderConstruction(game.Node(West), centre, out var order);

        var outcome = game.Move(centre, Moved);

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(begun));
        Assert.Equal([order.Value], game.Orders.Cancelled);
    }

    [Fact]
    public void MoveNode_OfASectionWhoseOrderCannotBeGivenUp_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        game.UnderConstruction(game.Node(West), centre, out var order);
        game.Orders.States[order.Value] = WorkOrderState.Blocked;
        var before = game.StateHash();

        var outcome = game.Send(new MoveNodeCommand(centre, Moved, new PlanFingerprint(1)));

        Assert.Equal(EditRoadRejections.NotEditable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void MoveNode_OfAReplacementNotBuiltYet_HandsTheReplacementOver()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        var first = new RoadNodeId(game.Move(centre, Moved).ResultValue);
        var replaced = game.Network.ReplacementOf(old)!.Value;

        var outcome = game.Move(first, new(100_000, 106_000));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(replaced));
        Assert.Equal(RoadSectionState.BeingReplaced, game.StateOf(old));
        var second = game.Network.ReplacementOf(old)!.Value;
        Assert.NotEqual(replaced, second);
        Assert.Equal(outcome.ResultValue, game.Network.Section(second).End.Value);
    }

    [Fact]
    public void MoveNode_ThatAdjustsTheGround_AsksAnOrderInTheGroupOfTheRoad()
    {
        var game = new Game(Bed);
        var (west, east) = (game.Node(new(76_000, 100_000)), game.Node(new(124_000, 100_000)));
        var old = game.Built(west, east, RoadProfileMode.FixedGrade);

        var outcome = game.Move(east, new(124_000, 106_000));

        Assert.True(outcome.Applied);
        var (group, order) = Assert.Single(game.Orders.Created);
        Assert.Equal(new RoadGroupId(game.Network.Section(old).Road.Value), group);
        Assert.Equal(order, game.Network.WorkOrderOf(game.Network.ReplacementOf(old)!.Value));
    }

    // CA-23b: the old section stays in the network, walked as built, until the new one is built.
    [Fact]
    public void AReplacedSection_StaysUntilItsReplacementIsBuilt()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        game.Move(centre, Moved);
        var replacement = game.Network.ReplacementOf(old)!.Value;

        game.Network.Transition(replacement, RoadSectionState.UnderConstruction);
        Assert.Equal(RoadSectionState.BeingReplaced, game.StateOf(old));
        Assert.Contains(old, game.Network.SectionsNear(West, Centre));

        game.Network.Transition(replacement, RoadSectionState.Built);

        Assert.Equal(RoadSectionState.Replaced, game.StateOf(old));
        Assert.DoesNotContain(old, game.Network.SectionsNear(West, Centre));
    }

    // CA-76: through roads.cancel, with the order of the new works begun.
    [Fact]
    public void CancellingTheNewWorks_ReturnsTheSectionToBuilt()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        game.Move(centre, Moved);
        var replacement = game.Network.ReplacementOf(old)!.Value;
        var order = game.Begin(replacement);

        var outcome = game.Send(new CancelRoadCommand(game.Network.Section(old).Road));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Built, game.StateOf(old));
        Assert.Null(game.Network.ReplacementOf(old));
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(replacement));
        Assert.Equal([order.Value], game.Orders.Cancelled);
    }

    // CA-76b, cut before the edit and cut or reopened while being replaced.
    [Theory]
    [InlineData(true, true, RoadSectionState.Cut)]
    [InlineData(false, true, RoadSectionState.Cut)]
    [InlineData(true, false, RoadSectionState.Built)]
    public void CancellingTheNewWorks_ReturnsTheSectionAsTheWaterHasIt(
        bool cutBefore, bool cutAfter, RoadSectionState expected)
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        if (cutBefore)
        {
            game.Network.Transition(old, RoadSectionState.Cut);
        }

        game.Move(centre, Moved);
        game.Network.SetWaterCut(old, cutAfter);

        game.Network.Transition(game.Network.ReplacementOf(old)!.Value, RoadSectionState.Cancelled);

        Assert.Equal(expected, game.StateOf(old));
    }

    [Fact]
    public void SplittingASectionBeingReplaced_KeepsItsReplacementInBothParts()
    {
        var game = new Game();
        var (west, centre) = (game.Node(West), game.Node(Centre));
        var old = game.Built(west, centre);
        game.Move(centre, Moved);
        var replacement = game.Network.ReplacementOf(old)!.Value;
        var middle = game.Node(new(80_000, 100_000));
        var road = game.Network.Section(old).Road;

        var parts = game.Network.Split(old, [Game.Draft(game, road, west, middle), Game.Draft(game, road, middle, centre)]);

        Assert.All(parts, part => Assert.Equal(replacement, game.Network.ReplacementOf(part)));
        game.Network.Transition(replacement, RoadSectionState.Cancelled);
        Assert.All(parts, part => Assert.Equal(RoadSectionState.Built, game.StateOf(part)));
    }

    [Fact]
    public void TheExport_SaysWhichSectionReplacesWhich()
    {
        var linked = new Game();
        var centre = linked.Node(Centre);
        linked.Built(linked.Node(West), centre);
        linked.Move(centre, Moved);

        var unlinked = new Game();
        var (other, west) = (unlinked.Node(Centre), unlinked.Node(West));
        var old = unlinked.Built(west, other);
        var moved = unlinked.Node(Moved);
        unlinked.Network.AddSection(Game.Draft(unlinked, unlinked.Network.Section(old).Road, west, moved));
        unlinked.Network.Transition(old, RoadSectionState.BeingReplaced);

        Assert.NotEqual(unlinked.StateHash(), linked.StateHash());
    }

    // CA-46.
    [Fact]
    public void SplitSection_AddsANodeAndTwoBuiltParts_AndChangesNoOtherSection()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var divided = game.Built(game.Node(West), centre);
        var other = game.Built(centre, game.Node(East));
        var untouched = game.HashOf(other);

        var outcome = game.Send(new SplitSectionCommand(divided, new(80_000, 101_000)));

        Assert.True(outcome.Applied);
        var node = new RoadNodeId(outcome.ResultValue);
        Assert.Equal(new Mm2(80_000, 100_000), game.Network.Node(node).Position);
        Assert.Equal(RoadSectionState.Split, game.StateOf(divided));
        var parts = game.Network.SectionIds.Where(id => id.Value > other.Value).Select(game.Network.Section).ToList();
        Assert.Equal(2, parts.Count);
        Assert.All(parts, part => Assert.Equal(RoadSectionState.Built, part.Condition.State));
        Assert.Equal(node, parts[0].End);
        Assert.Equal(node, parts[1].Start);
        Assert.Equal(untouched, game.HashOf(other));
    }

    // CA-H057-2: a stroke that comes back onto itself, C→A→B→A→D or C→A→B→E→D with E between A and B, split
    // where it passes twice keeps every vertex in its two parts, where the stroke walks.
    [Theory]
    [MemberData(nameof(TurningBackCuts))]
    public void SplitSection_WhereAStrokeTurnsBackOntoItself_KeepsEveryVertexInItsParts(Mm2[] stroke, Mm2 cut)
    {
        var game = new Game();
        var divided = game.Laid(stroke);

        var outcome = game.Send(new SplitSectionCommand(divided, cut));

        Assert.True(outcome.Applied);
        var parts = game.Network.SectionIds.Where(id => id.Value > divided.Value).Select(game.Network.Axis).ToList();
        Assert.Equal(2, parts.Count);
        Assert.Equal([.. stroke[..2], cut, .. stroke[2..]], [.. parts[0].ToArray(), .. parts[1].ToArray()[1..]]);
    }

    public static TheoryData<Mm2[], Mm2> TurningBackCuts => new()
    {
        { [new(80_000, 100_000), Centre, new(110_000, 100_000), Centre, new(100_000, 120_000)], new(105_000, 100_000) },
        {
            [new(80_000, 100_000), Centre, new(110_000, 100_000), new(104_000, 100_000), new(104_000, 120_000)],
            new(107_000, 100_000)
        },
    };

    // CA-H031-2: on a fixed grade the height of the section there is the linear one.
    [Fact]
    public void SplitSection_OnAFixedGrade_TheNodeTakesTheLinearHeight()
    {
        var game = new Game();
        var divided = game.Built(
            game.Node(West, Ground), game.Node(Centre, Ground + 4_000), RoadProfileMode.FixedGrade);

        var outcome = game.Send(new SplitSectionCommand(divided, new(70_000, 100_000)));

        Assert.Equal(Ground + 1_000, game.Network.Node(new RoadNodeId(outcome.ResultValue)).HeightTenthMm);
    }

    // CA-H057-3: on a fixed grade that ends where it first passed, C→A→B→F with F between C and A, the length of
    // the section is the one walked, 50 m, not the 10 m to where its end is first passed.
    [Fact]
    public void SplitSection_OnAFixedGradeThatEndsWhereItFirstPassed_TheNodeTakesTheHeightOfTheWalkedLength()
    {
        var game = new Game();
        Mm2[] stroke = [new(80_000, 100_000), Centre, new(110_000, 100_000), new(90_000, 100_000)];
        var divided = game.Laid(stroke, RoadProfileMode.FixedGrade, endHeight: Ground + 5_000);

        var outcome = game.Send(new SplitSectionCommand(divided, new(105_000, 100_000)));

        Assert.True(outcome.Applied);
        Assert.Equal(Ground + 2_500, game.Network.Node(new RoadNodeId(outcome.ResultValue)).HeightTenthMm);
    }

    // The ridge of 3 m the review found: a section of 40 m with both ends on the same height crosses it.
    private static readonly Func<int, int, int> Ridge =
        (x, _) => Math.Max(0, 3 * Metre - (Math.Abs(x - 80_000) * 3 * Metre / 10_000));

    // CA-H031-1: following the terrain, the node is born at the height of the profile there.
    [Fact]
    public void SplitSection_OnASectionFollowingTheTerrain_TheNodeTakesTheHeightOfTheProfile()
    {
        var game = new Game(Ridge);
        var divided = game.Built(game.Node(West), game.Node(Centre));

        var outcome = game.Send(new SplitSectionCommand(divided, new(80_000, 100_000)));

        var height = game.Network.Node(new RoadNodeId(outcome.ResultValue)).HeightTenthMm;
        Assert.InRange(height, Ground + (2 * Metre), Ground + (3 * Metre));
    }

    // A ridge with a flat crest of 8 m: the smoothing of the profile does not shave it, so the node stays within the
    // adjustment allowed from the ground that a joined road crosses.
    private static readonly Func<int, int, int> FlatCrest = (x, _) =>
        Math.Clamp(3 * Metre - ((Math.Abs(x - 80_000) - 4_000) * 3 * Metre / 6_000), 0, 3 * Metre);

    // CA-H031-3: the node stays on the ground and a road joined to it asks for no adjustment.
    [Fact]
    public void SplitSection_AtTheCrestOfARidge_TheNodeIsOnTheGroundAndAJoinNeedsNoAdjustment()
    {
        var game = new Game(FlatCrest);
        var divided = game.Built(game.Node(West), game.Node(Centre));
        var outcome = game.Send(new SplitSectionCommand(divided, new(80_000, 100_000)));
        var node = new RoadNodeId(outcome.ResultValue);
        var join = new RoadPlan([new RoadPlanSection(
            new Stroke([new(new(80_000, 70_000)), new(new(80_000, 100_000), new Anchor(AnchorKind.Node, node.Value))],
                [default(Primitive)]),
            Width)]);

        var evaluation = game.Preview(join);

        var part = Assert.Single(evaluation.Parts);
        Assert.DoesNotContain(part.Reasons, reason => reason.Code == RoadPlanReasons.TerrainAdjustment);
        Assert.NotEqual(PlanPartClass.NotBuildable, part.Class);
        Assert.InRange(game.Network.Node(node).HeightTenthMm, Ground + (2 * Metre), Ground + (3 * Metre));
    }

    // Cross with story 030: the two parts of a split are built sections, so a join to the new node is not refused as
    // a road being replaced.
    [Fact]
    public void SplitSection_ThenJoinToTheNewNode_TheJoinIsNotRefusedAsARoadBeingReplaced()
    {
        var game = new Game(FlatCrest);
        var divided = game.Built(game.Node(West), game.Node(Centre));
        var node = new RoadNodeId(game.Send(new SplitSectionCommand(divided, new(80_000, 100_000))).ResultValue);
        var join = new RoadPlan([new RoadPlanSection(
            new Stroke([new(new(80_000, 70_000)), new(new(80_000, 100_000), new Anchor(AnchorKind.Node, node.Value))],
                [default(Primitive)]),
            Width)]);

        var part = Assert.Single(game.Preview(join).Parts);

        Assert.DoesNotContain(part.Reasons, reason => reason.Code == RoadPlanReasons.RoadBeingReplaced);
        Assert.NotEqual(PlanPartClass.NotBuildable, part.Class);
    }

    // The node spacing of data/ is 2 m and the road is 4 m wide.
    [Theory]
    [InlineData(61_999, 100_000)]
    [InlineData(98_001, 100_000)]
    [InlineData(80_000, 102_001)]
    public void SplitSection_TooCloseToANodeOrOffTheRoad_IsRejectedAndNothingChanges(int x, int z)
    {
        var game = new Game();
        var divided = game.Built(game.Node(West), game.Node(Centre));
        var before = game.StateHash();

        var outcome = game.Send(new SplitSectionCommand(divided, new(x, z)));

        Assert.False(outcome.Applied);
        Assert.Equal(EditRoadRejections.NotBuildable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Theory]
    [InlineData(62_000, 100_000)]
    [InlineData(98_000, 100_000)]
    [InlineData(80_000, 102_000)]
    public void SplitSection_AtTheLimits_IsApplied(int x, int z)
    {
        var game = new Game();
        var divided = game.Built(game.Node(West), game.Node(Centre));

        Assert.True(game.Send(new SplitSectionCommand(divided, new(x, z))).Applied);
    }

    // Its order cannot be split in two (D78).
    [Fact]
    public void SplitSection_WhoseWorksAreNotOver_IsRejected()
    {
        var game = new Game();
        var section = game.UnderConstruction(game.Node(West), game.Node(Centre), out _);
        var before = game.StateHash();

        var outcome = game.Send(new SplitSectionCommand(section, new(80_000, 100_000)));

        Assert.Equal(EditRoadRejections.NotEditable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    // Nothing joins a footbridge on its deck (roads rule 9).
    [Fact]
    public void SplitSection_OfAFootbridge_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var footbridge = game.Built(game.Node(West), game.Node(Centre), typeId: Game.FootbridgeType);
        var before = game.StateHash();

        var outcome = game.Send(new SplitSectionCommand(footbridge, new(80_000, 100_000)));

        Assert.Equal(EditRoadRejections.NotEditable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void SplitSection_ThatDoesNotExistOrIsOver_IsRejected()
    {
        var game = new Game();
        var over = game.Built(game.Node(West), game.Node(Centre));
        game.Network.Transition(over, RoadSectionState.Dismantled);

        Assert.Equal(
            EditRoadRejections.NoSuchTarget, game.Send(new SplitSectionCommand(over, new(80_000, 100_000))).Reason);
        Assert.Equal(
            EditRoadRejections.NoSuchTarget,
            game.Send(new SplitSectionCommand(new RoadSectionId(99), new(80_000, 100_000))).Reason);
    }

    // CA-46, and dismantling takes the surface away.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DeleteSegment_OfABuiltOrCutSection_DismantlesItAndChangesNoOtherSection(bool isCut)
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var deleted = game.Built(game.Node(West), centre);
        if (isCut)
        {
            game.Network.Transition(deleted, RoadSectionState.Cut);
        }

        var other = game.Built(centre, game.Node(East));
        var untouched = game.HashOf(other);

        var outcome = game.Send(new DeleteSegmentCommand(deleted));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Dismantled, game.StateOf(deleted));
        Assert.DoesNotContain(deleted, game.Network.SectionsNear(West, East));
        Assert.Equal(2, game.Network.SectionIds.Count);
        Assert.Equal(untouched, game.HashOf(other));
    }

    [Fact]
    public void DeleteSegment_UnderConstruction_CancelsItAndGivesUpItsOrder()
    {
        var game = new Game();
        var section = game.UnderConstruction(game.Node(West), game.Node(Centre), out var order);

        var outcome = game.Send(new DeleteSegmentCommand(section));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(section));
        Assert.Equal([order.Value], game.Orders.Cancelled);
    }

    [Theory]
    [InlineData(WorkOrderState.Finished)]
    [InlineData(WorkOrderState.Cancelled)]
    public void DeleteSegment_WhoseOrderIsOver_CancelsItAndLeavesTheOrder(WorkOrderState state)
    {
        var game = new Game();
        var section = game.UnderConstruction(game.Node(West), game.Node(Centre), out var order);
        game.Orders.States[order.Value] = state;

        var outcome = game.Send(new DeleteSegmentCommand(section));

        Assert.True(outcome.Applied);
        Assert.Empty(game.Orders.Cancelled);
    }

    // CA-78, the road.
    [Fact]
    public void DeleteSegment_BeingReplaced_DismantlesItAndCancelsItsNewWorks()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        game.Move(centre, Moved);
        var replacement = game.Network.ReplacementOf(old)!.Value;
        var order = game.Begin(replacement);

        var outcome = game.Send(new DeleteSegmentCommand(old));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Dismantled, game.StateOf(old));
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(replacement));
        Assert.Equal([order.Value], game.Orders.Cancelled);
    }

    [Fact]
    public void DeleteSegment_BeingReplacedByWorksThatCannotBeGivenUp_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        game.Move(centre, Moved);
        var order = game.Begin(game.Network.ReplacementOf(old)!.Value);
        game.Orders.States[order.Value] = WorkOrderState.Blocked;
        var before = game.StateHash();

        var outcome = game.Send(new DeleteSegmentCommand(old));

        Assert.Equal(EditRoadRejections.NotEditable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void DeleteSegment_OfTheReplacement_ReturnsTheSectionToBuilt()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        game.Move(centre, Moved);

        var outcome = game.Send(new DeleteSegmentCommand(game.Network.ReplacementOf(old)!.Value));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Built, game.StateOf(old));
    }

    // Dismantling a finished footbridge is works of its own, out of this story.
    [Fact]
    public void DeleteSegment_OfAFinishedFootbridge_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var footbridge = game.Built(game.Node(West), game.Node(Centre), typeId: Game.FootbridgeType);
        var before = game.StateHash();

        var outcome = game.Send(new DeleteSegmentCommand(footbridge));

        Assert.Equal(EditRoadRejections.NotEditable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void DeleteSegment_ThatDoesNotExist_IsRejected()
    {
        var game = new Game();

        var outcome = game.Send(new DeleteSegmentCommand(new RoadSectionId(99)));

        Assert.Equal(EditRoadRejections.NoSuchTarget, outcome.Reason);
    }

    [Fact]
    public void Dismantle_EndsEverySectionOfTheRoad_AndNoneOfAnother()
    {
        var game = new Game();
        var (west, centre, east) = (game.Node(West), game.Node(Centre), game.Node(East));
        var built = game.Built(west, centre);
        var road = game.Network.Section(built).Road;
        var begun = game.UnderConstruction(centre, east, out var order, road);
        var other = game.Built(game.Node(new(60_000, 200_000)), game.Node(new(140_000, 200_000)));
        var untouched = game.HashOf(other);

        var outcome = game.Send(new DismantleRoadCommand(road));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Dismantled, game.StateOf(built));
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(begun));
        Assert.Equal([order.Value], game.Orders.Cancelled);
        Assert.Equal(untouched, game.HashOf(other));
    }

    [Fact]
    public void Dismantle_ARoadBeingReplaced_DismantlesTheOldAndCancelsTheNew()
    {
        var game = new Game();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        game.Move(centre, Moved);
        var replacement = game.Network.ReplacementOf(old)!.Value;

        var outcome = game.Send(new DismantleRoadCommand(game.Network.Section(old).Road));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Dismantled, game.StateOf(old));
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(replacement));
    }

    [Fact]
    public void Dismantle_WithOneSectionThatCannotBeEnded_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var (west, centre, east) = (game.Node(West), game.Node(Centre), game.Node(East));
        var built = game.Built(west, centre);
        var road = game.Network.Section(built).Road;
        game.UnderConstruction(centre, east, out var order, road);
        game.Orders.States[order.Value] = WorkOrderState.Blocked;
        var before = game.StateHash();

        var outcome = game.Send(new DismantleRoadCommand(road));

        Assert.Equal(EditRoadRejections.NotEditable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void Dismantle_ARoadWithNothingLeft_IsRejected()
    {
        var game = new Game();
        var section = game.Built(game.Node(West), game.Node(Centre));
        game.Network.Transition(section, RoadSectionState.Dismantled);

        var outcome = game.Send(new DismantleRoadCommand(game.Network.Section(section).Road));

        Assert.Equal(EditRoadRejections.NoSuchTarget, outcome.Reason);
    }

    [Fact]
    public void Codecs_ReadBackWhatTheyWrite()
    {
        var types = new CommandTypeRegistry();
        EditRoads.Register(types);
        var codecs = new CommandCodecs(types);
        EditRoadCodecs.AddTo(codecs);

        AssertReadsBack(codecs, new MoveNodeCommand(new RoadNodeId(7), Moved, new PlanFingerprint(42)));
        AssertReadsBack(codecs, new SplitSectionCommand(new RoadSectionId(3), West));
        AssertReadsBack(codecs, new DeleteSegmentCommand(new RoadSectionId(5)));
        AssertReadsBack(codecs, new DismantleRoadCommand(new RoadId(2)));
    }

    [Fact]
    public void Register_DeclaresTheFourCommands()
    {
        var types = new CommandTypeRegistry();

        EditRoads.Register(types);

        Assert.Equal(
            ["roads.delete_segment", "roads.dismantle", "roads.move_node", "roads.split_section"],
            types.Registrations.Select(command => command.Declaration.TextId).Order(StringComparer.Ordinal));
    }

    private static void AssertReadsBack<T>(CommandCodecs codecs, T command)
        where T : struct, ICommand<RoadNetwork>
    {
        var writer = new CanonicalWriter();
        codecs.Write(in command, writer);
        Assert.Equal(command, (T)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray())));
    }

    private sealed class FakeOrders : IRoadWorkOrders
    {
        public Dictionary<long, WorkOrderState> States { get; } = [];

        public List<long> Cancelled { get; } = [];

        public List<(RoadGroupId Group, WorkOrderId Order)> Created { get; } = [];

        public WorkOrderId Add(WorkOrderState state)
        {
            var order = new WorkOrderId(States.Count + 1);
            States[order.Value] = state;
            return order;
        }

        public WorkOrderEvaluation Evaluate(
            RoadGroupId group,
            ReadOnlySpan<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) =>
            new(ReasonCode.None, [], [new SegmentDefinition(SegmentTask.Cut, new Duration(1_000))], []);

        public WorkOrderId Create(
            RoadGroupId group,
            ImmutableArray<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default)
        {
            var order = Add(WorkOrderState.ConfirmedNotStarted);
            Created.Add((group, order));
            return order;
        }

        public bool TryGetState(WorkOrderId order, out WorkOrderState state) =>
            States.TryGetValue(order.Value, out state);

        public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
            throw new NotSupportedException();

        public bool CanCancel(WorkOrderId order) =>
            States.TryGetValue(order.Value, out var state)
            && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;

        public void Cancel(WorkOrderId order)
        {
            Cancelled.Add(order.Value);
            States[order.Value] = WorkOrderState.Cancelled;
        }

        public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip) =>
            throw new NotSupportedException();

        public bool CanReplace(ImmutableArray<WorkOrderId> givenUp, IReadOnlyList<RoadOrderRequest> requests) =>
            throw new NotSupportedException();
    }

    private sealed class Game
    {
        public const int FootbridgeType = 1;

        private readonly TerrainGrid _terrain;
        private readonly CommandQueue _queue;
        private readonly MoveNodeHandler _move;
        private long _sent;

        public Game(Func<int, int, int>? heightAt = null)
        {
            _terrain = Terrain(heightAt ?? ((_, _) => 0));
            var data = RoadRulesOfData.Rules;
            var rules = new RoadPlanRules(
                data.MaxRoadWidthMm, data.JunctionShape, data.JunctionLimits, data.Elevation, data.Types,
                data.SurfaceWorkPerM2)
            {
                Footbridge = new(FootbridgeType, 8_000, 3_000, 2_000, default!),
            };

            var types = new CommandTypeRegistry();
            EditRoads.Register(types);
            CancelRoads.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _move = new MoveNodeHandler(Network, Orders, _terrain, rules);
            _queue.RegisterHandler(_move);
            _queue.RegisterHandler(new SplitSectionHandler(Network, _terrain, rules));
            _queue.RegisterHandler(new DeleteSegmentHandler(Network, Orders, rules));
            _queue.RegisterHandler(new DismantleRoadHandler(Network, Orders, rules));
            _queue.RegisterHandler(new CancelRoadHandler(Network, Orders));
        }

        public RoadNetwork Network { get; } = new(4, 4, 64_000);

        public FakeOrders Orders { get; } = new();

        public PlanEvaluation Preview(RoadPlan plan)
        {
            var evaluation = new PlanEvaluation();
            new RoadPlanEvaluator(RoadRulesOfData.Rules)
                .Evaluate(plan, new RoadStateReaders(Network, _terrain, Orders), evaluation);
            return evaluation;
        }

        public static RoadSectionDraft Draft(
            Game game, RoadId road, RoadNodeId start, RoadNodeId end,
            RoadProfileMode profile = RoadProfileMode.FollowTerrain, int typeId = 0)
        {
            var (from, to) = (game.Network.Node(start), game.Network.Node(end));
            var isFixed = profile == RoadProfileMode.FixedGrade;
            var stroke = new Stroke(
                [
                    new(from.Position, default, isFixed ? from.HeightTenthMm : null),
                    new(to.Position, default, isFixed ? to.HeightTenthMm : null),
                ],
                [default(Primitive)]);

            return new(road, start, end, typeId, Width, RoadPlanMode.Straight, profile, stroke);
        }

        public RoadNodeId Node(Mm2 position, int heightTenthMm = Ground) => Network.AddNode(position, heightTenthMm);

        public RoadSectionId Built(
            RoadNodeId start, RoadNodeId end, RoadProfileMode profile = RoadProfileMode.FollowTerrain, int typeId = 0)
        {
            var id = Network.AddSection(Draft(this, Network.AddRoad(), start, end, profile, typeId));
            Network.Transition(id, RoadSectionState.UnderConstruction);
            Network.Transition(id, RoadSectionState.Built);
            return id;
        }

        // A built section straight between each two points, on a road of its own.
        public RoadSectionId Laid(
            Mm2[] points, RoadProfileMode profile = RoadProfileMode.FollowTerrain, int endHeight = Ground)
        {
            int? HeightOf(int i) =>
                profile != RoadProfileMode.FixedGrade ? null : i == 0 ? Ground : i == points.Length - 1 ? endHeight : null;
            var stroke = new Stroke(
                [.. points.Select((point, i) => new StrokePoint(point, default, HeightOf(i)))],
                new Primitive[points.Length - 1]);
            var id = Network.AddSection(new(
                Network.AddRoad(), Node(points[0]), Node(points[^1], endHeight), 0, Width, RoadPlanMode.Straight,
                profile, stroke));
            Network.Transition(id, RoadSectionState.UnderConstruction);
            Network.Transition(id, RoadSectionState.Built);
            return id;
        }

        public RoadSectionId UnderConstruction(
            RoadNodeId start, RoadNodeId end, out WorkOrderId order, RoadId? road = null)
        {
            var id = Network.AddSection(Draft(this, road ?? Network.AddRoad(), start, end));
            order = Begin(id);
            return id;
        }

        public WorkOrderId Begin(RoadSectionId id)
        {
            Network.Transition(id, RoadSectionState.UnderConstruction);
            var order = Orders.Add(WorkOrderState.Started);
            Network.RememberWorkOrder(id, order);
            return order;
        }

        public RoadSectionState StateOf(RoadSectionId id) => Network.Section(id).Condition.State;

        // What a player does: look at the edit and confirm what was seen.
        public CommandOutcome Move(RoadNodeId node, Mm2 to) =>
            Send(new MoveNodeCommand(node, to, _move.Preview(node, to).Fingerprint()));

        public CommandOutcome Send<T>(T command)
            where T : struct, ICommand<RoadNetwork>
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            _queue.Enqueue(ticket, command);
            _queue.ApplyPending(_sent);

            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        // What the network says of one section and of its nodes.
        public ulong HashOf(RoadSectionId id)
        {
            var writer = new CanonicalWriter();
            var section = Network.Section(id);
            writer.Write(section.Road.Value);
            writer.Write(section.WidthMm);
            writer.Write((byte)section.Condition.State);
            foreach (var node in new[] { section.Start, section.End })
            {
                writer.Write(node.Value);
                writer.Write(Network.Node(node).Position.X);
                writer.Write(Network.Node(node).Position.Z);
                writer.Write(Network.Node(node).HeightTenthMm);
            }

            foreach (var vertex in Network.Axis(id).Span)
            {
                writer.Write(vertex.X);
                writer.Write(vertex.Z);
            }

            writer.Write(Network.WorkOrderOf(id)?.Value ?? 0);
            return writer.ComputeHash();
        }

        public ulong StateHash()
        {
            var writer = new CanonicalWriter();
            Network.WriteState(writer, new RoadTypes());
            foreach (var (order, state) in Orders.States)
            {
                writer.Write(order);
                writer.Write((byte)state);
            }

            return writer.ComputeHash();
        }

        private static TerrainGrid Terrain(Func<int, int, int> heightAt)
        {
            const int CellMm = 2_000;
            var shape = new GridShape(Side, Side, chunkSideCells: 32);
            var surface = Enumerable.Range(0, shape.CellCount)
                .Select(cell => Ground + heightAt(
                    (cell % Side * CellMm) + (CellMm / 2), (cell / Side * CellMm) + (CellMm / 2)))
                .ToArray();

            return new TerrainGrid(new InitialTerrain
            {
                Shape = shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[shape.CellCount],
                BottomSubstrate = new byte[shape.CellCount],
                BottomTop = surface.Select(level => level - (10 * Metre)).ToArray(),
                Occupancy = new byte[shape.CellCount],
            });
        }
    }

    private sealed class RoadTypes : IContentTable<int>
    {
        public int Count => 2;

        public bool Contains(int id) => id is 0 or 1;

        public int IdOf(string textId) => 0;

        public int Get(int id) => id;

        public string TextIdOf(int id) => id == 0 ? "dirt_road" : "footbridge";

        public string OriginOf(int id) => "base";
    }
}
