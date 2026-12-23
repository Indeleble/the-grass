#pragma warning disable CA1822 // Empty signatures until the implementation.
using System.Diagnostics.CodeAnalysis;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>The terrain tool between the publication and the roads tool.</summary>
public sealed class TerrainToolFeed(ISimulationView view, TerrainPlanController controller) : ISimulationView
{
    public GameStatePublication GameState => view.GameState;

    public PreviewResult? Result => controller.View;

    public PlanSummary? Summary => null;

    public ConfirmationOutcome? Outcome => null;

    public TextKey? Status => null;

    public bool IsCalculating => false;

    public bool HasPlan => false;

    public bool CanUndo => false;

    public bool CanRedo => false;

    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication) => view.TryTakeNext(out publication);

    public void Release(StepPublication publication) => view.Release(publication);

    public void SetInterest(ViewInterest interest) => view.SetInterest(interest);

    public bool Frame(bool toolOpen) => false;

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
