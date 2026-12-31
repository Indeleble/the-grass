using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The terrain tool between the publication and the roads tool (story 088b). It goes under <see cref="RoadToolFeed"/>:
/// the roads feed applies every publication to the capture builder both share, and passes down its interest, to which
/// the region of the open terrain tool is added. The other way round, the closed roads tool would empty that region.
/// It belongs to the view thread.
/// </summary>
public sealed class TerrainToolFeed : ToolPlanFeed
{
    private readonly TerrainPlanController _controller;
    private (bool CanCancel, TextKey? Rejection) _shownCancel;

    public TerrainToolFeed(ISimulationView view, TerrainPlanController controller)
        : base(view)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _controller = controller;
    }

    public override PreviewResult? Result => _controller.View;

    /// <summary>The strokes of each order of the tool still queued, also with the tool closed.</summary>
    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _controller.Queued;

    public override long QueuedVersion => _controller.QueuedVersion;

    /// <summary>The line of each stroke of each order of <see cref="Queued"/>, in metres of the map: the open line of a
    /// trench or the closed outline of an area, with only straight parts. It is built on each call: ask for it only when
    /// <see cref="QueuedVersion"/> changes.</summary>
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<Vector2>>> QueuedAxes() =>
        [.. Queued.Select(order => order.Select(LineOf).ToArray())];

    private static Vector2[] LineOf(PlanStroke stroke)
    {
        var points = TerrainTool.IsArea(stroke) ? stroke.Points.Append(stroke.Points[0]) : stroke.Points;
        return [.. points.Select(PlanCut.MetresOf)];
    }

    /// <summary>The key of what the status of the panel says of the last cancellation or confirmation; null if
    /// nothing.</summary>
    /// <remarks>[PREGUNTA: aplicada la recomendada] The codes of a work order are not those of a road order, so a
    /// returned one reads the texts of the terrain; everything else is said as with the roads.</remarks>
    public TextKey? Status => CancelRejection ?? ConfirmationStatus;

    private TextKey? CancelRejection => IsOpen ? _controller.Cancellation.StatusOf(Plan.Version) : null;

    private TextKey? ConfirmationStatus =>
        Outcome is { Result: ConfirmationResult.Returned } returned
        && WorkOrderRejections.IdOf(returned.Reason) is { } id
            ? TerrainRejectionTexts.Of(id)
            : RoadRejectionTexts.StatusOf(Outcome);

    /// <summary>Whether the open tool has a plan; false with the tool closed, as are undo and redo.</summary>
    public bool HasPlan => IsOpen && Plan.HasContent;

    public bool CanUndo => IsOpen && Plan.CanUndo;

    public bool CanRedo => IsOpen && Plan.CanRedo;

    /// <summary>Whether the last terrain order accepted can still be cancelled; false with the tool closed.</summary>
    public bool CanCancel => IsOpen && _controller.Cancellation.CanCancel;

    protected override ToolPlan Plan => _controller.Plan;

    protected override bool HasEvaluatedPlan => _controller.HasEvaluatedPlan;

    protected override ConfirmationOutcome? LastOutcome => _controller.Outcome;

    /// <summary>The player cancels it at once, with no dialog; what is already dug stays.</summary>
    public void Cancel()
    {
        if (IsOpen)
        {
            _controller.Cancellation.Cancel();
        }
    }

    /// <summary>Called every frame, after the frame of the roads tool.</summary>
    /// <returns>True if what the drawing and the panel show changed since the last frame.</returns>
    public bool Frame(bool toolOpen) => RunFrame(toolOpen);

    protected override void ReadPublication(StepPublication publication)
    {
        _controller.ReadOrders(publication);
        _controller.PublicationApplied(publication.ToolRegionChunks);
    }

    protected override void PollConfirmation() => _controller.PollConfirmation();

    protected override ImmutableArray<int> DeclareRegion() => _controller.DeclareRegion();

    protected override void EvaluatePlan() => _controller.Frame();

    protected override void ConfirmPlan() => _controller.Confirm();

    protected override bool TakeWhatIsShown()
    {
        var planChanged = base.TakeWhatIsShown();
        var cancel = (CanCancel, CancelRejection);
        var cancelChanged = _shownCancel != cancel;
        _shownCancel = cancel;
        return planChanged || cancelChanged;
    }
}
