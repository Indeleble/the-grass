using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What the view draws of the plan of ditches.</summary>
/// <param name="IsPending">The plan is that of another tool than the open one.</param>
public sealed record DitchDrawing(PlanPieceSet Pieces, bool IsPending);

/// <summary>
/// The ditch tool between the publication and the terrain tool (story obras-hidraulicas 016a): it hands every
/// publication to the controller and adds the region of its plan, while open, to the interest that comes from above, as
/// <see cref="TerrainToolFeed"/> does. It also gives the state of the panel and the band of each stroke. It belongs to
/// the view thread.
/// </summary>
public sealed class DitchToolFeed : ISimulationView
{
    private readonly ISimulationView _view;
    private readonly DitchPlanController _controller;
    private readonly GridShape _shape;

    // The interest asked from above, null until someone states one, and what was last given to the simulation.
    private ViewInterest? _base;
    private (ViewInterest? Base, ImmutableArray<int> Region) _declared = (null, []);

    // The region of the plan, kept for the plan it was worked out for; empty with the tool closed.
    private ImmutableArray<int> _region = [];
    private int _regionStamp = -1;
    private bool _open;
    private bool _pending;
    private (bool Open, int Version, PreviewResult? Result, ConfirmationOutcome? Outcome, long Queued)
        _shown = (false, -1, null, null, 0);
    private PlanSummary? _summary;
    // Whether the plan has a stroke that is evaluated, kept for the version it was worked out for.
    private (int Version, bool Any) _evaluated = (-1, false);

    private PlanPieceSet _bands = PlanPieceSet.Empty;
    private (int Version, bool IsPending) _drawn = (-1, false);

    public DitchToolFeed(ISimulationView view, DitchPlanController controller, GridShape shape)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(shape);
        (_view, _controller, _shape) = (view, controller, shape);
    }

    public GameStatePublication GameState => _view.GameState;

    /// <summary>The last answer the panel shows; while calculating, the previous one stays. None with the tool closed.
    /// </summary>
    public PlanSummary? Summary => _open ? _summary : null;

    /// <summary>The key of what the status of the panel says of the last confirmation; null if nothing.</summary>
    public TextKey? Status => Outcome is { Result: ConfirmationResult.Returned } returned
        ? DitchRejectionTexts.Of(returned.Reason)
        : RoadRejectionTexts.StatusOf(Outcome);

    /// <summary>What the panel shows while the tool rules it; empty with the tool closed.</summary>
    public PanelPlanState State => !_open
        ? PanelPlanState.Empty
        : new(Summary, IsCalculating, Plan.HasContent, Plan.CanUndo, Plan.CanRedo)
        {
            Queued = _controller.Queued.Count,
            Outcome = Status,
        };

    private ConfirmationOutcome? Outcome => _open ? _controller.Outcome : null;

    private bool IsCalculating => _open && HasEvaluatedPlan && _controller.View is null;

    private ToolPlan Plan => _controller.Plan;

    private bool HasEvaluatedPlan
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
        Declare();
    }

    /// <summary>Called every frame, after the frames of the roads and the terrain tools.</summary>
    /// <param name="active">The open tool; null with none.</param>
    /// <returns>True if what the panel shows changed since the last frame.</returns>
    public bool Frame(ToolKind? active)
    {
        _open = active == ToolKind.Ditches;
        _pending = active is not null && !_open;
        // A rejected plan comes back here, so it is taken before its region is worked out.
        _controller.PollConfirmation();
        // The region of the plan as it is now is declared before asking, so that the query waits for its chunks.
        RefreshRegion();
        Declare();
        if (_open)
        {
            _controller.Frame();
        }

        return TakeWhatIsShown();
    }

    /// <summary>The band of each stroke, as wide as its ditch and of no class; null while nothing changed.</summary>
    public DitchDrawing? TakeDrawing()
    {
        var now = (Plan.Version, _pending);
        if (_drawn == now)
        {
            return null;
        }

        if (_drawn.Version != Plan.Version)
        {
            _bands = Bands();
        }

        _drawn = now;
        return new(_bands, _pending);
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
        var now = (_open, Plan.Version, _controller.View, Outcome, _controller.QueuedVersion);
        if (_shown.Open == now._open && _shown.Version == now.Version && ReferenceEquals(_shown.Result, now.View)
            && ReferenceEquals(_shown.Outcome, now.Outcome) && _shown.Queued == now.QueuedVersion)
        {
            return false;
        }

        _shown = now;
        // With nothing to evaluate there is no previous answer: the next plan starts without the old summary.
        if (!HasEvaluatedPlan)
        {
            _summary = null;
        }
        else if (_controller.View is { } result)
        {
            _summary = PlanSummary.Of(result);
        }

        return true;
    }

    private PlanPieceSet Bands()
    {
        var builder = new PieceSetBuilder();
        foreach (var stroke in PlanConfirmation.StrokesSeen(Plan))
        {
            if (stroke.Size is { } size)
            {
                var rings = StrokeBand.Outline(stroke.Points.ToArray(), size.WidthMm, _shape);
                builder.Add(rings, PlanMarkClass.Unknown);
            }
        }

        return builder.ToSet();
    }
}
