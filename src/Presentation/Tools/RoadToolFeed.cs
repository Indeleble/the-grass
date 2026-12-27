using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The roads tool between the valley and the publication (story 018b-1b): every publication the valley takes reaches
/// the replica of the tool first, the region of the open tool is added to the interest of the valley, and the plan, its
/// answer and what the panel shows are worked out once per frame. No engine types: the session of the valley only
/// hands its results to the nodes. It belongs to the view thread.
/// </summary>
public sealed class RoadToolFeed : ISimulationView
{
    private readonly ISimulationView _view;
    private readonly CaptureBuilder _capture;
    private readonly RoadPlanController _controller;
    private readonly RoadEditController? _edit;

    // The interest last given to the simulation; null until the valley states its own, which is never replaced.
    private ViewInterest? _declared;
    private bool _open;
    private bool _shownOpen;
    private int _shownVersion = -1;
    private PreviewResult? _shownResult;
    private ConfirmationOutcome? _shownOutcome;
    private long _shownQueued;
    private PlanSummary? _summary;

    /// <param name="edit">What erases in Edit; none while the host does not offer it.</param>
    /// <param name="activeSubTool">The subtool the player has; asked when the plan and the marks both claim the
    /// buttons of the panel, or neither does.</param>
    public RoadToolFeed(
        ISimulationView view, CaptureBuilder capture, RoadPlanController controller, RoadEditController? edit = null,
        Func<SubTool?>? activeSubTool = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(controller);
        (_view, _capture, _controller, _edit) = (view, capture, controller, edit);
    }

    /// <summary>Confirming with marks asks for the dialog that says what is destroyed; nothing is sent yet.</summary>
#pragma warning disable CS0067 // Signature only, until the implementation.
    public event Action<EraseSummary>? EraseConfirmationRequested;
#pragma warning restore CS0067

    /// <summary>What the panel shows of the roads, of the plan or of the marks.</summary>
    public PanelPlanState State => throw new NotImplementedException();

    public void AcceptErase() => throw new NotImplementedException();

    public void CancelErase() => throw new NotImplementedException();

    public GameStatePublication GameState => _view.GameState;

    /// <summary>The answer to the plan as it is now, for the drawing; null while it calculates.</summary>
    public PreviewResult? Result => _controller.View;

    /// <summary>The last answer the panel shows; while calculating, the previous one stays. None with the tool closed:
    /// the panel of another tool does not show the counts of this plan.</summary>
    public PlanSummary? Summary => _open ? _summary : null;

    /// <summary>The strokes of each order of the tool still queued, also with the tool closed: the mark is of the work.</summary>
    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => _controller.Queued;

    /// <summary>Changes only when an order joins <see cref="Queued"/> or leaves it.</summary>
    public long QueuedVersion => _controller.QueuedVersion;

    /// <summary>The line of each section of each order of <see cref="Queued"/>, as it will be built, in metres of the
    /// map. It is built on each call: ask for it only when <see cref="QueuedVersion"/> changes.</summary>
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<Vector2>>> QueuedAxes() =>
        [.. _controller.QueuedAxes().Select(plan => plan.Select(axis => Array.ConvertAll(axis, PlanCut.MetresOf)).ToArray())];

    /// <summary>What the last confirmation gave; none with the tool closed, as <see cref="Summary"/>.</summary>
    public ConfirmationOutcome? Outcome => _open ? _controller.Outcome : null;

    public bool IsCalculating => HasPlan && Result is null;

    /// <summary>Whether the open tool has a plan; false with the tool closed, as are undo and redo.</summary>
    public bool HasPlan => _open && Plan.HasContent;

    public bool CanUndo => _open && Plan.CanUndo;

    public bool CanRedo => _open && Plan.CanRedo;

    private ToolPlan Plan => _controller.Plan;

    /// <summary>The replica of the tool takes every publication, also with the tool closed: the relief comes once, in
    /// the full snapshot, and a replica that missed it could never mount a capture (CA-H018b1-5). So do the orders,
    /// whose outcomes come once (CA-H018b-2a-2).</summary>
    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication)
    {
        if (!_view.TryTakeNext(out publication))
        {
            return false;
        }

        _capture.Apply(publication);
        _controller.ReadOrders(publication);
        _controller.PublicationApplied(publication.ToolRegionChunks);
        _edit?.PublicationApplied(publication, _capture.Roads);
        return true;
    }

    public void Release(StepPublication publication) => _view.Release(publication);

    /// <summary>The interest of the valley, to which the region of the open tool is added.</summary>
    public void SetInterest(ViewInterest interest)
    {
        ArgumentNullException.ThrowIfNull(interest);
        Declare(interest);
    }

    /// <summary>Called every frame, after the valley took the publications.</summary>
    /// <returns>True if what the drawing and the panel show changed since the last frame.</returns>
    public bool Frame(bool toolOpen)
    {
        _open = toolOpen;
        // First, as in the terrain tool: a confirmation under way finishes and a rejected order gives its plan back, also
        // with the tool closed, so that a returned plan has its region declared before it is asked about.
        _controller.PollConfirmation();

        // The region of the plan as it is now is declared before asking, so that the query waits for its chunks.
        if (_declared is { } declared)
        {
            Declare(declared);
        }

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

    /// <summary>The player pressed «Confirm» on the panel: the plan is revalidated and, if nothing changed, sent.</summary>
    public void Confirm()
    {
        if (_open)
        {
            _controller.Confirm();
        }
    }

    // The builder gives back the same interest while the region does not change, so nothing is sent or reserved then.
    private void Declare(ViewInterest current)
    {
        var wanted = _open ? _controller.Declare(current) : _capture.Close(current);
        if (!ReferenceEquals(wanted, _declared))
        {
            _declared = wanted;
            _view.SetInterest(wanted);
        }
    }

    private bool TakeWhatIsShown()
    {
        var result = Result;
        var outcome = Outcome;
        var queued = _controller.QueuedVersion;
        if (_shownOpen == _open && _shownVersion == Plan.Version && ReferenceEquals(_shownResult, result)
            && ReferenceEquals(_shownOutcome, outcome) && _shownQueued == queued)
        {
            return false;
        }

        (_shownOpen, _shownVersion, _shownResult) = (_open, Plan.Version, result);
        (_shownOutcome, _shownQueued) = (outcome, queued);
        // An empty plan has no previous answer: the next plan starts without the summary of the one discarded.
        if (!Plan.HasContent)
        {
            _summary = null;
        }
        else if (result is not null)
        {
            _summary = PlanSummary.Of(result);
        }

        return true;
    }
}
