using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What the view draws of the plan of ditches.</summary>
/// <param name="IsPending">The plan is that of another tool than the open one.</param>
public sealed record DitchDrawing(PlanPieceSet Pieces, bool IsPending);

/// <summary>The ditch tool between the publication and the terrain tool.</summary>
[SuppressMessage("Performance", "CA1822", Justification = "Signatures only, before the failing tests.")]
public sealed class DitchToolFeed : ISimulationView
{
    private readonly ISimulationView _view;

    public DitchToolFeed(ISimulationView view, DitchPlanController controller, GridShape shape)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(shape);
        _view = view;
    }

    public GameStatePublication GameState => _view.GameState;

    public PlanSummary? Summary => null;

    public TextKey? Status => null;

    public PanelPlanState State => PanelPlanState.Empty;

    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => [];

    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication) => _view.TryTakeNext(out publication);

    public void Release(StepPublication publication) => _view.Release(publication);

    public void SetInterest(ViewInterest interest) => _view.SetInterest(interest);

    public bool Frame(ToolKind? active) => false;

    public DitchDrawing? TakeDrawing() => null;

    public void Undo()
    {
    }

    public void Redo()
    {
    }

    public void Discard()
    {
    }

    public void Confirm()
    {
    }
}
