using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What the button "at one height" has to show of the plan.</summary>
/// <param name="HasStroke">There is a stroke in progress that a click would keep.</param>
internal readonly record struct DitchLevelState(bool IsOn, bool CanToggle, bool HasStroke);

/// <summary>
/// The ditch tool between the publication and the terrain tool (story obras-hidraulicas 016a). To what every
/// <see cref="ToolPlanFeed"/> does it adds the state of the panel and what <see cref="DitchSight"/> reads to show the
/// plan. It belongs to the view thread.
/// </summary>
public sealed class DitchToolFeed : ToolPlanFeed
{
    private readonly DitchPlanController _controller;

    // Whether the plan has a stroke that is evaluated, kept for the version it was worked out for.
    private (int Version, bool Any) _evaluated = (-1, false);

    // The button of "at one height", and the plan and answer it was worked out for.
    private (int Version, PreviewResult? Result) _levelFrom = (-1, null);
    private DitchLevelState _level;

    // The region of the ghost, added to what this feed asks of the view under it.
    private readonly CursorRegionView _underneath;

    // What the click at the cursor would add. A straight line is kept while it stays on the same millimetre.
    private IReadOnlyList<FittedPart> _added = [];

    public DitchToolFeed(ISimulationView view, DitchPlanController controller)
        : this(new CursorRegionView(view), controller)
    {
    }

    private DitchToolFeed(CursorRegionView view, DitchPlanController controller)
        : base(view)
    {
        ArgumentNullException.ThrowIfNull(controller);
        (_underneath, _controller) = (view, controller);
    }

    public override PreviewResult? Result => _controller.View;

    public override long QueuedVersion => _controller.QueuedVersion;

    /// <summary>The key of what the status of the panel says of the last confirmation; null if nothing.</summary>
    public TextKey? Status => Outcome is { Result: ConfirmationResult.Returned } returned
        ? DitchRejectionTexts.Of(returned.Reason)
        : RoadRejectionTexts.StatusOf(Outcome);

    /// <summary>What the panel shows while the tool rules it; empty with the tool closed.</summary>
    public PanelPlanState State => !IsOpen
        ? PanelPlanState.Empty
        : new(Summary, IsCalculating, Plan.HasContent, Plan.CanUndo, Plan.CanRedo)
        {
            Queued = _controller.Queued.Count,
            Outcome = Status,
        };

    /// <summary>Whether the ditch tool was the open one in the last frame.</summary>
    public bool IsActive => IsOpen;

    /// <summary>Whether the plan is seen: with no tool open no unconfirmed plan is (layout tools, rule 7).</summary>
    public bool IsSeen { get; private set; }

    /// <summary>Whether the plan is seen as that of another tool than the open one.</summary>
    public bool IsPending => IsSeen && !IsOpen;

    public int PlanVersion => Plan.Version;

    /// <summary>What a click there would add; without it, a straight line.</summary>
    public Func<Mm2, IReadOnlyList<FittedPart>>? PartsTo { get; set; }

    /// <summary>The ground under the cursor, null off the ground or over the interface; before each frame.</summary>
    public void PointAt(Vector3? ground)
    {
        if (ground is not { } point)
        {
            _added = [];
            return;
        }

        var end = ToolPlan.ToMillimetres(point.X, point.Z);
        if (PartsTo is { } parts)
        {
            _added = parts(end);
        }
        else if (Plan.Placed(end) is var placed && (_added.Count == 0 || _added[0].End != placed))
        {
            _added = [new FittedPart(placed, default, false)];
        }
    }

    /// <summary>While the answer is not here it keeps what it showed, so that it does not blink.</summary>
    internal DitchLevelState Level
    {
        get
        {
            var from = (Plan.Version, Result);
            if (_levelFrom != from)
            {
                (_levelFrom, _level) = (from, LevelNow(_level));
            }

            return _level;
        }
    }

    internal int FinishedStrokes => Plan.Strokes.Count;

    /// <summary>What the click at the cursor would dig; null with no ghost.</summary>
    internal DitchGhostView? Ghost => _controller.Ghost.View;

    /// <summary>Changes when a publication brings new relief: the bands have to be laid on it again.</summary>
    public long GroundVersion { get; private set; }

    /// <summary>What the answer to the plan says of each ditch; null while there is none.</summary>
    public DitchPlanPreview? Detail => _controller.Detail;

    /// <summary>The intake the player set apart from the depth, in units of elevation; null if none.</summary>
    public int? ChosenIntake => Plan.Bed?.IntakeDepth;

    /// <summary>The traces evaluated of the plan as it is now.</summary>
    internal ImmutableArray<DitchTrace> Traces => _controller.Assemble()?.Plan.Traces ?? [];

    /// <summary>The line of each stroke of each order still queued, in metres of the map.</summary>
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<Vector2>>> QueuedAxes() =>
        [.. _controller.Queued.Select(order => order.Select(LineOf).ToArray())];

    protected override ToolPlan Plan => _controller.Plan;

    protected override bool HasEvaluatedPlan
    {
        get
        {
            if (_evaluated.Version != Plan.Version)
            {
                _evaluated = (Plan.Version, PlanConfirmation.StrokesSeen(Plan).Any(Plan.WouldKeep));
            }

            return _evaluated.Any;
        }
    }

    protected override ConfirmationOutcome? LastOutcome => _controller.Outcome;

    /// <summary>Called every frame, after the frames of the roads and the terrain tools.</summary>
    /// <param name="active">The open tool; null with none.</param>
    /// <returns>True if what the panel shows changed since the last frame.</returns>
    public bool Frame(ToolKind? active)
    {
        IsSeen = active is not null;
        var open = active == ToolKind.Ditches;
        var changed = RunFrame(open);
        // After the plan, which declares its region first: that of the ghost comes on top.
        _controller.Ghost.Frame(open ? _added : []);
        _underneath.Add(_controller.Ghost.Region);
        return changed;
    }

    protected override void ReadPublication(StepPublication publication)
    {
        _controller.ReadOrders(publication);
        _controller.PublicationApplied(publication.ToolRegionChunks);
        if (HasRelief(publication.Chunks))
        {
            GroundVersion++;
        }
    }

    protected override void PollConfirmation() => _controller.PollConfirmation();

    protected override ImmutableArray<int> DeclareRegion() => _controller.DeclareRegion();

    protected override void EvaluatePlan() => _controller.Frame();

    protected override void ConfirmPlan() => _controller.Confirm();

    // A link of the chain of publications, under this feed: it adds some chunks to the region asked for.
    private sealed class CursorRegionView(ISimulationView view) : ISimulationView
    {
        private ViewInterest? _asked;
        private ImmutableArray<int> _added = [];

        public GameStatePublication GameState => view.GameState;

        public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication) =>
            view.TryTakeNext(out publication);

        public void Release(StepPublication publication) => view.Release(publication);

        public void SetInterest(ViewInterest interest)
        {
            _asked = interest;
            Forward();
        }

        /// <summary>Called every frame; the view under hears of it only when the chunks change.</summary>
        public void Add(ImmutableArray<int> chunks)
        {
            // By content: a cursor on the same chunks asks for nothing new.
            if (!_added.AsSpan().SequenceEqual(chunks.AsSpan()))
            {
                _added = chunks;
                Forward();
            }
        }

        private void Forward()
        {
            if (_asked is not { } asked)
            {
                return;
            }

            view.SetInterest(_added.IsEmpty
                ? asked
                : asked with { ToolRegionChunks = [.. asked.ToolRegionChunks.Union(_added).Order()] });
        }
    }

    // Of the stroke in progress; without one, of the last finished one, and then there is nothing to press.
    private DitchLevelState LevelNow(DitchLevelState shown)
    {
        if (Plan.CurrentPlanStroke is { SubTool: SubTool.Ditch } current && Plan.WouldKeep(current))
        {
            return _controller.IsLevel is { } told ? new(told, true, true) : shown with { HasStroke = true };
        }

        var isOn = Plan.Strokes is [.., { SubTool: SubTool.Ditch }] && (LevelOfTheLastStroke() ?? shown.IsOn);

        return new(isOn, false, false);
    }

    // Of the ditches a hole parts it into, "at one height" only if all are; null while the answer is not here.
    private bool? LevelOfTheLastStroke()
    {
        var last = Plan.Strokes.Count - 1;
        if (Plan.Strokes[last].Bed?.LevelChoice is { } chosen)
        {
            return chosen;
        }

        var parts = _controller.Detail?.Traces.Where(trace => trace.Source == last).ToArray();

        return parts is { Length: > 0 } ? parts.All(trace => trace.IsLevel) : null;
    }

    private static bool HasRelief(ChunkDeltaSet chunks)
    {
        foreach (var header in chunks.Headers)
        {
            if (header.Layer == TerrainViewLayers.Relief)
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2[] LineOf(PlanStroke stroke)
    {
        var axis = DitchSight.AxisOf(stroke.Points, [.. stroke.Spans.Select(span => span.Primitive)]);
        return [.. axis.Select(PlanCut.MetresOf)];
    }
}
