using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.Tools.RoadEditNetwork;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 133: from the marks to the order that erases, and back.</summary>
public class RoadEditControllerTests
{
    private readonly RoadEditNetwork _world = new();
    private readonly ToolPlan _plan = new(minPointSpacingMm: 1_000);
    private readonly FakeInbox _inbox = new();
    private readonly RoadEditController _edit;

    public RoadEditControllerTests() => _edit = new(_plan, _inbox);

    // CA-H133-9
    [Fact]
    public void Confirm_SendsWhatIsMarkedInOneCommand_AndLeavesNoMarks()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.South));
        Mark(SectionOf(tee.West));
        Assert.Empty(_inbox.Submitted);

        _edit.Confirm();

        Assert.Equal(Ids(tee.West, tee.South), Sent());
        Assert.Empty(_edit.Marked);
        Assert.Equal((false, false), (_edit.CanUndo, _edit.CanRedo));
    }

    // CA-H133-9
    [Fact]
    public void Confirm_WithNothingMarked_SendsNothing()
    {
        _edit.Confirm();

        Assert.Empty(_inbox.Submitted);
    }

    // CA-H133-7: the marks are a set, whatever the order.
    [Theory]
    [InlineData(Marking.JunctionAndBranch)]
    [InlineData(Marking.NeighbouringJunctions)]
    [InlineData(Marking.TwoBranchesOfOneRoad)]
    public void TheCommand_DoesNotDependOnTheOrderOfTheMarks(Marking which)
    {
        var (first, second, expected) = SelectionsOf(which);
        Mark(first);
        Mark(second);
        _edit.Confirm();
        var reversed = new RoadEditController(_plan, _inbox);
        _world.Publish(reversed.PublicationApplied);
        reversed.Mark(second);
        reversed.Mark(first);
        reversed.Confirm();

        Assert.Equal(2, _inbox.Submitted.Count);
        Assert.Equal(expected, Sent(0));
        Assert.Equal(expected, Sent(1));
    }

    // CA-H133-10
    [Fact]
    public void WhileTheOrderIsQueued_ItsSectionsAreQueued_AndMarkingThemAgainAddsNothing()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.South));
        _edit.Confirm();

        Assert.Equal(Ids(tee.South), _edit.Queued);
        Assert.Equal(EraseRefusal.None, Mark(SectionOf(tee.South)));
        Assert.Empty(_edit.Marked);
        Assert.False(_edit.CanUndo);
    }

    // CA-H133-10
    [Fact]
    public void AnOrderApplied_LeavesTheQueue_AndTheOthersStay()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.South));
        _edit.Confirm();
        Mark(SectionOf(tee.East));
        _edit.Confirm();
        Assert.Equal(Ids(tee.East, tee.South), _edit.Queued);

        _world.Network.Transition(tee.South, RoadSectionState.Dismantled);
        Publish(new CommandOutcome(FakeInbox.TicketOf(1), true, ReasonCode.None, 0));

        Assert.Equal(Ids(tee.East), _edit.Queued);
        Assert.Empty(_edit.Marked);
        Assert.Equal((null, 0), (_edit.Rejection, _edit.LostMarks));
    }

    // CA-H133-9: also over marks made since, which stay.
    [Fact]
    public void AnOrderTurnedDown_GivesBackThoseStillLiveAsOneStep_AndSaysWhy()
    {
        var tee = _world.Tee();
        Mark(NodeOf(tee.Centre));
        _edit.Confirm();
        var other = _world.Built(_world.Node(10, 90), _world.Node(20, 90));
        Mark(SectionOf(other));
        _world.Network.Transition(tee.South, RoadSectionState.Dismantled);

        Publish(TurnedDown(EditRoadRejections.NoSuchTarget));

        Assert.Equal(Ids(tee.West, tee.East, other), _edit.Marked);
        Assert.Empty(_edit.Queued);
        Assert.Equal(EditRoadRejections.NoSuchTarget, _edit.Rejection);
        _edit.Undo();
        Assert.Equal(Ids(other), _edit.Marked);
    }

    // CA-H133-9
    [Fact]
    public void AnOrderTurnedDown_WithNothingLeft_SaysWhyAllTheSame()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.South));
        _edit.Confirm();
        _world.Network.Transition(tee.South, RoadSectionState.Dismantled);

        Publish(TurnedDown(EditRoadRejections.NoSuchTarget));

        Assert.Empty(_edit.Marked);
        Assert.False(_edit.CanUndo);
        Assert.Equal(EditRoadRejections.NoSuchTarget, _edit.Rejection);
    }

    // CA-H133-9: a section being dismantled with the order in the queue has it turned down, and does not come back.
    [Fact]
    public void AnOrderTurnedDown_DoesNotGiveBackWhatCanNoLongerEnd()
    {
        var tee = _world.Tee();
        var deck = _world.Planned(tee.Centre, _world.Node(50, 40), Footbridge);
        Mark(NodeOf(tee.Centre));
        _edit.Confirm();
        _world.Build(deck);
        _world.Network.Transition(deck, RoadSectionState.Dismantling);

        Publish(TurnedDown(EditRoadRejections.NotEditable));

        Assert.Equal(Ids(tee.West, tee.East, tee.South), _edit.Marked);
    }

    // CA-H133-10: works in the queue are not marked again when the network changes.
    [Fact]
    public void WorksInTheQueue_AreNotMarkedAgainWithAnotherSectionTheyReplace()
    {
        var (first, second) = ConfirmTheFirstOfTwoReplaced();
        Mark(SectionOf(second));

        _world.Built(_world.Node(10, 90), _world.Node(20, 90));
        Publish();

        Assert.Equal(Ids(second), _edit.Marked);
        Assert.Equal(0, _edit.LostMarks);
    }

    // CA-H133-10: nor when another order comes back.
    [Fact]
    public void AnOrderTurnedDown_DoesNotGiveBackWorksThatAreInTheQueue()
    {
        var (_, second) = ConfirmTheFirstOfTwoReplaced();
        Mark(SectionOf(second));
        _edit.Confirm();

        Publish(new CommandOutcome(FakeInbox.TicketOf(2), false, EditRoadRejections.NotEditable, 0));

        Assert.Equal(Ids(second), _edit.Marked);
    }

    // CA-H133-11: the notice stays until the player does something with the marks.
    [Fact]
    public void AMarkedSectionThatIsOver_IsCountedAsLost_UntilThePlayerChangesTheMarks()
    {
        var tee = _world.Tee();
        Mark(NodeOf(tee.Centre));
        _world.Network.Transition(tee.South, RoadSectionState.Dismantled);
        Publish();
        _world.Network.Transition(tee.East, RoadSectionState.Dismantled);
        Publish();

        Assert.Equal(2, _edit.LostMarks);

        _edit.Undo();
        Assert.Equal(0, _edit.LostMarks);
    }

    // Each thing the player does with the marks ends the notices of before.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void TheReasonOfARejection_GoesWithTheNextActionOfThePlayer(int action)
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.South));
        _edit.Confirm();
        Publish(TurnedDown(EditRoadRejections.NotEditable));
        Assert.Equal(EditRoadRejections.NotEditable, _edit.Rejection);

        switch (action)
        {
            case 0:
                Mark(SectionOf(tee.East));
                break;
            case 1:
                _edit.Undo();
                break;
            case 2:
                _edit.Discard();
                break;
            case 3:
                _edit.Confirm();
                break;
            default:
                _edit.Undo();
                _edit.Redo();
                break;
        }

        Assert.Null(_edit.Rejection);
    }

    // CA-H133-8
    [Fact]
    public void UndoRedoAndDiscard_ActOnTheMarks()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.South));

        _edit.Undo();
        Assert.Empty(_edit.Marked);
        Assert.True(_edit.CanRedo);
        _edit.Redo();
        Assert.Equal(Ids(tee.South), _edit.Marked);
        _edit.Discard();

        Assert.Empty(_edit.Marked);
        Assert.Equal((false, false), (_edit.CanUndo, _edit.CanRedo));
        Assert.Empty(_inbox.Submitted);
    }

    // CA-H133-12: also with the stroke still in progress.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithStrokesNotConfirmed_NothingIsMarked_AndItSaysWhy(bool finished)
    {
        var tee = _world.Tee();
        _plan.PlacePoint(10, 10);
        _plan.PlacePoint(20, 10);
        if (finished)
        {
            _plan.FinishStroke();
        }

        Assert.Equal(EraseRefusal.PendingStrokes, Mark(SectionOf(tee.South)));

        Assert.Empty(_edit.Marked);
    }

    private static CommandOutcome TurnedDown(ReasonCode reason) => new(FakeInbox.TicketOf(1), false, reason, 0);

    // Works that replace two sections: the order of the first one carries them.
    private (RoadSectionId First, RoadSectionId Second) ConfirmTheFirstOfTwoReplaced()
    {
        var (start, middle, end) = (_world.Node(10, 10), _world.Node(20, 10), _world.Node(30, 10));
        var (first, second) = (_world.Built(start, middle), _world.Built(middle, end));
        var works = _world.Works(first, start, end);
        _world.Network.Replace(second, works);
        Mark(SectionOf(first));
        _edit.Confirm();
        Assert.Equal(Ids(first, works), _edit.Queued);
        return (first, second);
    }

    private (RoadSelection First, RoadSelection Second, long[] Expected) SelectionsOf(Marking which)
    {
        var tee = _world.Tee();
        if (which == Marking.JunctionAndBranch)
        {
            return (NodeOf(tee.Centre), SectionOf(tee.South), Ids(tee.West, tee.East, tee.South));
        }

        // A second junction at the east end of the first one.
        var next = _world.Network.Section(tee.East).End;
        var beyond = _world.Built(next, _world.Node(70, 50));
        var branch = _world.Built(next, _world.Node(60, 60));
        return which == Marking.NeighbouringJunctions
            ? (NodeOf(tee.Centre), NodeOf(next), Ids(tee.West, tee.East, tee.South, beyond, branch))
            : (SectionOf(tee.South), SectionOf(branch), Ids(tee.South, branch));
    }

    private EraseRefusal Mark(RoadSelection selection)
    {
        Publish();
        return _edit.Mark(selection);
    }

    private void Publish(params CommandOutcome[] outcomes) => _world.Publish(_edit.PublicationApplied, outcomes);

    private long[] Sent(int index = 0) =>
        [.. Assert.IsType<DeleteSegmentsCommand>(_inbox.Submitted[index]).Sections.Select(section => section.Value)];

    public enum Marking
    {
        JunctionAndBranch,
        NeighbouringJunctions,
        TwoBranchesOfOneRoad,
    }

    internal sealed class FakeInbox : IPlayerCommandInbox
    {
        public List<object> Submitted { get; } = [];

        public int QueuedCount => Submitted.Count;

        public static CommandTicket TicketOf(long sequence) => new(CommandOrigin.Player, default, sequence);

        public CommandTicket Submit<TCommand>(in TCommand command)
            where TCommand : struct
        {
            Submitted.Add(command);
            return TicketOf(Submitted.Count);
        }

        public IPlayerCommandBatch BeginBatch() => throw new NotSupportedException();

        public bool TryWithdraw(CommandTicket ticket) => false;
    }
}
