using System;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// What the feeds of the terrain and the ditch tools share: a link of the chain of publications that adds the region
/// of its plan, while open, to the interest that comes from above, keeps the last summary for the panel and acts on the
/// plan only while its tool is open. Each tool says how its controller does it. It belongs to the view thread.
/// </summary>
public abstract class ToolPlanFeed : ISimulationView
{
    private readonly ISimulationView _view;

    // The interest asked from above, null until someone states one, and what was last given to the simulation.
    private ViewInterest? _base;
    private (ViewInterest? Base, ImmutableArray<int> Region) _declared = (null, []);

    // The region of the plan, kept for the plan it was worked out for; empty with the tool closed.
    private ImmutableArray<int> _region = [];
    private int _regionStamp = -1;
    private (bool Open, int Version, bool Evaluated, PreviewResult? Result, ConfirmationOutcome? Outcome, long Queued)
        _shown = (false, -1, false, null, null, 0);
    private PlanSummary? _summary;

    protected ToolPlanFeed(ISimulationView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        _view = view;
    }

    public GameStatePublication GameState => _view.GameState;

    /// <summary>The answer to the plan as it is now; null while it calculates.</summary>
    public abstract PreviewResult? Result { get; }

    /// <summary>Changes only when an order joins the queue or leaves it.</summary>
    public abstract long QueuedVersion { get; }

    /// <summary>The last answer the panel shows; while calculating, the previous one stays. None with the tool closed.
    /// </summary>
    public PlanSummary? Summary => IsOpen ? _summary : null;

    /// <summary>What the last confirmation gave; none with the tool closed.</summary>
    public ConfirmationOutcome? Outcome => IsOpen ? LastOutcome : null;

    public bool IsCalculating => IsOpen && HasEvaluatedPlan && Result is null;

    /// <summary>Whether the tool was open in the last frame.</summary>
    protected bool IsOpen { get; private set; }

    protected abstract ToolPlan Plan { get; }

    /// <summary>Whether the plan has a stroke that is evaluated.</summary>
    protected abstract bool HasEvaluatedPlan { get; }

    /// <summary>What the last confirmation gave, also with the tool closed.</summary>
    protected abstract ConfirmationOutcome? LastOutcome { get; }

    /// <summary>The orders are read also with the tool closed: their outcomes come once.</summary>
    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication)
    {
        if (!_view.TryTakeNext(out publication))
        {
            return false;
        }

        ReadPublication(publication);
        return true;
    }

    public void Release(StepPublication publication) => _view.Release(publication);

    public void SetInterest(ViewInterest interest)
    {
        ArgumentNullException.ThrowIfNull(interest);
        _base = interest;
        // With the region already worked out: the roads tool states its interest right before it asks, and the
        // capture builder the tools share has to keep holding its region then.
        Declare();
    }

    public void Undo()
    {
        if (IsOpen)
        {
            Plan.Undo();
        }
    }

    public void Redo()
    {
        if (IsOpen)
        {
            Plan.Redo();
        }
    }

    /// <summary>The player accepted the dialog of the panel: the plan is emptied.</summary>
    public void Discard()
    {
        if (IsOpen)
        {
            Plan.TryDiscard(confirmed: true);
        }
    }

    /// <summary>The player pressed «Confirm»: the plan is revalidated and, if nothing changed, sent.</summary>
    public void Confirm()
    {
        if (IsOpen)
        {
            ConfirmPlan();
        }
    }

    /// <summary>The frame of the tool, open or closed.</summary>
    /// <returns>True if what is shown changed since the last frame.</returns>
    protected bool RunFrame(bool open)
    {
        IsOpen = open;
        // A rejected plan comes back here, so it is taken before its region is worked out.
        PollConfirmation();
        // The region of the plan as it is now is declared before asking, so that the query waits for its chunks.
        RefreshRegion();
        Declare();
        if (open)
        {
            EvaluatePlan();
        }

        return TakeWhatIsShown();
    }

    /// <summary>Gives the controller a publication, also with the tool closed.</summary>
    protected abstract void ReadPublication(StepPublication publication);

    /// <summary>Takes what became of the last confirmation, also with the tool closed.</summary>
    protected abstract void PollConfirmation();

    /// <summary>Works out the region of the plan and leaves it in the capture builder.</summary>
    protected abstract ImmutableArray<int> DeclareRegion();

    /// <summary>Asks about the plan if it changed and takes the answer.</summary>
    protected abstract void EvaluatePlan();

    protected abstract void ConfirmPlan();

    /// <returns>True if what is shown changed since the last call.</returns>
    protected virtual bool TakeWhatIsShown()
    {
        var now = (IsOpen, Plan.Version, HasEvaluatedPlan, Result, Outcome, QueuedVersion);
        if (_shown.Open == now.IsOpen && _shown.Version == now.Version && _shown.Evaluated == now.HasEvaluatedPlan
            && ReferenceEquals(_shown.Result, now.Result) && ReferenceEquals(_shown.Outcome, now.Outcome)
            && _shown.Queued == now.QueuedVersion)
        {
            return false;
        }

        _shown = now;
        // With nothing to evaluate there is no previous answer: the next plan starts without the old summary.
        if (!now.HasEvaluatedPlan)
        {
            _summary = null;
        }
        else if (now.Result is { } result)
        {
            _summary = PlanSummary.Of(result);
        }

        return true;
    }

    // Worked out again only when the plan changes, so that an idle frame reserves nothing.
    private void RefreshRegion()
    {
        var stamp = IsOpen ? Plan.Version : -1;
        if (stamp != _regionStamp)
        {
            _regionStamp = stamp;
            _region = stamp < 0 ? [] : DeclareRegion();
        }
    }

    // With no region of its own the interest from above passes as it is.
    private void Declare()
    {
        var region = IsOpen ? _region : [];
        if (_base is not { } current || (ReferenceEquals(_declared.Base, current) && _declared.Region == region))
        {
            return;
        }

        _declared = (current, region);
        _view.SetInterest(region.IsEmpty ? current : current with { ToolRegionChunks = region });
    }
}
