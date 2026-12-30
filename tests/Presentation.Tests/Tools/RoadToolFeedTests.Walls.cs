using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 157-2: the walls marked in Edit, through the feed.</summary>
public partial class RoadToolFeedTests
{
    private readonly List<StandingWall> _standing = [];
    private readonly List<int> _demolitions = [];
    private readonly WallDemolitionController _wallMarks;

    // Only the simulation builds one: the walls of a real one need a finished work order.
    private static PublishedEarthworks Earthworks(ImmutableArray<StandingWall> walls) =>
        (PublishedEarthworks)Activator.CreateInstance(
            typeof(PublishedEarthworks),
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            [
                ImmutableArray<PublishedWorkOrder>.Empty, walls, ImmutableArray<PublishedStockpile>.Empty,
                ImmutableArray<ClearingStore>.Empty, 1L,
            ],
            culture: null)!;

    // Also with the tool closed.
    [Fact]
    public void EveryPublication_ReachesTheWalls_WithTheToolClosed()
    {
        StandingWall(3, 10);
        StartTheValley();
        _feed.Frame(toolOpen: false);

        Assert.True(_wallMarks.Mark(new(12_000, 10_000), 1_000));
    }

    [Fact]
    public void Confirm_WithWallsMarked_AsksWithTheirCount_AndSendsNothing()
    {
        MarkedWalls(3, 7);

        _feed.Confirm();

        Assert.Equal([2], _demolitions);
        Assert.Empty(_inbox.Submitted);
        Assert.Empty(_asked);
    }

    [Fact]
    public void AcceptingTheDialog_SendsTheDemolitions_Once()
    {
        MarkedWalls(3, 7);
        _feed.Confirm();

        _feed.AcceptDemolition();
        _feed.AcceptDemolition();

        Assert.Equal(
            [new WallId(3), new WallId(7)], _inbox.Submitted.Cast<DemolishWallCommand>().Select(one => one.Wall));
        Assert.Empty(_wallMarks.Marked);
    }

    [Fact]
    public void ClosingTheDialog_LeavesTheMarks_AndNothingIsSentLater()
    {
        MarkedWalls(3);
        _feed.Confirm();

        _feed.CancelDemolition();
        _feed.AcceptDemolition();

        Assert.Empty(_inbox.Submitted);
        Assert.Single(_wallMarks.Marked);
    }

    [Fact]
    public void ClosingTheTool_DropsTheDialogOfTheWalls()
    {
        MarkedWalls(3);
        _feed.Confirm();
        _feed.Frame(toolOpen: false);
        _feed.Frame(toolOpen: true);

        _feed.AcceptDemolition();

        Assert.Empty(_inbox.Submitted);
    }

    [Fact]
    public void IfTheMarkedWallsChange_WithTheDialogOpen_AcceptingAsksAgain()
    {
        MarkedWalls(3, 7);
        _feed.Confirm();
        _standing.RemoveAll(section => section.Wall == new WallId(7));
        PublishAndTake();

        _feed.AcceptDemolition();

        Assert.Empty(_inbox.Submitted);
        Assert.Equal([2, 1], _demolitions);
    }

    // Walls have no history: only discarding takes the mark away.
    [Fact]
    public void WithWallsMarked_ThePanelCanConfirmAndDiscard_ButNotUndo()
    {
        MarkedWalls(3);

        Assert.Equal((true, false, false), Buttons());
        Assert.False(_feed.IsCalculating);
        Assert.Null(_feed.State.Summary);
        _feed.Undo();
        _feed.Redo();
        Assert.Single(_wallMarks.Marked);

        _feed.Discard();

        Assert.Empty(_wallMarks.Marked);
        Assert.Equal((false, false, false), Buttons());
    }

    [Fact]
    public void AMarkedWall_IsAChangeOfTheFrame_AndOfWhatIsDiscarded()
    {
        StandingWall(3, 10);
        StartTheValley();
        _feed.Frame(toolOpen: true);
        var asked = _feed.Discardable;

        _wallMarks.Mark(new(12_000, 10_000), 1_000);

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.False(_feed.Frame(toolOpen: true));
        Assert.NotEqual(asked, _feed.Discardable);
    }

    // The road marks first: their dialog says what is destroyed; the walls stay for the next confirmation.
    [Fact]
    public void WithRoadsAndWallsMarked_TheRoadsAreAskedFirst()
    {
        StandingWall(3, 10);
        MarkedTee();
        _wallMarks.Mark(new(12_000, 10_000), 1_000);

        _feed.Confirm();
        _feed.AcceptErase();
        _feed.Confirm();

        Assert.Single(_asked);
        Assert.Equal([1], _demolitions);
    }

    [Theory]
    [InlineData(SubTool.Edit)]
    [InlineData(SubTool.Draw)]
    public void ADemolitionTurnedDown_MarksTheWallAgain_AndSaysWhyInTheState(SubTool subTool)
    {
        _subTool = subTool;
        MarkedWalls(3);
        _feed.Confirm();
        _feed.AcceptDemolition();

        TurnDownTheDemolition(DemolishWallRejections.WallOrderUnfinished);

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Single(_wallMarks.Marked);
        Assert.Equal(new TextKey("tools.rejected.demolish.unfinished"), _feed.State.Outcome);
    }

    // With the wall gone there is nothing to act on: the reason lasts as long as the plan it arrived over.
    [Fact]
    public void ADemolitionTurnedDown_WithNothingBack_IsForgottenWhenThePlanChanges()
    {
        MarkedWalls(3);
        _feed.Confirm();
        _feed.AcceptDemolition();
        _standing.Clear();
        TurnDownTheDemolition(DemolishWallRejections.NoSuchWall);
        _feed.Frame(toolOpen: true);
        Assert.NotNull(_feed.State.Outcome);

        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
        _feed.Frame(toolOpen: true);

        Assert.Null(_feed.State.Outcome);
    }

    private void TurnDownTheDemolition(ReasonCode reason)
    {
        _outcomes.Add(new CommandOutcome(new(CommandOrigin.Player, default, 1), false, reason, 0));
        PublishAndTake();
    }

    // A stretch of 2 m of the wall along x at the given depth.
    private void StandingWall(long id, int zM) =>
        _standing.Add(new StandingWall(new CellIndex(zM), new(0), new(10), StepDirection.South)
        {
            Wall = new WallId(id),
            Line = new WallStretch(new(10_000, zM * 1_000), new(14_000, zM * 1_000)),
        });

    // Walls 10 m apart, published, all marked, with the tool open.
    private void MarkedWalls(params long[] ids)
    {
        for (var index = 0; index < ids.Length; index++)
        {
            StandingWall(ids[index], 10 * (index + 1));
        }

        StartTheValley();
        _feed.Frame(toolOpen: true);
        for (var index = 0; index < ids.Length; index++)
        {
            Assert.True(_wallMarks.Mark(new(12_000, 10_000 * (index + 1)), 1_000));
        }
    }
}
