using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 145: what the panel shows and does with the marks of Edit.</summary>
public partial class RoadToolFeedTests
{
    private readonly List<EraseSummary> _asked = [];
    private SubTool _subTool = SubTool.Edit;

    // CA-H145-1: with only marks or only strokes, the subtool does not matter.
    [Theory]
    [InlineData(SubTool.Draw)]
    [InlineData(SubTool.Edit)]
    public void WithOnlyMarks_TheButtonsActOnTheMarks(SubTool subTool)
    {
        MarkedTee();
        _subTool = subTool;

        Assert.Equal((true, true, false), Buttons());
        Assert.False(_feed.IsCalculating);
        _feed.Undo();
        Assert.Empty(_edit.Marked);
        Assert.Equal((subTool == SubTool.Edit, false), (_feed.CanRedo, _feed.CanUndo));
    }

    // CA-H145-1
    [Theory]
    [InlineData(SubTool.Draw)]
    [InlineData(SubTool.Edit)]
    public void WithOnlyStrokes_TheButtonsActOnThePlan(SubTool subTool)
    {
        StartTheValley();
        _subTool = subTool;
        Draw();
        _plan.PlacePoint(InsideChunkFive, InsideChunkFive + 10);
        _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive + 10);
        _plan.FinishStroke();
        _feed.Frame(toolOpen: true);
        var points = Points();

        _feed.Undo();

        Assert.True(Points() < points);
        Assert.Equal((true, true, true), Buttons());
    }

    // CA-H145-1: a plan turned down comes back over the marks made since.
    [Theory]
    [InlineData(SubTool.Edit, true)]
    [InlineData(SubTool.Draw, false)]
    public void WithBoth_TheSubToolRules(SubTool subTool, bool onTheMarks)
    {
        MarkedTee();
        Draw();
        _subTool = subTool;
        var (marked, points) = (_edit.Marked.Count, Points());

        Assert.Equal((true, true, false), Buttons());
        _feed.Discard();

        Assert.Equal(onTheMarks ? (0, points) : (marked, 0), (_edit.Marked.Count, Points()));
    }

    // CA-H145-1: with neither, what there is to redo is that of the subtool.
    [Theory]
    [InlineData(SubTool.Edit, true)]
    [InlineData(SubTool.Draw, false)]
    public void WithNeither_TheSubToolRules(SubTool subTool, bool onTheMarks)
    {
        MarkedTee();
        _edit.Undo();
        _subTool = subTool;

        Assert.Equal((false, false, onTheMarks), Buttons());
        _feed.Redo();

        Assert.Equal(onTheMarks, _edit.Marked.Count > 0);
    }

    // CA-H145-2
    [Fact]
    public void WithMarks_TheStateGivesTheirSummary_AndNotThatOfAPlan()
    {
        var tee = MarkedTee();

        Assert.True(_feed.Frame(toolOpen: true));
        var state = _feed.State;

        Assert.Equal(new EraseSummary(1, 10, 1), state.Erase);
        Assert.Equal((null, true, true, false, false),
            (state.Summary, state.HasPlan, state.CanUndo, state.CanRedo, state.IsCalculating));
        Assert.Equal(Ids(tee.South), _edit.Marked);
    }

    // CA-H145-2: the frame says so when the marks change, and when only the network does.
    [Fact]
    public void AChangeOfTheMarksOrOfTheNetwork_IsAChangeOfTheFrame_AndOfTheSummary()
    {
        var tee = MarkedTee();
        _feed.Frame(toolOpen: true);
        Assert.False(_feed.Frame(toolOpen: true));

        _network.Transition(tee.West, RoadSectionState.Dismantled);
        PublishAndTake();
        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Equal(new EraseSummary(1, 10, 0), _feed.State.Erase);

        _edit.Undo();
        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Null(_feed.State.Erase);
    }

    // CA-H145-2: a frame with marks and nothing new costs no memory.
    [Fact]
    public void AFrameWithMarks_AndNothingNew_AllocatesNothing()
    {
        MarkedTee();
        _feed.Frame(toolOpen: true);
        // The first full comparison of the shown marks allocates once per process, and the frame
        // above stops short of it; without this one the result depends on the order of the tests.
        _feed.Frame(toolOpen: true);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var changed = false;
        for (var frame = 0; frame < 100; frame++)
        {
            changed |= _feed.Frame(toolOpen: true);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.False(changed);
    }

    // CA-H145-3
    [Fact]
    public void Confirm_WithMarks_SendsNothing_AndAsksForTheDialog()
    {
        MarkedTee();

        _feed.Confirm();

        Assert.Empty(_inbox.Submitted);
        Assert.Equal([new EraseSummary(1, 10, 1)], _asked);
    }

    // CA-H145-3
    [Fact]
    public void AcceptingTheDialog_SendsTheMarks()
    {
        var tee = MarkedTee();
        _feed.Confirm();

        _feed.AcceptErase();
        _feed.AcceptErase();

        var sent = Assert.IsType<DeleteSegmentsCommand>(Assert.Single(_inbox.Submitted));
        Assert.Equal(Ids(tee.South), sent.Sections.Select(section => section.Value));
        Assert.Empty(_edit.Marked);
    }

    // CA-H145-3
    [Fact]
    public void CancellingTheDialog_LeavesTheMarks_AndNothingIsSentLater()
    {
        var tee = MarkedTee();
        _feed.Confirm();

        _feed.CancelErase();
        _feed.AcceptErase();

        Assert.Empty(_inbox.Submitted);
        Assert.Equal(Ids(tee.South), _edit.Marked);
    }

    // CA-H145-3: without marks, confirming is what it was.
    [Fact]
    public void Confirm_WithoutMarks_AsksForNoDialog()
    {
        _evaluator.Problems = false;
        AnsweredPlan();

        _feed.Confirm();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);

        Assert.Empty(_asked);
        Assert.IsType<BuildRoadCommand>(Assert.Single(_inbox.Submitted));
    }

    // CA-H145-4
    [Fact]
    public void IfWhatIsMarkedChanges_WithTheDialogOpen_AcceptingAsksAgain_AndSendsNothing()
    {
        var tee = MarkedTee(wholeJunction: true);
        _feed.Confirm();
        _network.Transition(tee.South, RoadSectionState.Dismantled);
        PublishAndTake();

        _feed.AcceptErase();

        Assert.Empty(_inbox.Submitted);
        Assert.Equal([new EraseSummary(3, 30, 1), new EraseSummary(2, 20, 0)], _asked);
        _feed.AcceptErase();
        Assert.Single(_inbox.Submitted);
    }

    // CA-H145-4: what is destroyed can change with the same marks.
    [Fact]
    public void IfTheSummaryChanges_WithTheSameMarks_AcceptingAsksAgain()
    {
        var tee = MarkedTee();
        _feed.Confirm();
        _network.Transition(tee.West, RoadSectionState.Dismantled);
        PublishAndTake();

        _feed.AcceptErase();

        Assert.Empty(_inbox.Submitted);
        Assert.Equal(new EraseSummary(1, 10, 0), _asked[^1]);
    }

    // CA-H145-4: with nothing left there is nothing to ask.
    [Fact]
    public void IfNothingMarkedIsLeft_AcceptingDoesNothing()
    {
        var tee = MarkedTee();
        _feed.Confirm();
        _network.Transition(tee.South, RoadSectionState.Dismantled);
        PublishAndTake();

        _feed.AcceptErase();

        Assert.Empty(_inbox.Submitted);
        Assert.Single(_asked);
    }

    // CA-H145-5
    [Fact]
    public void Discard_WithMarks_RemovesThemAll()
    {
        var tee = MarkedTee();
        _edit.Mark(new(RoadSelectionKind.Section, tee.West.Value));
        Assert.True(_feed.HasPlan);

        _feed.Discard();

        Assert.Empty(_edit.Marked);
        Assert.Equal((false, false, false), Buttons());
    }

    // CA-H145-6: also with nothing left to mark, and whatever the subtool.
    [Theory]
    [InlineData(SubTool.Edit, false)]
    [InlineData(SubTool.Edit, true)]
    [InlineData(SubTool.Draw, false)]
    [InlineData(SubTool.Draw, true)]
    public void AnEraseTurnedDown_LeavesItsOwnKeyInTheState(SubTool subTool, bool nothingLeft)
    {
        _subTool = subTool;
        var tee = MarkedTee();
        _feed.Confirm();
        _feed.AcceptErase();
        if (nothingLeft)
        {
            _network.Transition(tee.South, RoadSectionState.Dismantled);
        }

        _outcomes.Add(new CommandOutcome(
            new(CommandOrigin.Player, default, 1), false, EditRoadRejections.NotEditable, 0));
        PublishAndTake();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Equal(new TextKey("tools.rejected.erase.not_editable"), _feed.State.Outcome);
    }

    // CA-H145-7
    [Fact]
    public void WithTheToolClosed_NothingOfTheMarksIsShownOrDone()
    {
        MarkedTee();
        _feed.Frame(toolOpen: true);
        _feed.Confirm();

        Assert.True(_feed.Frame(toolOpen: false));
        _feed.Undo();
        _feed.Discard();
        _feed.Confirm();
        _feed.AcceptErase();

        Assert.Equal((false, false, false), Buttons());
        Assert.Null(_feed.State.Erase);
        Assert.Single(_asked);
        Assert.Empty(_inbox.Submitted);
        Assert.Single(_edit.Marked);
    }

    // CA-H145-7: a dialog left open when the tool closed sends nothing when it opens again.
    [Fact]
    public void ClosingTheTool_DropsTheDialog()
    {
        MarkedTee();
        _feed.Frame(toolOpen: true);
        _feed.Confirm();
        _feed.Frame(toolOpen: false);
        _feed.Frame(toolOpen: true);

        _feed.AcceptErase();

        Assert.Empty(_inbox.Submitted);
    }

    // CA-H133-11: a mark lost on its own is never lost in silence.
    [Fact]
    public void AMarkLostOnItsOwn_IsInTheState_WhileTheToolIsOpen()
    {
        var tee = MarkedTee(wholeJunction: true);
        _feed.Frame(toolOpen: true);
        Assert.Equal(0, _feed.State.LostMarks);

        _network.Transition(tee.South, RoadSectionState.Dismantled);
        PublishAndTake();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Equal(1, _feed.State.LostMarks);
        _feed.Frame(toolOpen: false);
        Assert.Equal(0, _feed.State.LostMarks);
    }

    // CA-H142-7: with nothing marked left, the notice lasts as long as the plan it arrived over.
    [Theory]
    [InlineData(SubTool.Edit)]
    [InlineData(SubTool.Draw)]
    public void TheLostMarks_WithNoneLeft_AreForgottenWhenThePlanChanges(SubTool subTool)
    {
        _subTool = subTool;
        var tee = MarkedTee();
        Lose(tee.South);
        _feed.Frame(toolOpen: true);
        Assert.Equal(1, _feed.State.LostMarks);

        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Equal(0, _feed.State.LostMarks);
    }

    // CA-H142-7: with marks left, the notice stays with them.
    [Fact]
    public void TheLostMarks_WithOthersLeft_AreStillSaidWhenAPlanComesBack()
    {
        var tee = MarkedTee(wholeJunction: true);
        Lose(tee.South);

        Draw();
        _feed.Frame(toolOpen: true);

        Assert.Equal(1, _feed.State.LostMarks);
    }

    // CA-H142-8: a plan that comes back takes the buttons, so discarding would empty it.
    [Fact]
    public void WhatIsDiscarded_ChangesWhenAPlanComesBackOverTheMarks()
    {
        MarkedTee();
        _subTool = SubTool.Draw;
        var asked = _feed.Discardable;

        Draw();

        Assert.NotEqual(asked, _feed.Discardable);
    }

    // CA-H142-8
    [Fact]
    public void WhatIsDiscarded_ChangesWithThePlan()
    {
        StartTheValley();
        Draw();
        var asked = _feed.Discardable;

        Draw();

        Assert.NotEqual(asked, _feed.Discardable);
    }

    // CA-H142-8
    [Fact]
    public void WhatIsDiscarded_ChangesWithTheMarks_AndNotWithThePlanBelow()
    {
        var tee = MarkedTee(wholeJunction: true);
        var asked = _feed.Discardable;

        Draw();
        Assert.Equal(asked, _feed.Discardable);
        Lose(tee.South);

        Assert.NotEqual(asked, _feed.Discardable);
    }

    // CA-H142-8: a publication that changes nothing marked does not close the dialog.
    [Fact]
    public void WhatIsDiscarded_StaysWithAPublicationThatLeavesTheMarks()
    {
        var tee = MarkedTee();
        var asked = _feed.Discardable;

        Lose(tee.West);

        Assert.Equal(asked, _feed.Discardable);
    }

    // CA-H145-6: with nothing marked again, the reason lasts as long as the plan it arrived over.
    [Theory]
    [InlineData(SubTool.Edit)]
    [InlineData(SubTool.Draw)]
    public void AnEraseTurnedDown_WithNothingBack_IsForgottenWhenThePlanChanges(SubTool subTool)
    {
        _subTool = subTool;
        var tee = MarkedTee();
        _feed.Confirm();
        _feed.AcceptErase();
        _network.Transition(tee.South, RoadSectionState.Dismantled);
        TurnDownTheErase();
        _feed.Frame(toolOpen: true);
        Assert.NotNull(_feed.State.Outcome);

        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Null(_feed.State.Outcome);
    }

    // CA-H145-6: with the marks back, the reason stays with them.
    [Fact]
    public void AnEraseTurnedDown_WithTheMarksBack_IsStillSaidWhenThePlanChanges()
    {
        MarkedTee();
        _feed.Confirm();
        _feed.AcceptErase();
        TurnDownTheErase();

        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
        _feed.Frame(toolOpen: true);

        Assert.Equal(new TextKey("tools.rejected.erase.not_editable"), _feed.State.Outcome);
    }

    // CA-H145-3: the dialog was about the marks, whoever has the buttons when it is accepted.
    [Fact]
    public void IfThePlanTakesTheButtons_WithTheDialogOpen_AcceptingStillSendsTheMarks()
    {
        var tee = MarkedTee();
        _subTool = SubTool.Draw;
        _feed.Confirm();
        Draw();

        _feed.AcceptErase();

        var sent = Assert.IsType<DeleteSegmentsCommand>(Assert.Single(_inbox.Submitted));
        Assert.Equal(Ids(tee.South), sent.Sections.Select(section => section.Value));
        Assert.Single(_asked);
    }

    // CA-H145-2: with an erasure in the queue, the next dialog counts the junction once, when it goes.
    [Theory]
    [InlineData(false, 1, 0)]
    [InlineData(true, 0, 1)]
    public void WithAnErasureInTheQueue_TheNextDialog_CountsTheJunctionsLeft(bool cross, int first, int second)
    {
        var tee = MarkedTee();
        if (cross)
        {
            Built(_network.Section(tee.South).Start, Node(50, 40));
            PublishAndTake();
        }

        _feed.Confirm();
        _feed.AcceptErase();
        _edit.Mark(new(RoadSelectionKind.Section, tee.West.Value));
        _feed.Confirm();

        Assert.Equal([first, second], _asked.Select(summary => summary.Junctions));
    }

    private void Lose(RoadSectionId section)
    {
        _network.Transition(section, RoadSectionState.Dismantled);
        PublishAndTake();
    }

    private void TurnDownTheErase()
    {
        _outcomes.Add(new CommandOutcome(
            new(CommandOrigin.Player, default, 1), false, EditRoadRejections.NotEditable, 0));
        PublishAndTake();
    }

    private (bool HasPlan, bool CanUndo, bool CanRedo) Buttons() => (_feed.HasPlan, _feed.CanUndo, _feed.CanRedo);

    private int Points() => _plan.Strokes.Sum(stroke => stroke.Points.Count);

    private static IEnumerable<long> Ids(params RoadSectionId[] sections) =>
        sections.Select(section => section.Value).Order();

    // Three built sections of 10 m that meet, published, with the southern one marked, or all of them; the tool open.
    private (RoadSectionId West, RoadSectionId East, RoadSectionId South) MarkedTee(bool wholeJunction = false)
    {
        var centre = Node(50, 50);
        var tee = (West: Built(Node(40, 50), centre), East: Built(centre, Node(60, 50)),
            South: Built(centre, Node(50, 60)));
        StartTheValley();
        _feed.Frame(toolOpen: true);
        var selection = wholeJunction
            ? new RoadSelection(RoadSelectionKind.Node, centre.Value)
            : new RoadSelection(RoadSelectionKind.Section, tee.South.Value);
        Assert.Equal(EraseRefusal.None, _edit.Mark(selection));
        return tee;
    }

    private RoadNodeId Node(int xM, int zM) => _network.AddNode(new(xM * 1_000, zM * 1_000), 0);

    private RoadSectionId Built(RoadNodeId start, RoadNodeId end)
    {
        Mm2[] ends = [_network.Node(start).Position, _network.Node(end).Position];
        var id = _network.AddSection(new RoadSectionDraft(
            _network.AddRoad(), start, end, 0, 2_000, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new StrokePoint(ends[0]), new StrokePoint(ends[1])], [default])));
        _network.Transition(id, RoadSectionState.UnderConstruction);
        _network.Transition(id, RoadSectionState.Built);
        return id;
    }
}
