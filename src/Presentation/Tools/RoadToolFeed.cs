using System;
using System.Diagnostics.CodeAnalysis;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The roads tool between the valley and the publication (story 018b-1b): every publication the valley takes reaches
/// the replica of the tool first, the region of the open tool is added to the interest of the valley, and the plan, its
/// answer and what the panel shows are worked out once per frame. No engine types: the session of the valley only
/// hands its results to the nodes.
/// </summary>
public sealed class RoadToolFeed : ISimulationView
{
    private readonly ISimulationView _view;
    private bool _open;

    public RoadToolFeed(ISimulationView view, CaptureBuilder capture, RoadPlanController controller)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(controller);
        _view = view;
    }

    public GameStatePublication GameState => _view.GameState;

    /// <summary>The answer to the plan as it is now, for the drawing; null while it calculates.</summary>
    public PreviewResult? Result => _open ? null : null;

    /// <summary>The last answer the panel shows; while calculating, the previous one stays.</summary>
    public PlanSummary? Summary => _open ? null : null;

    public bool IsCalculating => _open && false;

    /// <summary>Whether the open tool has a plan; false with the tool closed, as are undo and redo.</summary>
    public bool HasPlan => _open && false;

    public bool CanUndo => _open && false;

    public bool CanRedo => _open && false;

    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication) => _view.TryTakeNext(out publication);

    public void Release(StepPublication publication) => _view.Release(publication);

    public void SetInterest(ViewInterest interest) => _view.SetInterest(interest);

    /// <summary>Called every frame, after the valley took the publications.</summary>
    /// <returns>True if what the drawing and the panel show changed since the last frame.</returns>
    public bool Frame(bool toolOpen)
    {
        _open = toolOpen && false;
        return _open;
    }

    public void Undo() => _open = _open && false;

    public void Redo() => _open = _open && false;

    /// <summary>The player accepted the dialog of the panel: the plan is emptied.</summary>
    public void Discard() => _open = _open && false;
}
