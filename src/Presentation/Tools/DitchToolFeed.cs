using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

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

    public DitchToolFeed(ISimulationView view, DitchPlanController controller)
        : base(view)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _controller = controller;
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

    /// <summary>The ground under the cursor, null off the ground or over the interface; before each frame.</summary>
    public void PointAt(Vector3? ground) => Cursor = ground;

    internal Vector3? Cursor { get; private set; }

    internal TheGrass.Simulation.Geometry.Mm2? LastPoint =>
        Plan.CurrentStroke.Count > 0 ? Plan.CurrentStroke[^1] : null;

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
        return RunFrame(active == ToolKind.Ditches);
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
