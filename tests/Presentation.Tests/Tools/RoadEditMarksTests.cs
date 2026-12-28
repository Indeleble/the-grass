using System;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.Tools.RoadEditNetwork;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 133: the sections that deleting in Edit marks.</summary>
public class RoadEditMarksTests
{
    private readonly RoadEditNetwork _world = new();
    private readonly RoadEditMarks _marks = new(Footbridge);

    // CA-H133-1
    [Fact]
    public void ASection_MarksThatSectionAlone()
    {
        var tee = _world.Tee();

        Assert.Equal(EraseRefusal.None, Mark(SectionOf(tee.East)));

        Assert.Equal(Ids(tee.East), _marks.Marked);
    }

    // CA-H133-2
    [Fact]
    public void AnEndNode_MarksItsOnlySection()
    {
        var end = _world.Node(10, 10);
        var section = _world.Built(end, _world.Node(20, 10));

        Assert.Equal(EraseRefusal.None, Mark(NodeOf(end)));

        Assert.Equal(Ids(section), _marks.Marked);
    }

    // CA-H133-2: what reaches the node is what is published, marked or not: with a branch marked it is still a junction.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AJunction_MarksEverySectionThatReachesIt(bool oneIsMarked)
    {
        var tee = _world.Tee();
        if (oneIsMarked)
        {
            Mark(SectionOf(tee.South));
        }

        Assert.Equal(EraseRefusal.None, Mark(NodeOf(tee.Centre)));

        Assert.Equal(Ids(tee.West, tee.East, tee.South), _marks.Marked);
    }

    // CA-H133-2: a section that is over does not count as a branch.
    [Fact]
    public void AJunctionWithABranchThatIsOver_IsANodeOfTwoBranches()
    {
        var tee = _world.Tee();
        _world.Network.Transition(tee.South, RoadSectionState.Dismantled);

        AssertRefused(EraseRefusal.TwoBranchNode, NodeOf(tee.Centre));
    }

    // CA-H133-3
    [Fact]
    public void ANodeOfTwoBranches_MarksNothing_AndSaysWhy()
    {
        var middle = _world.Node(20, 10);
        _world.Built(_world.Node(10, 10), middle);
        _world.Built(middle, _world.Node(30, 10));

        AssertRefused(EraseRefusal.TwoBranchNode, NodeOf(middle));
    }

    // CA-H133-3: a road closed on itself reaches its node twice.
    [Fact]
    public void ANodeWhereARoadCloses_IsANodeOfTwoBranches()
    {
        var node = _world.Node(10, 10);
        _world.Add(node, node, new Stroke(
            [
                new StrokePoint(new Mm2(10_000, 10_000)), new StrokePoint(new Mm2(30_000, 10_000)),
                new StrokePoint(new Mm2(20_000, 30_000)), new StrokePoint(new Mm2(10_000, 10_000)),
            ],
            new Primitive[3]));

        AssertRefused(EraseRefusal.TwoBranchNode, NodeOf(node));
    }

    // CA-H133-4
    [Fact]
    public void AWholeRoad_MarksNothing_AndSaysWhy()
    {
        var section = _world.Tee().West;

        AssertRefused(
            EraseRefusal.WholeRoad, new(RoadSelectionKind.Road, _world.Network.Section(section).Road.Value));
    }

    // CA-H133-5
    [Fact]
    public void AnEndWithASectionBeingReplaced_HasOneBranch_AndMarksItWithItsWorks()
    {
        var end = _world.Node(10, 10);
        var old = _world.Built(end, _world.Node(20, 10));
        var works = _world.Works(old, end, _world.Node(20, 20));

        Assert.Equal(EraseRefusal.None, Mark(NodeOf(end)));

        Assert.Equal(Ids(old, works), _marks.Marked);
    }

    // CA-H133-5
    [Fact]
    public void ANodeOfTwoBranchesWithOneBeingReplaced_IsNotAJunction()
    {
        var middle = _world.Node(20, 10);
        var old = _world.Built(_world.Node(10, 10), middle);
        _world.Built(middle, _world.Node(30, 10));
        _world.Works(old, middle, _world.Node(10, 20));

        AssertRefused(EraseRefusal.TwoBranchNode, NodeOf(middle));
    }

    // CA-H133-5: from either of the two, and from the node only the works reach.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ASectionBeingReplacedAndItsWorks_AreMarkedTogether(int pointedAt)
    {
        var (start, moved) = (_world.Node(10, 10), _world.Node(20, 20));
        var old = _world.Built(start, _world.Node(20, 10));
        var works = _world.Works(old, start, moved);

        Mark(pointedAt switch { 0 => SectionOf(old), 1 => SectionOf(works), _ => NodeOf(moved) });

        Assert.Equal(Ids(old, works), _marks.Marked);
    }

    // CA-H133-5: works that replace two sections do not make one branch of them where both meet.
    [Fact]
    public void TheNodeBetweenTwoSectionsReplacedByTheSameWorks_HasTwoBranches()
    {
        var (start, middle, end) = (_world.Node(10, 10), _world.Node(20, 10), _world.Node(30, 10));
        var (first, second) = (_world.Built(start, middle), _world.Built(middle, end));
        var works = _world.Works(first, start, end);
        _world.Network.Replace(second, works);

        AssertRefused(EraseRefusal.TwoBranchNode, NodeOf(middle));
    }

    // CA-H133-6
    [Theory]
    [InlineData(Path, RoadSectionState.Dismantling)]
    [InlineData(Footbridge, RoadSectionState.Dismantling)]
    public void ASectionThatCannotEnd_IsNotMarked_NorTheOthersOfItsJunction(int type, RoadSectionState state)
    {
        var tee = _world.Tee();
        var end = _world.Node(50, 40);
        var kept = _world.Built(tee.Centre, end, type);
        _world.Network.Transition(kept, state);

        AssertRefused(EraseRefusal.NotErasable, SectionOf(kept));
        AssertRefused(EraseRefusal.NotErasable, NodeOf(tee.Centre));
    }

    // CA-H133-6
    [Theory]
    [InlineData(RoadSectionState.ConfirmedNotStarted)]
    [InlineData(RoadSectionState.UnderConstruction)]
    [InlineData(RoadSectionState.Blocked)]
    public void AFootbridgeNotFinished_IsMarked(RoadSectionState state)
    {
        var deck = _world.Planned(_world.Node(10, 10), _world.Node(20, 10), Footbridge);
        if (state != RoadSectionState.ConfirmedNotStarted)
        {
            _world.Network.Transition(deck, state);
        }

        Assert.Equal(EraseRefusal.None, Mark(SectionOf(deck)));

        Assert.Equal(Ids(deck), _marks.Marked);
    }

    // Story roads 040: a finished footbridge is deleted like any road.
    [Theory]
    [InlineData(RoadSectionState.Built)]
    [InlineData(RoadSectionState.Cut)]
    public void AFinishedFootbridge_IsMarked(RoadSectionState state)
    {
        var deck = _world.Built(_world.Node(10, 10), _world.Node(20, 10), Footbridge);
        if (state == RoadSectionState.Cut)
        {
            _world.Network.Transition(deck, state);
        }

        Assert.Equal(EraseRefusal.None, Mark(SectionOf(deck)));

        Assert.Equal(Ids(deck), _marks.Marked);
    }

    // Story roads 040
    [Fact]
    public void AMarkedFootbridgeThatIsFinished_KeepsItsMark()
    {
        var deck = _world.Planned(_world.Node(10, 10), _world.Node(20, 10), Footbridge);
        Mark(SectionOf(deck));
        _world.Build(deck);

        Assert.Equal(0, TakeNetwork());

        Assert.Equal(Ids(deck), _marks.Marked);
    }

    [Fact]
    public void WhatIsNotThere_MarksNothing_AndSaysWhy()
    {
        var end = _world.Node(10, 10);
        var over = _world.Built(end, _world.Node(20, 10));
        _world.Network.Transition(over, RoadSectionState.Dismantled);

        AssertRefused(EraseRefusal.NothingThere, default);
        AssertRefused(EraseRefusal.NothingThere, SectionOf(over));
        AssertRefused(EraseRefusal.NothingThere, NodeOf(end));
    }

    [Fact]
    public void BeforeTheFirstPublication_ThereIsNothingToMark() =>
        Assert.Equal(EraseRefusal.NothingThere, _marks.Mark(new(RoadSelectionKind.Section, 1), []));

    // CA-H133-8
    [Fact]
    public void EachMarkThatAddsSomething_IsAStep()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.East));
        Mark(NodeOf(tee.Centre));

        _marks.Undo();
        Assert.Equal(Ids(tee.East), _marks.Marked);
        _marks.Undo();
        Assert.Empty(_marks.Marked);
        Assert.Equal((false, true), (_marks.CanUndo, _marks.CanRedo));

        _marks.Redo();
        _marks.Redo();
        Assert.Equal(Ids(tee.West, tee.East, tee.South), _marks.Marked);
        Assert.Equal((true, false), (_marks.CanUndo, _marks.CanRedo));
    }

    // CA-H133-8
    [Fact]
    public void AMarkThatAddsNothing_IsNotAStep_AndKeepsWhatCouldBeRedone()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.East));
        Mark(SectionOf(tee.West));
        _marks.Undo();

        Assert.Equal(EraseRefusal.None, Mark(SectionOf(tee.East)));

        Assert.True(_marks.CanRedo);
        _marks.Undo();
        Assert.Empty(_marks.Marked);
    }

    // CA-H133-8 (rule 6): a new step drops what could be redone.
    [Fact]
    public void ANewMark_DropsWhatCouldBeRedone()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.East));
        _marks.Undo();

        Mark(SectionOf(tee.West));

        Assert.False(_marks.CanRedo);
        Assert.Equal(Ids(tee.West), _marks.Marked);
    }

    // CA-H133-8
    [Fact]
    public void UndoAndRedo_WithNoSteps_DoNothing()
    {
        _marks.Undo();
        _marks.Redo();

        Assert.Empty(_marks.Marked);
    }

    // CA-H133-8
    [Fact]
    public void Clear_RemovesEveryMarkAndItsSteps()
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.East));
        Mark(SectionOf(tee.West));
        _marks.Undo();
        Assert.Equal((true, true), (_marks.CanUndo, _marks.CanRedo));

        _marks.Clear();

        Assert.Empty(_marks.Marked);
        Assert.Equal((false, false), (_marks.CanUndo, _marks.CanRedo));
    }

    // CA-H133-10
    [Fact]
    public void WhatIsInTheQueue_IsNotMarkedAgain_AndTheRestOfTheJunctionIs()
    {
        var tee = _world.Tee();
        var queued = Ids(tee.South);
        TakeNetwork();

        Assert.Equal(EraseRefusal.None, _marks.Mark(SectionOf(tee.South), queued));
        Assert.False(_marks.CanUndo);
        Assert.Equal(EraseRefusal.None, _marks.Mark(NodeOf(tee.Centre), queued));

        Assert.Equal(Ids(tee.West, tee.East), _marks.Marked);
    }

    // CA-H133-11
    [Fact]
    public void AMarkedSectionThatIsOver_LosesItsMark_AndIsCounted()
    {
        var tee = _world.Tee();
        Mark(NodeOf(tee.Centre));
        _world.Network.Transition(tee.South, RoadSectionState.Dismantled);

        Assert.Equal(1, TakeNetwork());

        Assert.Equal(Ids(tee.West, tee.East), _marks.Marked);
        Assert.Equal(0, TakeNetwork());
    }

    // CA-H133-11: a step with nothing left is not undone or redone as if it had something.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStepWithNothingLiveLeft_IsGone(bool undone)
    {
        var tee = _world.Tee();
        Mark(SectionOf(tee.East));
        if (undone)
        {
            _marks.Undo();
        }

        Assert.Equal((!undone, undone), (_marks.CanUndo, _marks.CanRedo));
        _world.Network.Transition(tee.East, RoadSectionState.Dismantled);

        Assert.Equal(undone ? 0 : 1, TakeNetwork());
        Assert.Equal((false, false), (_marks.CanUndo, _marks.CanRedo));
    }

    // CA-H133-11
    [Fact]
    public void ANewSectionAtAMarkedNode_IsNotMarked()
    {
        var tee = _world.Tee();
        Mark(NodeOf(tee.Centre));
        _world.Built(tee.Centre, _world.Node(50, 40));

        Assert.Equal(0, TakeNetwork());

        Assert.Equal(Ids(tee.West, tee.East, tee.South), _marks.Marked);
    }

    // CA-H133-5 over time: erasing a section ends the works that replace it, so they are seen marked too.
    [Fact]
    public void AMarkedSectionThatStartsBeingReplaced_IsMarkedWithItsWorks()
    {
        var start = _world.Node(10, 10);
        var old = _world.Built(start, _world.Node(20, 10));
        Mark(SectionOf(old));
        var works = _world.Works(old, start, _world.Node(20, 20));

        Assert.Equal(0, TakeNetwork());

        Assert.Equal(Ids(old, works), _marks.Marked);
        _marks.Undo();
        Assert.Empty(_marks.Marked);
    }

    // CA-H133-9
    [Fact]
    public void Return_MarksThoseStillLive_AsOneStep()
    {
        var tee = _world.Tee();
        _world.Network.Transition(tee.South, RoadSectionState.Dismantled);
        TakeNetwork();

        _marks.Return(Ids(tee.West, tee.East, tee.South), []);

        Assert.Equal(Ids(tee.West, tee.East), _marks.Marked);
        _marks.Undo();
        Assert.Empty(_marks.Marked);
    }

    // CA-H133-11: what can no longer be erased would have the whole order turned down.
    [Theory]
    [InlineData(Footbridge)]
    [InlineData(Path)]
    public void AMarkedSectionThatCanNoLongerEnd_LosesItsMark_AndIsCounted(int type)
    {
        var tee = _world.Tee();
        var deck = _world.Planned(tee.Centre, _world.Node(50, 40), type);
        Mark(NodeOf(tee.Centre));
        _world.Build(deck);
        _world.Network.Transition(deck, RoadSectionState.Dismantling);

        Assert.Equal(1, TakeNetwork());

        Assert.Equal(Ids(tee.West, tee.East, tee.South), _marks.Marked);
    }

    // CA-H133-11
    [Fact]
    public void AnUndoneStepThatCanNoLongerEnd_IsGone()
    {
        var deck = _world.Planned(_world.Node(10, 10), _world.Node(20, 10), Footbridge);
        Mark(SectionOf(deck));
        _marks.Undo();
        _world.Build(deck);
        _world.Network.Transition(deck, RoadSectionState.Dismantling);

        Assert.Equal(0, TakeNetwork());

        Assert.False(_marks.CanRedo);
    }

    // CA-H133-11: a section and its works are one thing to the player.
    [Fact]
    public void ASectionAndItsWorksThatAreBothOver_CountAsOneLostMark()
    {
        var (old, works) = MarkedReplacement();
        _world.Network.Transition(works, RoadSectionState.Cancelled);
        _world.Network.Transition(old, RoadSectionState.Dismantled);

        Assert.Equal(1, TakeNetwork());

        Assert.Empty(_marks.Marked);
    }

    // CA-H133-11: the section stays marked, so nothing of what the player marked is lost.
    [Fact]
    public void WorksThatAreCancelled_WhileTheirSectionStaysMarked_AreNotALostMark()
    {
        var (old, works) = MarkedReplacement();
        _world.Network.Transition(works, RoadSectionState.Cancelled);

        Assert.Equal(0, TakeNetwork());

        Assert.Equal(Ids(old), _marks.Marked);
    }

    // CA-H133-11: the new works are marked in the place of the old ones.
    [Fact]
    public void WorksThatHandOverToOthers_AreNotALostMark()
    {
        var (old, works) = MarkedReplacement();
        var next = _world.Planned(_world.Network.Section(old).Start, _world.Node(20, 30));
        _world.Network.HandOverReplacements(works, next);
        _world.Network.Transition(works, RoadSectionState.Cancelled);

        Assert.Equal(0, TakeNetwork());

        Assert.Equal(Ids(old, next), _marks.Marked);
    }

    private (RoadSectionId Old, RoadSectionId Works) MarkedReplacement()
    {
        var start = _world.Node(10, 10);
        var old = _world.Built(start, _world.Node(20, 10));
        var works = _world.Works(old, start, _world.Node(20, 20));
        Mark(SectionOf(old));
        return (old, works);
    }

    private void AssertRefused(EraseRefusal expected, RoadSelection selection)
    {
        Assert.Equal(expected, Mark(selection));
        Assert.Empty(_marks.Marked);
        Assert.False(_marks.CanUndo);
    }

    private EraseRefusal Mark(RoadSelection selection)
    {
        TakeNetwork();
        return _marks.Mark(selection, Array.Empty<long>());
    }

    private int TakeNetwork()
    {
        var lost = 0;
        _world.Publish((_, network) => lost = _marks.Take(network, []));
        return lost;
    }
}
