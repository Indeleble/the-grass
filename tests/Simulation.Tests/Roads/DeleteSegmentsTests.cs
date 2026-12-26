using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>Story herramientas-de-trazado 137: several sections go in one command, all or none.</summary>
public sealed class DeleteSegmentsTests
{
    private const long Missing = 99;

    private static readonly Mm2 West = new(60_000, 100_000);
    private static readonly Mm2 Centre = new(100_000, 100_000);
    private static readonly Mm2 East = new(140_000, 100_000);
    private static readonly Mm2 South = new(100_000, 140_000);
    private static readonly Mm2 Moved = new(100_000, 94_000);

    // CA-H137-1
    [Fact]
    public void DeleteSegments_TheThreeOfAJunction_EndsEachAsItWas()
    {
        var game = new EditRoadGame();
        var centre = game.Node(Centre);
        var built = game.Built(game.Node(West), centre);
        var cut = game.Built(centre, game.Node(East));
        game.Network.Transition(cut, RoadSectionState.Cut);
        var begun = game.UnderConstruction(centre, game.Node(South), out var order);

        var outcome = Delete(game, built, cut, begun);

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Dismantled, game.StateOf(built));
        Assert.Equal(RoadSectionState.Dismantled, game.StateOf(cut));
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(begun));
        Assert.Equal([order.Value], game.Orders.Cancelled);
        Assert.Empty(game.Orders.Created);
    }

    // CA-H137-2
    [Theory]
    [InlineData(Obstacle.Dismantling)]
    [InlineData(Obstacle.Footbridge)]
    [InlineData(Obstacle.FootbridgeBeingReplaced)]
    [InlineData(Obstacle.BlockedOrder)]
    [InlineData(Obstacle.ReplacementWithABlockedOrder)]
    public void DeleteSegments_WithOneThatCannotEnd_IsRejectedAndNothingChanges(Obstacle obstacle)
    {
        var game = new EditRoadGame();
        var before = game.Built(game.Node(West), game.Node(South));
        var kept = Add(game, obstacle);
        var after = game.Built(game.Node(South), game.Node(East));

        AssertRejected(game, EditRoadRejections.NotEditable, before, kept, after);
    }

    // CA-H137-2: what does not exist or is over prevails over what cannot end, wherever each one is.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void DeleteSegments_WithOneThatIsNotThere_IsRejectedAndNothingChanges(bool isOver, bool hasOneThatCannotEnd)
    {
        var game = new EditRoadGame();
        var over = game.Built(game.Node(West), game.Node(South));
        game.Network.Transition(over, RoadSectionState.Dismantled);
        var other = hasOneThatCannotEnd
            ? Add(game, Obstacle.BlockedOrder)
            : game.Built(game.Node(West), game.Node(Centre));

        AssertRejected(
            game, EditRoadRejections.NoSuchTarget, isOver ? [over, other] : [other, new RoadSectionId(Missing)]);
    }

    // CA-H137-3
    [Fact]
    public void DeleteSegments_OneBeingReplaced_IsTheSameWithItsNewWorksAndWithoutThem()
    {
        var (alone, both) = (BeingReplaced(), BeingReplaced());

        Assert.True(Delete(alone.Game, alone.Old).Applied);
        Assert.True(Delete(both.Game, both.Old, both.Works).Applied);

        Assert.Equal(RoadSectionState.Dismantled, both.Game.StateOf(both.Old));
        Assert.Equal(RoadSectionState.Cancelled, both.Game.StateOf(both.Works));
        Assert.Equal([both.Order.Value], both.Game.Orders.Cancelled);
        AssertSame(alone.Game, both.Game);
    }

    // CA-H137-3
    [Theory]
    [InlineData(false, RoadSectionState.Built)]
    [InlineData(true, RoadSectionState.Cut)]
    public void DeleteSegments_OnlyTheNewWorks_GivesTheOldOneBack(bool isCut, RoadSectionState expected)
    {
        var (game, old, works, order) = BeingReplaced();
        game.Network.SetWaterCut(old, isCut);

        Assert.True(Delete(game, works).Applied);

        Assert.Equal(expected, game.StateOf(old));
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(works));
        Assert.Equal([order.Value], game.Orders.Cancelled);
    }

    // CA-H137-3b: the works come first in the list, and give the parts back before they end.
    [Fact]
    public void DeleteSegments_TheWorksAndBothPartsOfTheOldOne_EndsThemAll()
    {
        var (game, parts, works) = SplitWhileBeingReplaced(isCut: false);

        Assert.True(Delete(game, works, parts[0], parts[1]).Applied);

        Assert.All(parts, part => Assert.Equal(RoadSectionState.Dismantled, game.StateOf(part)));
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(works));
    }

    // CA-H137-3b
    [Theory]
    [InlineData(false, false, RoadSectionState.Built)]
    [InlineData(false, true, RoadSectionState.Cut)]
    [InlineData(true, false, RoadSectionState.Built)]
    [InlineData(true, true, RoadSectionState.Cut)]
    public void DeleteSegments_OnePartOfTheOldOne_GivesTheOtherBack(
        bool withTheWorks, bool isCut, RoadSectionState expected)
    {
        var (game, parts, works) = SplitWhileBeingReplaced(isCut);

        Assert.True(Delete(game, withTheWorks ? [works, parts[0]] : [parts[0]]).Applied);

        Assert.Equal(RoadSectionState.Dismantled, game.StateOf(parts[0]));
        Assert.Equal(expected, game.StateOf(parts[1]));
        Assert.Equal(RoadSectionState.Cancelled, game.StateOf(works));
    }

    // CA-H137-4
    [Theory]
    [InlineData(new long[0], false)]
    [InlineData(new long[] { 0 }, false)]
    [InlineData(new long[] { -1, 2 }, false)]
    [InlineData(new long[] { 3, 3 }, false)]
    [InlineData(new long[] { 1, 3, 3 }, false)]
    [InlineData(new long[] { 4, 3 }, false)]
    [InlineData(new long[] { 1, 4, 3 }, false)]
    [InlineData(new long[] { 1 }, true)]
    [InlineData(new long[] { 1, 3, 4 }, true)]
    public void CheckShape_AcceptsOnlyAscendingIds(long[] ids, bool isAccepted)
    {
        ArgumentNullException.ThrowIfNull(ids);

        Assert.Equal(isAccepted, DeleteSegmentsCommand.CheckShape(CommandOf(ids)) is null);
    }

    // CA-H137-4
    [Fact]
    public void CheckShape_OfAnUnsetList_IsRejected()
    {
        Assert.NotNull(DeleteSegmentsCommand.CheckShape(default));
    }

    // CA-H137-5; with orders that share banks, in DeleteSegmentsNeighboursTests.
    [Theory]
    [InlineData(RoadSectionState.Built)]
    [InlineData(RoadSectionState.Cut)]
    [InlineData(RoadSectionState.UnderConstruction)]
    [InlineData(RoadSectionState.BeingReplaced)]
    public void DeleteSegments_OfOne_IsTheSameAsDeleteSegment(RoadSectionState state)
    {
        var (one, list) = (new EditRoadGame(), new EditRoadGame());
        var section = In(one, state);
        Assert.Equal(section, In(list, state));

        Assert.True(one.Send(new DeleteSegmentCommand(section)).Applied);
        Assert.True(Delete(list, section).Applied);

        AssertSame(one, list);
    }

    // CA-H137-6
    [Theory]
    [InlineData(new long[] { 5 })]
    [InlineData(new long[] { 2, 5, 9 })]
    public void Codec_ReadsBackEverySection(long[] ids)
    {
        var codecs = Codecs();

        var read = (DeleteSegmentsCommand)codecs.Read(new CanonicalReader(BytesOf(codecs, ids)));

        Assert.False(read.Sections.IsDefault);
        Assert.Equal(ids, read.Sections.Select(section => section.Value));
    }

    // CA-H137-6: the last id takes the last eight bytes.
    [Theory]
    [InlineData(0x00)]
    [InlineData(0xFF)]
    public void Codec_WithAnIdThatIsNotPositive_ThrowsInvalidData(byte value)
    {
        var codecs = Codecs();
        var bytes = BytesOf(codecs, [2, 5]);
        Assert.False(((DeleteSegmentsCommand)codecs.Read(new CanonicalReader(bytes))).Sections.IsDefault);
        bytes.AsSpan(bytes.Length - sizeof(long)).Fill(value);

        Assert.Throws<InvalidDataException>(() => codecs.Read(new CanonicalReader(bytes)));
    }

    private static CommandOutcome Delete(EditRoadGame game, params RoadSectionId[] sections) =>
        game.Send(new DeleteSegmentsCommand([.. sections]));

    private static DeleteSegmentsCommand CommandOf(long[] ids) => new([.. ids.Select(id => new RoadSectionId(id))]);

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        EditRoads.Register(types);
        var codecs = new CommandCodecs(types);
        EditRoadCodecs.AddTo(codecs);
        return codecs;
    }

    private static byte[] BytesOf(CommandCodecs codecs, long[] ids)
    {
        var writer = new CanonicalWriter();
        codecs.Write(CommandOf(ids), writer);
        return writer.WrittenBytes.ToArray();
    }

    private static void AssertRejected(EditRoadGame game, ReasonCode reason, params RoadSectionId[] sections)
    {
        var before = game.StateHash();

        var outcome = Delete(game, sections);

        Assert.False(outcome.Applied);
        Assert.Equal(reason, outcome.Reason);
        Assert.Equal(before, game.StateHash());
        Assert.Empty(game.Orders.Cancelled);
    }

    private static void AssertSame(EditRoadGame expected, EditRoadGame actual)
    {
        Assert.Equal(expected.StateHash(), actual.StateHash());
        Assert.Equal(expected.Orders.Cancelled, actual.Orders.Cancelled);
        Assert.Equal(expected.Orders.Created, actual.Orders.Created);
    }

    private static RoadSectionId Add(EditRoadGame game, Obstacle obstacle)
    {
        var (start, end) = (game.Node(West), game.Node(Centre));
        switch (obstacle)
        {
            case Obstacle.Dismantling:
                var dismantling = game.Built(start, end);
                game.Network.Transition(dismantling, RoadSectionState.Dismantling);
                return dismantling;
            case Obstacle.Footbridge:
                return game.Built(start, end, typeId: EditRoadGame.FootbridgeType);
            case Obstacle.FootbridgeBeingReplaced:
                var footbridge = game.Built(start, end, typeId: EditRoadGame.FootbridgeType);
                game.Network.Transition(footbridge, RoadSectionState.BeingReplaced);
                return footbridge;
            case Obstacle.BlockedOrder:
                var begun = game.UnderConstruction(start, end, out var order);
                game.Orders.States[order.Value] = WorkOrderState.Blocked;
                return begun;
            default:
                var old = game.Built(start, end);
                var works = game.UnderConstruction(start, end, out var blocked);
                game.Network.Replace(old, works);
                game.Orders.States[blocked.Value] = WorkOrderState.Blocked;
                return old;
        }
    }

    private static RoadSectionId In(EditRoadGame game, RoadSectionState state)
    {
        var (start, end) = (game.Node(West), game.Node(Centre));
        if (state == RoadSectionState.UnderConstruction)
        {
            return game.UnderConstruction(start, end, out _);
        }

        var section = game.Built(start, end);
        if (state == RoadSectionState.Cut)
        {
            game.Network.Transition(section, state);
        }
        else if (state == RoadSectionState.BeingReplaced)
        {
            game.Move(end, Moved);
            game.Begin(game.Network.ReplacementOf(section)!.Value);
        }

        return section;
    }

    private static (EditRoadGame Game, RoadSectionId Old, RoadSectionId Works, WorkOrderId Order) BeingReplaced()
    {
        var game = new EditRoadGame();
        var centre = game.Node(Centre);
        var old = game.Built(game.Node(West), centre);
        game.Move(centre, Moved);
        var works = game.Network.ReplacementOf(old)!.Value;
        return (game, old, works, game.Begin(works));
    }

    private static (EditRoadGame Game, IReadOnlyList<RoadSectionId> Parts, RoadSectionId Works) SplitWhileBeingReplaced(
        bool isCut)
    {
        var (game, old, works, _) = BeingReplaced();
        game.Network.SetWaterCut(old, isCut);
        var section = game.Network.Section(old);
        var middle = game.Node(new(80_000, 100_000));
        var parts = game.Network.Split(
            old,
            [
                EditRoadGame.Draft(game, section.Road, section.Start, middle),
                EditRoadGame.Draft(game, section.Road, middle, section.End),
            ]);
        Assert.All(parts, part => Assert.True(works.Value < part.Value));
        return (game, parts, works);
    }

    public enum Obstacle
    {
        Dismantling,
        Footbridge,
        FootbridgeBeingReplaced,
        BlockedOrder,
        ReplacementWithABlockedOrder,
    }
}
