using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Stories tools 018b-1b and 018b-2a: the roads tool between the valley and the publication, frame by
/// frame, and its confirmation.</summary>
public partial class RoadToolFeedTests
{
    private const int ChunkSide = 16;
    private const int Cells = ChunkSide * ChunkSide;
    private const int Margin = 1;
    private const int FillDepths = 2;
    private const int AllChunks = 16;
    private const double InsideChunkFive = 40;

    // The relief was last edited before the first publication the tool sees: only the full snapshot carries it.
    private const long ReliefEditedAt = 1;

    private static readonly GridShape Shape = new(4 * ChunkSide, 4 * ChunkSide, ChunkSide);

    private readonly PublisherRegistry _registry = new();
    private readonly RecordingView _view;
    private readonly CaptureBuilder _capture = new(Shape, Margin, FillDepths);
    private readonly RoadNetwork _network = new(4, 4, ChunkSide * GridResolve.CellSizeMm);
    private readonly ToolPlan _plan = new(minPointSpacingMm: 1000);
    private readonly HeldExecutor _executor = new();
    private readonly SwitchableEvaluator _evaluator = new();
    private readonly RecordingInbox _inbox = new();
    private readonly OrderTracker _orders;
    private readonly RoadToolFeed _feed;
    private readonly RoadEditController _edit;
    private readonly List<CommandOutcome> _outcomes = [];
    private long _step = ReliefEditedAt;

    public RoadToolFeedTests()
    {
        _registry.Register(new FakePublisher(PublishTheWorld));
        _registry.Register(new RoadNetworkPublisher(_network));
        _view = new RecordingView(_registry.View);
        var world = new RoadToolWorld(new TestRules(), _ => new NoReaders(), Shape, 0)
        {
            NewExecutor = () => _executor,
            EvaluatorFor = _ => _evaluator,
        };
        _orders = new OrderTracker(_inbox);
        var controller = new RoadPlanController(_plan, _capture, _orders, world);
        _edit = new RoadEditController(_plan, _inbox);
        _wallMarks = new WallDemolitionController(_inbox, Shape);
        _feed = new RoadToolFeed(_view, _capture, controller, _edit, () => _subTool) { Walls = _wallMarks };
        _feed.EraseConfirmationRequested += _asked.Add;
        _feed.DemolitionConfirmationRequested += _demolitions.Add;

        // As the valley does when it is built: it asks for the whole replica once.
        _feed.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
    }

    // CA-H018b1-5
    [Fact]
    public void TheFullSnapshotTheValleyTakesBeforeTheToolOpens_ReachesTheReplicaOfTheTool()
    {
        StartTheValley();
        Draw();
        _feed.Frame(toolOpen: true);

        PublishAndTake();

        var outcome = _capture.Build([5]);
        Assert.Null(outcome.Error);
    }

    // CA-H018b1-5: the region is added to the interest of the valley, which keeps asking for its snapshot.
    [Fact]
    public void TheDeclaredRegion_KeepsTheInterestOfTheValley()
    {
        StartTheValley();
        Draw();

        _feed.Frame(toolOpen: true);

        var declared = _view.Interests[^1];
        Assert.True(declared.NeedsFullSnapshot);
        Assert.Equal([0, 1, 2, 4, 5, 6, 8, 9, 10], declared.ToolRegionChunks);
    }

    // CA-H018b1-2
    [Fact]
    public void WithTheToolClosed_TheDeclaredRegionIsEmpty()
    {
        StartTheValley();
        Draw();
        _feed.Frame(toolOpen: true);
        Assert.NotEmpty(_view.Interests[^1].ToolRegionChunks);

        _feed.Frame(toolOpen: false);

        var declared = _view.Interests[^1];
        Assert.Empty(declared.ToolRegionChunks);
        Assert.True(declared.NeedsFullSnapshot);
    }

    // CA-H018b-1
    [Fact]
    public void AChangeOfThePlan_IsAsked_AndItsAnswerIsTheResultAndTheSummary()
    {
        StartTheValley();
        Draw();
        _feed.Frame(toolOpen: true);
        TheQueryWaitsForTheRegion();
        PublishAndTake();
        _feed.Frame(toolOpen: true);
        _executor.Finish();

        Assert.True(_feed.Frame(toolOpen: true));

        Assert.Equal((_plan.Version, true), (_feed.Result!.Version, _feed.Result.Succeeded));
        Assert.Equal(1, _feed.Summary!.Problems);
        Assert.False(_feed.IsCalculating);
    }

    // CA-H018b-1: while the new version calculates the drawing has no answer and the panel keeps the previous one.
    [Fact]
    public void WhileThePlanIsAskedAgain_TheResultIsNone_AndThePanelKeepsThePreviousSummary()
    {
        AnsweredPlan();
        var previous = _feed.Summary;

        _plan.PlacePoint(InsideChunkFive + 20, InsideChunkFive);
        _feed.Frame(toolOpen: true);

        Assert.Null(_feed.Result);
        Assert.True(_feed.IsCalculating);
        Assert.Same(previous, _feed.Summary);
    }

    // CA-H018b-1: a plan that enters chunks not declared yet calculates until they arrive, and is never a failure.
    [Fact]
    public void APlanThatEntersChunksNotDeclaredYet_StaysCalculating_UntilItsRegionArrives()
    {
        AnsweredPlan();

        _plan.PlacePoint(InsideChunkFive + 64, InsideChunkFive);
        _feed.Frame(toolOpen: true);
        TheQueryWaitsForTheRegion();
        PublishAndTake();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);

        Assert.Contains(7, _view.Interests[^1].ToolRegionChunks);
        Assert.Equal((_plan.Version, true), (_feed.Result!.Version, _feed.Result.Succeeded));
    }

    // CA-H151-1: a single point draws no road, so nothing is asked and nothing calculates.
    [Fact]
    public void APlanOfASinglePoint_IsNotCalculating_AndHasNoSummary_UntilTheSecondPoint()
    {
        StartTheValley();
        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
        _feed.Frame(toolOpen: true);
        Assert.False(_feed.IsCalculating);
        PublishAndTake();
        _feed.Frame(toolOpen: true);

        Assert.False(_feed.State.IsCalculating);
        Assert.Null(_feed.State.Summary);
        Assert.True(_feed.HasPlan);

        _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive);
        _feed.Frame(toolOpen: true);

        Assert.True(_feed.IsCalculating);
    }

    // CA-H151-2
    [Fact]
    public void APlanUndoneToASinglePoint_IsNotCalculating_AndLosesItsSummary()
    {
        AnsweredPlan(() =>
        {
            _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
            _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive);
        });
        Assert.NotNull(_feed.Summary);

        _feed.Undo();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.False(_feed.IsCalculating);
        Assert.Null(_feed.Summary);
    }

    // CA-H018b1-3
    [Fact]
    public void AFrameWithNothingNew_ChangesNothing_AndAllocatesNothing()
    {
        AnsweredPlan();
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

    // CA-H018b1-6
    [Fact]
    public void ThePanelFacts_AreThoseOfThePlan_AndChangeWithItsVersion()
    {
        StartTheValley();
        _feed.Frame(toolOpen: true);
        Assert.Equal((false, false, false), (_feed.HasPlan, _feed.CanUndo, _feed.CanRedo));

        Draw();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Equal((true, true, false), (_feed.HasPlan, _feed.CanUndo, _feed.CanRedo));
    }

    // CA-H018b1-6
    [Fact]
    public void UndoAndRedo_ActOnThePlan()
    {
        StartTheValley();
        Draw();
        _feed.Frame(toolOpen: true);
        var drawn = _plan.Strokes.Count;

        _feed.Undo();
        _feed.Frame(toolOpen: true);
        var undone = (_plan.Strokes.Count, _feed.CanRedo);
        _feed.Redo();
        _feed.Frame(toolOpen: true);

        Assert.Equal((drawn - 1, true), undone);
        Assert.Equal((drawn, false), (_plan.Strokes.Count, _feed.CanRedo));
    }

    // CA-H018b1-6: the dialog of the panel already asked, so the plan is emptied.
    [Fact]
    public void Discard_EmptiesThePlan()
    {
        StartTheValley();
        Draw();
        _feed.Frame(toolOpen: true);

        _feed.Discard();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Equal((PlanState.Empty, false, false), (_plan.State, _feed.HasPlan, _feed.CanUndo));
    }

    // CA-H018b1-6: the summary of a discarded plan is not shown as the previous answer of the next one.
    [Fact]
    public void AfterDiscard_TheSummaryOfTheDiscardedPlanIsGone()
    {
        AnsweredPlan();

        _feed.Discard();
        _feed.Frame(toolOpen: true);

        Assert.Null(_feed.Summary);
    }

    // CA-H018b1-6: with the tool closed the panel acts on no plan, and shows none, nor the counts of its answer.
    [Fact]
    public void WithTheToolClosed_ThePanelShowsNoPlanNorItsSummary_AndUndoDoesNothing()
    {
        AnsweredPlan();
        Assert.NotNull(_feed.Summary);

        Assert.True(_feed.Frame(toolOpen: false));
        _feed.Undo();
        _feed.Discard();

        Assert.Equal((false, false), (_feed.HasPlan, _feed.CanUndo));
        Assert.Null(_feed.Summary);
        Assert.Equal(PlanState.Planned, _plan.State);
    }

    // CA-H018b-2a-1: the order goes and the tool is left empty, ready to draw another plan.
    [Fact]
    public void Confirm_WithAPlanWithNoProblems_SendsTheOrder_AndLeavesTheToolReadyForAnother()
    {
        _evaluator.Problems = false;
        AnsweredPlan();

        _feed.Confirm();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);

        Assert.IsType<BuildRoadCommand>(Assert.Single(_inbox.Submitted));
        Assert.Equal((PlanState.Empty, false), (_plan.State, _feed.HasPlan));
        Assert.Single(_orders.Queued);
    }

    // CA-H018b-2a-1
    [Fact]
    public void Confirm_WithThePlanInRed_SendsNothing_AndKeepsThePlan()
    {
        AnsweredPlan();

        _feed.Confirm();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);

        Assert.Empty(_inbox.Submitted);
        Assert.Equal(PlanState.Planned, _plan.State);
    }

    // CA-H081a-4: with the plan in red, Enter in the middle of a stroke sends nothing, as the button: the stroke is
    // finished and kept, and the outcome says where the problem is.
    [Fact]
    public void Enter_WithThePlanInRed_SendsNothing_AndKeepsTheStrokeInProgress()
    {
        var selector = new ToolSelector(_plan, new ToolPlan(1000), RoadToolInputTests.Profiles());
        var input = new RoadToolInput(selector, _plan, _ => null);
        input.ConfirmRequested += _feed.Confirm;
        selector.Select(ToolKind.Roads);
        AnsweredPlan();
        _plan.PlacePoint(InsideChunkFive, InsideChunkFive + 10);
        _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive + 10);
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);

        input.Confirm();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);

        Assert.Empty(_inbox.Submitted);
        Assert.Equal(2, _plan.Strokes.Count);
        Assert.Equal(ConfirmationResult.Problems, _feed.Outcome?.Result);
    }

    // CA-H018b-2a-1 (previa M-1): a confirmed plan is sent although the player closed the tool before the revalidation
    // answered, without waiting for the tool to be opened again.
    [Fact]
    public void Confirm_ThenClosingBeforeTheRevalidation_StillSendsTheOrder()
    {
        _evaluator.Problems = false;
        AnsweredPlan();

        _feed.Confirm();
        _feed.Frame(toolOpen: false);
        _executor.Finish();
        _feed.Frame(toolOpen: false);

        Assert.IsType<BuildRoadCommand>(Assert.Single(_inbox.Submitted));
        Assert.Equal(PlanState.Empty, _plan.State);
    }

    // CA-H018b-2a-1: as undo and discard, confirming acts on no plan with the tool closed.
    [Fact]
    public void Confirm_WithTheToolClosed_SendsNothing()
    {
        _evaluator.Problems = false;
        AnsweredPlan();
        _feed.Frame(toolOpen: false);

        _feed.Confirm();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);

        Assert.Empty(_inbox.Submitted);
        Assert.Equal(PlanState.Planned, _plan.State);
    }

    // CA-H018b-2a-2: what the order became arrives with a publication the valley takes with the tool closed.
    [Fact]
    public void EveryPublication_ReachesTheOrderTracker_AlsoWithTheToolClosed()
    {
        StartTheValley();
        _feed.Frame(toolOpen: false);
        var ticket = _orders.Submit(new BuildRoadCommand(), new OrderLabel(PlanConfirmation.ToolId, 1));

        _outcomes.Add(new CommandOutcome(ticket, true, ReasonCode.None, 0));
        PublishAndTake();

        Assert.Empty(_orders.Queued);
        Assert.Equal(OrderState.Applied, Assert.Single(_orders.TakeSettled(PlanConfirmation.ToolId)).State);
    }

    // CA-H133-9 and 11: Edit reads the network and what became of its orders in every publication, as the tracker of the
    // plan does.
    [Fact]
    public void EveryPublication_ReachesTheMarksOfEdit_AlsoWithTheToolClosed()
    {
        Mm2[] ends = [new(10_000, 10_000), new(20_000, 10_000)];
        var section = _network.AddSection(new RoadSectionDraft(
            _network.AddRoad(), _network.AddNode(ends[0], 0), _network.AddNode(ends[1], 0), 0, 2_000,
            RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new StrokePoint(ends[0]), new StrokePoint(ends[1])], [default])));
        StartTheValley();
        _feed.Frame(toolOpen: false);

        Assert.Equal(EraseRefusal.None, _edit.Mark(new(RoadSelectionKind.Section, section.Value)));
        _edit.Confirm();
        Assert.Equal([section.Value], _edit.Queued);
        _outcomes.Add(new CommandOutcome(new(CommandOrigin.Player, default, 1), false, EditRoadRejections.NotEditable, 0));
        PublishAndTake();

        Assert.Equal([section.Value], _edit.Marked);
        Assert.Equal(EditRoadRejections.NotEditable, _edit.Rejection);
    }

    // CA-H018b2b1-2: the queue is of the work, so it is there with the tool closed; the outcome is of the open tool.
    [Fact]
    public void TheQueue_IsShownWithTheToolOpenOrClosed_AndTheOutcomeOnlyWithItOpen()
    {
        SentPlan();
        Assert.Equal(ConfirmationResult.Sent, _feed.Outcome!.Result);

        _feed.Frame(toolOpen: false);

        Assert.Single(_feed.Queued);
        Assert.Null(_feed.Outcome);
    }

    // CA-H018b2b1-2: an order applied changes the queue, not the plan, and the frame says so.
    [Fact]
    public void AnOrderApplied_LeavesTheQueue_AndTheFrameSaysItChanged()
    {
        SentPlan();
        var ticket = Assert.Single(_orders.Queued).Ticket;

        _outcomes.Add(new CommandOutcome(ticket, true, ReasonCode.None, 0));
        PublishAndTake();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Empty(_feed.Queued);
    }

    // CA-H018b2b3-3: the mark of the queue in the world is drawn again only when this number changes.
    [Fact]
    public void TheQueuedVersion_ChangesWhenAnOrderJoinsOrLeaves_AndNotOtherwise()
    {
        var empty = _feed.QueuedVersion;
        SentPlan();
        var joined = _feed.QueuedVersion;

        _feed.Frame(toolOpen: false);
        var idle = _feed.QueuedVersion;
        _outcomes.Add(new CommandOutcome(Assert.Single(_orders.Queued).Ticket, true, ReasonCode.None, 0));
        PublishAndTake();
        _feed.Frame(toolOpen: false);

        Assert.NotEqual(empty, joined);
        Assert.Equal(joined, idle);
        Assert.NotEqual(joined, _feed.QueuedVersion);
    }

    // CA-H018b2b3-1: the mark follows the strokes of each queued plan, in metres of the map.
    [Fact]
    public void TheQueuedAxes_AreThoseOfTheStrokesOfEachOrder_InMetres()
    {
        SentPlan();

        var axis = Assert.Single(Assert.Single(_feed.QueuedAxes()));

        var points = Assert.Single(Assert.Single(_feed.Queued)).Points;
        Assert.Equal(points.Select(point => new System.Numerics.Vector2(point.X / 1000f, point.Z / 1000f)), axis);
    }

    // CA-H018b2b3-1: what is confirmed is what is built, so the mark has the kinks rounded as the order sent has them.
    [Fact]
    public void TheQueuedAxis_OfAPlanWithAKink_IsRounded_AndDoesNotGoThroughTheVertex()
    {
        SentPlan(() =>
        {
            _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
            _plan.PlacePoint(InsideChunkFive + 20, InsideChunkFive);
            _plan.PlacePoint(InsideChunkFive + 20, InsideChunkFive + 20);
            _plan.FinishStroke();
        });

        // The line, the arc and the line, one axis for each section of the plan (story 079).
        var axes = Assert.Single(_feed.QueuedAxes());

        Assert.Equal(3, axes.Count);
        Assert.DoesNotContain(new System.Numerics.Vector2(60, 40), axes.SelectMany(axis => axis));
        Assert.True(axes[1].Count > 3, "The kink is drawn as an arc, sampled.");
        Assert.Equal(new System.Numerics.Vector2(40, 40), axes[0][0]);
        Assert.Equal((axes[0][^1], axes[1][^1]), (axes[1][0], axes[2][0]));
        Assert.Equal(new System.Numerics.Vector2(60, 60), axes[2][^1]);
    }

    // CA-H018b2b3-2: the text goes over the first point of the first line, so a lone point must not be one. The plan
    // already drops it when its stroke is finished; this keeps the mark from depending on another source.
    [Fact]
    public void TheQueuedAxes_LeaveOutAStrokeOfASinglePoint()
    {
        SentPlan(() =>
        {
            _plan.PlacePoint(InsideChunkFive, InsideChunkFive + 10);
            _plan.FinishStroke();
            Draw();
        });

        var axis = Assert.Single(Assert.Single(_feed.QueuedAxes()));

        Assert.Equal(new System.Numerics.Vector2(40, 40), axis[0]);
    }

    // CA-H018b2b1-2: an order turned down leaves the queue and gives back its plan, with the reason.
    [Fact]
    public void AnOrderRejected_LeavesTheQueue_AndTheOutcomeSaysWhy()
    {
        SentPlan();
        var ticket = Assert.Single(_orders.Queued).Ticket;

        _outcomes.Add(new CommandOutcome(ticket, false, BuildRoadRejections.NotBuildable, 0));
        PublishAndTake();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Empty(_feed.Queued);
        Assert.True(_feed.HasPlan);
        Assert.Equal((ConfirmationResult.Returned, BuildRoadRejections.NotBuildable),
            (_feed.Outcome!.Result, _feed.Outcome.Reason));
    }

    // CA-H018b2b1-2: a confirmation that sends nothing changes the outcome, not the plan, and the frame says so.
    [Fact]
    public void AnOutcomeWithoutAChangeOfThePlan_IsAChangeOfTheFrame()
    {
        AnsweredPlan();
        _feed.Frame(toolOpen: true);

        _feed.Confirm();

        Assert.True(_feed.Frame(toolOpen: true));
        Assert.Equal(ConfirmationResult.Problems, _feed.Outcome!.Result);
        Assert.False(_feed.Frame(toolOpen: true));
    }

    // CA-H018b2b1-4: an order waiting in the queue costs a frame with nothing new no memory.
    [Fact]
    public void AFrameWithNothingNew_AndAnOrderQueued_ChangesNothing_AndAllocatesNothing()
    {
        SentPlan();
        _feed.Frame(toolOpen: true);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var changed = false;
        for (var frame = 0; frame < 100; frame++)
        {
            changed |= _feed.Frame(toolOpen: true);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.False(changed);
        Assert.Single(_feed.Queued);
    }

    // CA-H105-2: a returned plan declares its region before it is asked about, so it never fails over the chunks the
    // replica forgot while the tool had no plan.
    [Fact]
    public void AReturnedPlan_WaitsForItsRegion_AndIsNeverAFailedQuery()
    {
        SentPlan();
        var ticket = Assert.Single(_orders.Queued).Ticket;
        _feed.Frame(toolOpen: true);
        PublishAndTake();
        _feed.Frame(toolOpen: true);

        _outcomes.Add(new CommandOutcome(ticket, false, BuildRoadRejections.NotBuildable, 0));
        PublishAndTake();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);

        Assert.True(_feed.HasPlan);
        Assert.Null(_feed.Result);
        PublishAndTake();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);
        Assert.True(_feed.Result!.Succeeded);
    }

    // A plan with no problems, confirmed and sent: its order waits in the queue.
    private void SentPlan(Action? draw = null)
    {
        _evaluator.Problems = false;
        AnsweredPlan(draw);
        _feed.Confirm();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);
        Assert.Single(_orders.Queued);
    }

    // The valley takes every publication through the feed and gives each one back, as ValleyTerrainFeed does.
    private void TakeAll()
    {
        while (_feed.TryTakeNext(out var publication))
        {
            _feed.Release(publication);
        }
    }

    // The game publishes its first step and, paused, the full snapshot the valley asked for.
    private void StartTheValley()
    {
        _step = ReliefEditedAt + 1;
        _registry.Publish(ContextOf(_step));
        Assert.True(_registry.PublishBetweenSteps());
        TakeAll();
    }

    private void PublishAndTake()
    {
        _registry.Publish(ContextOf(++_step));
        TakeAll();
    }

    private void AnsweredPlan(Action? draw = null)
    {
        StartTheValley();
        (draw ?? Draw)();
        _feed.Frame(toolOpen: true);
        TheQueryWaitsForTheRegion();
        PublishAndTake();
        _feed.Frame(toolOpen: true);
        _executor.Finish();
        _feed.Frame(toolOpen: true);
        Assert.True(_feed.Result!.Succeeded);
    }

    // Before its region arrives the plan is not asked about: it stays calculating, never a failed answer.
    private void TheQueryWaitsForTheRegion()
    {
        _executor.Finish();
        _feed.Frame(toolOpen: true);
        Assert.Null(_feed.Result);
        Assert.True(_feed.IsCalculating);
    }

    private void Draw()
    {
        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
        _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive);
        _plan.FinishStroke();
    }

    // The relief goes only in the full snapshot; the column of the region goes in every publication that declares it.
    private void PublishTheWorld(in PublishContext context, PublicationWriter writer)
    {
        foreach (var outcome in _outcomes)
        {
            writer.AddEvent(in outcome);
        }

        _outcomes.Clear();
        writer.Share(Earthworks([.. _standing]));
        if (context.WholeLayers)
        {
            for (var chunk = 0; chunk < AllChunks; chunk++)
            {
                writer.AddChunk<int>(TerrainViewLayers.Relief, chunk, ReliefEditedAt, Filled(100));
            }

            return;
        }

        foreach (var chunk in context.ToolRegionChunks.IsDefault ? [] : context.ToolRegionChunks)
        {
            writer.AddRegionChunk<byte>(TerrainViewLayers.Occupancy, chunk, _step, Filled<byte>(2));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnLock, chunk, _step, Filled<byte>(0));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnTopSubstrate, chunk, _step, Filled<byte>(1));
            writer.AddRegionChunk<int>(TerrainViewLayers.ColumnTopThickness, chunk, _step, Filled(7));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnBottomSubstrate, chunk, _step, Filled<byte>(2));
            writer.AddRegionChunk<int>(TerrainViewLayers.ColumnBottomTop, chunk, _step, Filled(50));
            writer.AddRegionChunk<ushort>(TerrainViewLayers.ColumnFillCount, chunk, _step, Filled<ushort>(0));
        }
    }

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static Stockpiles NewStockpiles() => new(new ResourceSites(new NoAudit()), new NoClosures(), Parameters, 0);

    private static TerraformingParameters Parameters => new()
    {
        SegmentSizeM = 4,
        TopLayerThicknessM = 1,
        ExcavationWorkPerM3H = new Ratio(2, 1),
        FillWorkPerM3H = new Ratio(1, 1),
        OutcropRockWorkFactor = new Ratio(6, 1),
        MassiveRockWorkFactor = new Ratio(12, 1),
        RockWorkIncreasePerM = new Ratio(1, 10),
        WallMaterials = [],
        MaxBatterWidthM = 50,
        StockpileCapacity = new Volume(2_000_000_000),
        StockpilePreparation = new Duration(28_800_000),
        UnderwaterMinDepthM = 0.05,
        UnderwaterHysteresisM = 0.02,
        PlantRemoval = new Duration(3_600_000),
        ColumnFillsDepthMax = 8,
        ToolRegionMarginChunks = 1,
    };

    // The view of the simulation, which also notes every interest declared to it.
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

    // Runs the last job asked for only when the test says so, to see a plan that is being calculated.
    private sealed class HeldExecutor : IPreviewExecutor
    {
        private readonly InlinePreviewExecutor _inline = new();
        private Func<PreviewResult>? _held;

        public void Start(Func<PreviewResult> job) => _held = job;

        public bool TryTake([NotNullWhen(true)] out PreviewResult? result) => _inline.TryTake(out result);

        public void Finish()
        {
            if (_held is { } job)
            {
                _held = null;
                _inline.Start(job);
            }
        }
    }

    // One part that cannot be built, unless the test says the plan has no problems.
    private sealed class SwitchableEvaluator : IPlanEvaluator<RoadPlan>
    {
        public bool Problems { get; set; } = true;

        public void Evaluate(in RoadPlan plan, IWorldReaders world, PlanEvaluation result) =>
            result.AddPart(Problems ? PlanPartClass.NotBuildable : PlanPartClass.Buildable);
    }

    private sealed class NoReaders : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException();

        public ITerrainReader Terrain => throw new NotSupportedException();
    }

    private sealed class TestRules : IRoadRulesReader
    {
        public int MinNodeSpacingMm => 1000;

        public int MaxRoadWidthMm => 4000;

        public JunctionShape JunctionShape => new(1_000, 4_000, TestStrokeLimits.ToleranceMm);

        public JunctionLimits JunctionLimits => TestStrokeLimits.Junctions;

        public RoadElevationRules Elevation => throw new NotSupportedException();

        public ImmutableArray<RoadTypeLimits> Types { get; } = [new RoadTypeLimits(TestStrokeLimits.MinRadiusMm, 1500, 4000)];

        public ImmutableArray<Duration> SurfaceWorkPerM2 => [];
    }

    private sealed class RecordingInbox : IPlayerCommandInbox
    {
        public List<object> Submitted { get; } = [];

        public int QueuedCount => Submitted.Count;

        public CommandTicket Submit<TCommand>(in TCommand command)
            where TCommand : struct
        {
            Submitted.Add(command);
            return new CommandTicket(CommandOrigin.Player, default, Submitted.Count);
        }

        public IPlayerCommandBatch BeginBatch() => throw new NotSupportedException();

        public bool TryWithdraw(CommandTicket ticket) => false;
    }

    private sealed class NoClosures : ILoadedWalkingClosures
    {
        public void CloseToWalkingOnLoad(ReadOnlySpan<CellIndex> cells)
        {
        }
    }

    private sealed class NoAudit : IResourceAudit
    {
        public void Entered(LotVariant variant, long quantity)
        {
        }

        public void Left(LotVariant variant, long quantity)
        {
        }

        public void Restart(IEnumerable<Lot> held)
        {
        }

        public IReadOnlyList<ConservationViolation> Check(ResourceSites sites) => [];
    }
}
