using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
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
public sealed class TerrainToolFeed : ISimulationView
{
    private readonly ISimulationView _view;
    private readonly TerrainPlanController _controller;

    // The interest asked from above, null until someone states one, and what was last given to the simulation.
    private ViewInterest? _base;
    private (ViewInterest? Base, ImmutableArray<int> Region) _declared = (null, []);

    // The region of the terrain plan, kept for the plan it was worked out for; empty with the tool closed.
    private ImmutableArray<int> _region = [];
    private int _regionStamp = -1;
    private bool _open;
    private (bool Open, int Version, bool Evaluated, PreviewResult? Result, ConfirmationOutcome? Outcome, long Queued)
        _shown = (false, -1, false, null, null, 0);
    private (bool CanCancel, TextKey? Rejection) _shownCancel;
    private PlanSummary? _summary;

    public TerrainToolFeed(ISimulationView view, TerrainPlanController controller)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(controller);
        (_view, _controller) = (view, controller);
    }

    public GameStatePublication GameState => _view.GameState;

    /// <summary>The answer to the plan as it is now, for the drawing; null while it calculates.</summary>
    public PreviewResult? Result => _controller.View;

    /// <summary>The last answer the panel shows; while calculating, the previous one stays. None with the tool closed.
    /// </summary>
    public PlanSummary? Summary => _open ? _summary : null;

    /// <summary>The strokes of each order of the tool still queued, also with the tool closed.</summary>
    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _controller.Queued;

    /// <summary>Changes only when an order joins the queue or leaves it.</summary>
    public long QueuedVersion => _controller.QueuedVersion;

    /// <summary>The line of each stroke of each order of <see cref="Queued"/>, in metres of the map: the open line of a
    /// trench or the closed outline of an area, with only straight parts. It is built on each call: ask for it only when
    /// <see cref="QueuedVersion"/> changes.</summary>
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<Vector2>>> QueuedAxes() =>
        [.. Queued.Select(order => order.Select(LineOf).ToArray())];

    private static Vector2[] LineOf(PlanStroke stroke)
    {
        var points = TerrainPlanController.IsArea(stroke) ? stroke.Points.Append(stroke.Points[0]) : stroke.Points;
        return [.. points.Select(PlanCut.MetresOf)];
    }

    /// <summary>What the last confirmation gave; none with the tool closed.</summary>
    public ConfirmationOutcome? Outcome => _open ? _controller.Outcome : null;

    /// <summary>The key of what the status of the panel says of the last cancellation or confirmation; null if
    /// nothing.</summary>
    /// <remarks>[PREGUNTA: aplicada la recomendada] The codes of a work order are not those of a road order, so a
    /// returned one reads the texts of the terrain; everything else is said as with the roads.</remarks>
    public TextKey? Status => CancelRejection ?? ConfirmationStatus;

    private TextKey? CancelRejection => _open ? _controller.Cancellation.StatusOf(Plan.Version) : null;

    private TextKey? ConfirmationStatus =>
        Outcome is { Result: ConfirmationResult.Returned } returned
        && WorkOrderRejections.IdOf(returned.Reason) is { } id
            ? TerrainRejectionTexts.Of(id)
            : RoadRejectionTexts.StatusOf(Outcome);

    public bool IsCalculating => _open && _controller.HasEvaluatedPlan && Result is null;

    /// <summary>Whether the open tool has a plan; false with the tool closed, as are undo and redo.</summary>
    public bool HasPlan => _open && Plan.HasContent;

    public bool CanUndo => _open && Plan.CanUndo;

    public bool CanRedo => _open && Plan.CanRedo;

    /// <summary>Whether the last terrain order accepted can still be cancelled; false with the tool closed.</summary>
    public bool CanCancel => _open && _controller.Cancellation.CanCancel;

    /// <summary>The player cancels it at once, with no dialog; what is already dug stays.</summary>
    public void Cancel()
    {
        if (_open)
        {
            _controller.Cancellation.Cancel();
        }
    }

    private ToolPlan Plan => _controller.Plan;

    /// <summary>The orders are read also with the tool closed: their outcomes come once.</summary>
    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication)
    {
        if (!_view.TryTakeNext(out publication))
        {
            return false;
        }

        _controller.ReadOrders(publication);
        _controller.PublicationApplied(publication.ToolRegionChunks);
        return true;
    }

    public void Release(StepPublication publication) => _view.Release(publication);

    public void SetInterest(ViewInterest interest)
    {
        ArgumentNullException.ThrowIfNull(interest);
        _base = interest;
        // With the region already worked out: the roads tool states its interest right before it asks, and the
        // capture builder both share has to keep holding its region then.
        Declare();
    }

    /// <summary>Called every frame, after the frame of the roads tool.</summary>
    /// <returns>True if what the drawing and the panel show changed since the last frame.</returns>
    public bool Frame(bool toolOpen)
    {
        _open = toolOpen;
        // A rejected plan comes back here, so it is taken before its region is worked out.
        _controller.PollConfirmation();
        // The region of the plan as it is now is declared before asking, so that the query waits for its chunks.
        RefreshRegion();
        Declare();
        if (toolOpen)
        {
            _controller.Frame();
        }

        return TakeWhatIsShown();
    }

    public void Undo()
    {
        if (_open)
        {
            Plan.Undo();
        }
    }

    public void Redo()
    {
        if (_open)
        {
            Plan.Redo();
        }
    }

    /// <summary>The player accepted the dialog of the panel: the plan is emptied.</summary>
    public void Discard()
    {
        if (_open)
        {
            Plan.TryDiscard(confirmed: true);
        }
    }

    /// <summary>The player pressed «Confirm»: the plan is revalidated and, if nothing changed, sent.</summary>
    public void Confirm()
    {
        if (_open)
        {
            _controller.Confirm();
        }
    }

    // Worked out again only when the plan changes, so that an idle frame reserves nothing.
    private void RefreshRegion()
    {
        var stamp = _open ? Plan.Version : -1;
        if (stamp != _regionStamp)
        {
            _regionStamp = stamp;
            _region = stamp < 0 ? [] : _controller.DeclareRegion();
        }
    }

    // With no region of its own the interest from above passes as it is.
    private void Declare()
    {
        var region = _open ? _region : [];
        if (_base is not { } current || (ReferenceEquals(_declared.Base, current) && _declared.Region == region))
        {
            return;
        }

        _declared = (current, region);
        _view.SetInterest(region.IsEmpty ? current : current with { ToolRegionChunks = region });
    }

    private bool TakeWhatIsShown()
    {
        var now = (_open, Plan.Version, _controller.HasEvaluatedPlan, Result, Outcome, _controller.QueuedVersion);
        var cancel = (CanCancel, CancelRejection);
        if (_shown.Open == now._open && _shown.Version == now.Version && _shown.Evaluated == now.HasEvaluatedPlan
            && ReferenceEquals(_shown.Result, now.Result) && ReferenceEquals(_shown.Outcome, now.Outcome)
            && _shown.Queued == now.QueuedVersion && _shownCancel == cancel)
        {
            return false;
        }

        (_shown, _shownCancel) = (now, cancel);
        // With nothing to evaluate there is no previous answer: the next plan starts without the old summary.
        if (!_controller.HasEvaluatedPlan)
        {
            _summary = null;
        }
        else if (Result is { } result)
        {
            _summary = PlanSummary.Of(result);
        }

        return true;
    }
}
