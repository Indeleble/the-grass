using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088b: the terrain feed chained with the roads feed over one capture builder.</summary>
public class TerrainToolFeedTests
{
    private readonly TerrainHarness _game = new();
    private readonly RecordingView _view;
    private readonly TerrainToolFeed _terrain;
    private readonly RoadToolFeed _roads;
    private readonly ToolPlan _roadPlan = new(minPointSpacingMm: 1000);

    public TerrainToolFeedTests()
    {
        _view = new RecordingView(_game.View);
        _terrain = new TerrainToolFeed(_view, _game.Controller);
        var world = new RoadToolWorld(null, _ => throw new NotSupportedException(), TerrainHarness.Shape, 0);
        var roads = new RoadPlanController(_roadPlan, _game.Capture, _game.Orders, world);
        _roads = new RoadToolFeed(_terrain, _game.Capture, roads);

        _roads.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        _game.PublishFull();
        TakeAll();
    }

    [Fact]
    public void WithTheTerrainToolOpen_TheRegionOfTheTrenchAndItsMarginIsDeclared()
    {
        _game.Draw();

        Frame(roads: false, terrain: true);
        Frame(roads: false, terrain: true);

        Assert.Equal([0, 1, 2, 4, 5, 6, 8, 9, 10], Declared.ToolRegionChunks);
        Assert.True(Declared.NeedsFullSnapshot);
    }

    [Fact]
    public void WithTheRoadsToolOpen_TheRegionIsThatOfTheRoads()
    {
        _game.Draw();
        _roadPlan.PlacePoint(100, 100);
        _roadPlan.PlacePoint(110, 100);
        Frame(roads: false, terrain: true);

        Frame(roads: true, terrain: false);
        Frame(roads: true, terrain: false);

        Assert.Contains(15, Declared.ToolRegionChunks);
        Assert.DoesNotContain(0, Declared.ToolRegionChunks);
    }

    // The roads tool asks right after declaring, before the terrain frame of the same frame: what the shared builder
    // holds then has to be the region of the roads, or it would not wait for its own chunks.
    [Fact]
    public void SwitchingToTheRoads_LeavesTheirRegionInTheSharedCapture()
    {
        _game.Draw();
        Frame(roads: false, terrain: true);
        _roadPlan.PlacePoint(100, 100);
        _roadPlan.PlacePoint(110, 100);

        _roads.Frame(toolOpen: true);

        Assert.Contains(15, _game.Capture.Region);
        Assert.DoesNotContain(0, _game.Capture.Region);
    }

    [Fact]
    public void WithBothToolsClosed_NoRegionIsDeclared()
    {
        _game.Draw();
        Frame(roads: false, terrain: true);
        Assert.NotEmpty(Declared.ToolRegionChunks);

        Frame(roads: false, terrain: false);

        Assert.Empty(Declared.ToolRegionChunks);
    }

    [Fact]
    public void AFrameWithNothingNew_DeclaresNothingAndAllocatesNothing()
    {
        Answered();
        var interests = _view.Interests.Count;

        var before = GC.GetAllocatedBytesForCurrentThread();
        var changed = false;
        for (var frame = 0; frame < 100; frame++)
        {
            changed |= _roads.Frame(toolOpen: false);
            changed |= _terrain.Frame(toolOpen: true);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.False(changed);
        Assert.Equal(interests, _view.Interests.Count);
    }

    [Fact]
    public void AnAnsweredPlan_GivesResultAndSummary()
    {
        Answered();

        Assert.True(_terrain.Result!.Succeeded);
        Assert.Equal(0, _terrain.Summary!.Problems);
        Assert.Equal((true, true, false), (_terrain.HasPlan, _terrain.CanUndo, _terrain.IsCalculating));
    }

    // CA-H151-3: the terrain tool already leaves a single point unevaluated, placed or left by undoing.
    [Fact]
    public void APlanOfASinglePoint_IsNotCalculating_AndHasNoSummary()
    {
        _game.Plan.PlacePoint(40, 41);
        Frame(roads: false, terrain: true);
        Assert.Equal((true, false), (_terrain.HasPlan, _terrain.IsCalculating));

        _game.Plan.PlacePoint(50, 41);
        Frame(roads: false, terrain: true);
        _game.PublishStep();
        TakeAll();
        Frame(roads: false, terrain: true);
        Frame(roads: false, terrain: true);
        Assert.NotNull(_terrain.Summary);

        _terrain.Undo();
        Frame(roads: false, terrain: true);

        Assert.False(_terrain.IsCalculating);
        Assert.Null(_terrain.Summary);
    }

    // CA-19: 5 points, two undone and one redone.
    [Fact]
    public void UndoAndRedo_ActOnThePlan()
    {
        foreach (var x in new[] { 40, 44, 48, 52, 56 })
        {
            _game.Plan.PlacePoint(x, 41);
        }

        Frame(roads: false, terrain: true);
        _terrain.Undo();
        _terrain.Undo();
        _terrain.Redo();

        Assert.Equal(4, _game.Plan.CurrentStroke.Count);
    }

    [Fact]
    public void Discard_EmptiesThePlanAndItsSummary()
    {
        Answered();

        _terrain.Discard();

        Assert.True(_terrain.Frame(toolOpen: true));
        Assert.Equal((PlanState.Empty, false), (_game.Plan.State, _terrain.HasPlan));
        Assert.Null(_terrain.Summary);
    }

    [Fact]
    public void Closed_ShowsNothingAndItsButtonsDoNothing()
    {
        Answered();
        _game.Plan.PlacePoint(60, 41);
        _game.Plan.Undo();
        Frame(roads: false, terrain: false);
        var version = _game.Plan.Version;

        _terrain.Undo();
        _terrain.Redo();
        _terrain.Discard();
        _terrain.Confirm();
        Frame(roads: false, terrain: false);

        Assert.Equal((version, true), (_game.Plan.Version, _game.Plan.HasContent));
        Assert.Equal((false, false), (_terrain.HasPlan, _terrain.IsCalculating));
        Assert.Null(_terrain.Summary);
        Assert.Null(_terrain.Outcome);
        Assert.Empty(_game.Inbox.Submitted);
    }

    [Fact]
    public void Confirm_ThenClosingBeforeTheRevalidationIsTaken_StillSendsTheOrder()
    {
        Answered();

        _terrain.Confirm();
        Frame(roads: false, terrain: false);

        Assert.IsType<ConfirmWorkOrderCommand>(Assert.Single(_game.Inbox.Submitted));
    }

    // A plan returned or not sent: the status of the panel, as with roads.
    [Fact]
    public void Status_OfAPlanThatChanged_IsThatOfTheRoads()
    {
        Answered();
        _game.Order = TerrainHarness.Answer(WorkOrderRejections.OverlapsWorkOrder);

        _terrain.Confirm();
        _terrain.Frame(toolOpen: true);

        Assert.Equal("tools.status.plan_changed", _terrain.Status?.Value);
    }

    // The codes of a work order are not those of a road order: a returned trench must not read as a road.
    [Theory]
    [InlineData(1, "tools.terrain_reason.not_on_map")]
    [InlineData(4, "tools.terrain_reason.overlaps_work_order")]
    [InlineData(-1, "tools.rejected.result_changed")]
    public void Status_OfAReturnedOrder_SaysWhyInTheTextsOfTheTerrain(int code, string key)
    {
        Answered();
        _terrain.Confirm();
        _terrain.Frame(toolOpen: true);
        var ticket = Assert.Single(_game.Orders.Queued).Ticket;

        _game.Outcomes.Add(new CommandOutcome(ticket, false, new ReasonCode(code), 0));
        _game.PublishStep();
        TakeAll();
        _terrain.Frame(toolOpen: true);

        Assert.Equal(key, _terrain.Status?.Value);
        Assert.True(_terrain.HasPlan);
    }

    // The frame that gets a rejected plan back still has no region for it: it waits, it does not ask over chunks the
    // replica has forgotten.
    [Fact]
    public void ARejectedPlanComingBack_CalculatesUntilItsRegionArrives()
    {
        Answered();
        _terrain.Confirm();
        _terrain.Frame(toolOpen: true);
        var ticket = Assert.Single(_game.Orders.Queued).Ticket;
        _game.Outcomes.Add(new CommandOutcome(ticket, false, WorkOrderRejections.OverlapsWorkOrder, 0));
        _game.PublishStep();
        TakeAll();

        _terrain.Frame(toolOpen: true);

        Assert.True(_terrain.IsCalculating);
        Assert.Null(_terrain.Summary);
    }

    // CA-H089b2-5: the plan is asked about also with another sub-tool, so back in the excavation it is answered.
    [Fact]
    public void BackInTheExcavation_ThePlanIsAlreadyAnswered()
    {
        _game.Plan.PlacePoint(40, 41);
        _game.Plan.PlacePoint(50, 41);
        Frame(roads: false, terrain: true);
        _game.PublishStep();
        TakeAll();
        Frame(roads: false, terrain: true);
        Frame(roads: false, terrain: true);
        Assert.NotNull(_terrain.Result);
        _game.ChooseSubTool(SubTool.Fill);
        Frame(roads: false, terrain: true);
        _game.PublishStep();
        TakeAll();
        Frame(roads: false, terrain: true);

        _game.ChooseSubTool(SubTool.Excavate);
        Frame(roads: false, terrain: true);

        Assert.False(_terrain.IsCalculating);
        Assert.Equal(_game.Plan.Version, _terrain.Result?.Version);
    }

    private ViewInterest Declared => _view.Interests[^1];

    // As the valley does each frame: the publications first, then each tool.
    private void Frame(bool roads, bool terrain)
    {
        _roads.Frame(roads);
        _terrain.Frame(terrain);
    }

    private void Answered()
    {
        _game.Draw();
        Frame(roads: false, terrain: true);
        _game.PublishStep();
        TakeAll();
        Frame(roads: false, terrain: true);
        Frame(roads: false, terrain: true);
        Assert.NotNull(_terrain.Result);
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
