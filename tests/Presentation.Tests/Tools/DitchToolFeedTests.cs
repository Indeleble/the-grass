using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 016a: the ditch feed chained under the terrain and the roads feeds.</summary>
public class DitchToolFeedTests
{
    private readonly DitchHarness _ditch = new();
    private readonly RecordingView _view;
    private readonly DitchToolFeed _feed;
    private readonly TerrainToolFeed _terrain;
    private readonly RoadToolFeed _roads;
    private readonly ToolPlan _roadPlan = new(minPointSpacingMm: 1000);

    public DitchToolFeedTests()
    {
        _view = new RecordingView(_ditch.Ground.View);
        _feed = new DitchToolFeed(_view, _ditch.Controller, TerrainHarness.Shape);
        _terrain = new TerrainToolFeed(_feed, _ditch.Ground.Controller);
        var world = new RoadToolWorld(null, _ => throw new NotSupportedException(), TerrainHarness.Shape, 0);
        var roads = new RoadPlanController(_roadPlan, _ditch.Ground.Capture, _ditch.Ground.Orders, world);
        _roads = new RoadToolFeed(_terrain, _ditch.Ground.Capture, roads);

        _roads.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        _ditch.Ground.PublishFull();
        TakeAll();
    }

    [Fact]
    public void TwoPointsAndSomeFrames_GiveTheSummaryAndTheStateOfThePanel()
    {
        Answered();

        Assert.Equal((0, false), (_feed.Summary?.Problems, _feed.Summary?.QueryFailed));
        Assert.Equal(
            (true, true, false, false),
            (_feed.State.HasPlan, _feed.State.CanUndo, _feed.State.CanRedo, _feed.State.IsCalculating));
        Assert.Same(_feed.Summary, _feed.State.Summary);
    }

    [Fact]
    public void Open_DeclaresTheRegionOfThePlanWithTheInterestFromAbove()
    {
        _ditch.DrawStroke((40, 41), (50, 41));

        Frame(ToolKind.Ditches);

        Assert.Equal([0, 1, 2, 4, 5, 6, 8, 9, 10], Declared.ToolRegionChunks);
        Assert.True(Declared.NeedsFullSnapshot);
    }

    [Fact]
    public void BeforeItsRegionArrives_ItIsCalculating()
    {
        _ditch.DrawStroke((40, 41), (50, 41));

        Frame(ToolKind.Ditches);

        Assert.True(_feed.State.IsCalculating);
        Assert.Null(_feed.Summary);
    }

    [Fact]
    public void Closed_DeclaresNoRegionShowsNothingAndItsButtonsDoNothing()
    {
        Answered();
        var strokes = _ditch.Plan.Strokes.Count;
        _ditch.Plan.Undo();
        _ditch.Plan.Redo();
        Frame(null);
        var version = _ditch.Plan.Version;

        _feed.Undo();
        _feed.Redo();
        _feed.Discard();
        _feed.Confirm();
        Frame(null);

        Assert.Empty(Declared.ToolRegionChunks);
        Assert.Null(_feed.Summary);
        Assert.Equal(PanelPlanState.Empty, _feed.State);
        Assert.Equal((version, strokes), (_ditch.Plan.Version, _ditch.Plan.Strokes.Count));
        Assert.Empty(_ditch.Sent);
    }

    [Fact]
    public void Open_UndoRedoAndDiscardActOnTheDitchPlan()
    {
        _ditch.Draw((40, 41), (44, 41), (48, 41));
        Frame(ToolKind.Ditches);

        _feed.Undo();
        Assert.Equal(2, _ditch.Plan.CurrentStroke.Count);
        _feed.Redo();
        Assert.Equal(3, _ditch.Plan.CurrentStroke.Count);
        _feed.Discard();

        Assert.True(_feed.Frame(ToolKind.Ditches));
        Assert.Equal((PlanState.Empty, false), (_ditch.Plan.State, _feed.State.HasPlan));
        Assert.Null(_feed.Summary);
    }

    [Theory]
    [InlineData(ToolKind.Roads)]
    [InlineData(ToolKind.Terrain)]
    public void WithAnotherToolOpen_ItsRegionDoesNotChange(ToolKind other)
    {
        _ditch.Ground.Draw(fromX: 40, z: 9);
        _roadPlan.PlacePoint(100, 100);
        _roadPlan.PlacePoint(110, 100);
        Frame(other);
        Frame(other);
        var alone = Declared.ToolRegionChunks.ToArray();
        _ditch.DrawStroke((40, 41), (50, 41));
        Frame(ToolKind.Ditches);
        Assert.Contains(9, Declared.ToolRegionChunks);

        Frame(other);
        Frame(other);

        Assert.NotEmpty(alone);
        Assert.Equal(alone, Declared.ToolRegionChunks);
    }

    [Fact]
    public void Confirm_SendsTheOrderEmptiesThePlanAndLeavesTheOtherPlans()
    {
        _ditch.Ground.Draw();
        _roadPlan.PlacePoint(100, 100);
        _roadPlan.PlacePoint(110, 100);
        Answered();
        var (terrainVersion, roadVersion) = (_ditch.Ground.Plan.Version, _roadPlan.Version);

        _feed.Confirm();
        Frame(ToolKind.Ditches);

        Assert.Single(_ditch.Sent);
        Assert.Equal((PlanState.Empty, 1), (_ditch.Plan.State, _feed.State.Queued));
        Assert.Equal((terrainVersion, roadVersion), (_ditch.Ground.Plan.Version, _roadPlan.Version));
    }

    [Fact]
    public void Confirm_ThenClosingBeforeTheRevalidationIsTaken_StillSendsTheOrder()
    {
        Answered();

        _feed.Confirm();
        Frame(null);

        Assert.Single(_ditch.Sent);
    }

    [Fact]
    public void Status_OfAReturnedOrder_SaysWhyInTheTextsOfTheDitches_AlsoReadWhileClosed()
    {
        Answered();
        _feed.Confirm();
        Frame(ToolKind.Ditches);
        var ticket = Assert.Single(_ditch.Ground.Orders.Queued).Ticket;
        Frame(null);

        _ditch.Ground.Outcomes.Add(
            new CommandOutcome(ticket, false, DitchReasons.CodeOf(DitchReasons.TooDeep, trace: 0), 0));
        _ditch.Ground.PublishStep();
        TakeAll();
        Frame(null);
        Frame(ToolKind.Ditches);

        Assert.Equal("tools.ditch_reason.ditch_too_deep", _feed.State.Outcome?.Value);
        Assert.True(_feed.State.HasPlan);
    }

    [Fact]
    public void Status_OfAPlanWithNoPreviewSeen_IsThatOfTheRoads()
    {
        _ditch.DrawStroke((40, 41), (50, 41));
        Frame(ToolKind.Ditches);
        _ditch.Ground.PublishStep();
        TakeAll();

        _feed.Confirm();
        Frame(ToolKind.Ditches);

        var expected = RoadRejectionTexts.StatusOf(_ditch.Controller.Outcome);
        Assert.NotNull(expected);
        Assert.Equal(expected, _feed.Status);
    }

    [Fact]
    public void TheBandOfEachStroke_IsAsWideAsTheDitchAndOfNoClass()
    {
        _ditch.DrawStroke((40, 41), (50, 41));
        _ditch.Draw((40, 45), (50, 45));
        Frame(ToolKind.Ditches);

        var drawing = _feed.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.False(drawing.IsPending);
        Assert.Equal(2, drawing.Pieces.Pieces.Length);
        Assert.All(drawing.Pieces.Pieces, piece => Assert.Equal(PlanMarkClass.Unknown, piece.Class));
        Assert.Equal(
            [40_750, 41_250, 44_750, 45_250],
            drawing.Pieces.Vertices.Select(vertex => vertex.Z).Distinct().Order());
    }

    [Fact]
    public void TheBand_IsGivenOncePerChange_AndAsPendingWithAnotherToolOpen()
    {
        _ditch.DrawStroke((40, 41), (50, 41));
        Frame(ToolKind.Ditches);
        var first = _feed.TakeDrawing();
        Frame(ToolKind.Ditches);
        Assert.NotNull(first);
        Assert.Null(_feed.TakeDrawing());

        Frame(ToolKind.Terrain);
        var faded = _feed.TakeDrawing();

        Assert.True(faded?.IsPending);
        Assert.Same(first.Pieces, faded!.Pieces);
    }

    [Fact]
    public void WithNoToolOpen_ThePlanIsNotDrawn_AndComesBackOnOpeningAnyTool()
    {
        _ditch.DrawStroke((40, 41), (50, 41));
        Frame(ToolKind.Terrain);
        _feed.TakeDrawing();

        Frame(null);
        var closed = _feed.TakeDrawing();
        Frame(null);
        var stillClosed = _feed.TakeDrawing();
        Frame(ToolKind.Roads);
        var reopened = _feed.TakeDrawing();

        Assert.NotNull(closed);
        Assert.Empty(closed.Pieces.Pieces);
        Assert.Null(stillClosed);
        Assert.NotNull(reopened);
        Assert.True(reopened.IsPending);
        Assert.Single(reopened.Pieces.Pieces);
    }

    [Theory]
    [InlineData(ToolKind.Ditches)]
    [InlineData(ToolKind.Terrain)]
    public void OnNewGround_TheBandIsGivenAgainOnceAsAnotherSet(ToolKind open)
    {
        _ditch.DrawStroke((40, 41), (50, 41));
        Frame(open);
        var before = _feed.TakeDrawing();

        _ditch.Ground.PublishStep();
        TakeAll();
        Frame(open);
        var after = _feed.TakeDrawing();

        // The view only lays the pieces on the ground again when they are another object.
        Assert.NotNull(before);
        Assert.NotNull(after);
        Assert.NotSame(before.Pieces, after.Pieces);
        Assert.Equal(before.Pieces.Vertices, after.Pieces.Vertices);
        Assert.Null(_feed.TakeDrawing());
    }

    [Fact]
    public void OnNewGround_WithNothingDrawn_NothingIsGiven()
    {
        Frame(ToolKind.Ditches);
        _feed.TakeDrawing();

        _ditch.Ground.PublishStep();
        TakeAll();
        Frame(ToolKind.Ditches);

        Assert.Null(_feed.TakeDrawing());
    }

    [Fact]
    public void AFrameWithNothingNew_DeclaresNothingAndAllocatesNothing()
    {
        Answered();
        var interests = _view.Interests.Count;
        _feed.TakeDrawing();

        var before = GC.GetAllocatedBytesForCurrentThread();
        var changed = false;
        for (var frame = 0; frame < 100; frame++)
        {
            changed |= _feed.Frame(ToolKind.Ditches);
            changed |= _feed.TakeDrawing() is not null;
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.False(changed);
        Assert.Equal(interests, _view.Interests.Count);
        Assert.NotNull(_feed.Summary);
    }

    private ViewInterest Declared => _view.Interests[^1];

    // As the game does each frame: the roads, the terrain and then the ditches.
    private void Frame(ToolKind? active)
    {
        _roads.Frame(active == ToolKind.Roads);
        _terrain.Frame(active == ToolKind.Terrain);
        _feed.Frame(active);
    }

    private void Answered()
    {
        _ditch.DrawStroke((40, 41), (50, 41));
        Frame(ToolKind.Ditches);
        _ditch.Ground.PublishStep();
        TakeAll();
        Frame(ToolKind.Ditches);
        Frame(ToolKind.Ditches);
        Assert.NotNull(_feed.Summary);
    }

    private void TakeAll()
    {
        while (_roads.TryTakeNext(out var publication))
        {
            _roads.Release(publication);
        }
    }

    private sealed class RecordingView(ISimulationView inner) : ISimulationView
    {
        public List<ViewInterest> Interests { get; } = [];

        public GameStatePublication GameState => inner.GameState;

        public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication) => inner.TryTakeNext(out publication);

        public void Release(StepPublication publication) => inner.Release(publication);

        public void SetInterest(ViewInterest interest)
        {
            Interests.Add(interest);
            inner.SetInterest(interest);
        }
    }
}
