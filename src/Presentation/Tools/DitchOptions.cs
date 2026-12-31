using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.HydraulicWorks;

namespace TheGrass.Presentation.Tools;

/// <summary>What one press of the buttons of the ditch moves, and the highest slope they reach, as the data of the
/// drawing tools says them.</summary>
public sealed record DitchSteps(
    double WidthStepM, double DepthStepM, double IntakeStepM, double SlopeStepMPerM, double MaxSlopeMPerM);

/// <summary>The width, depth, intake and slope of the next ditch.</summary>
public sealed class DitchOptions
{
    private readonly ToolPlan _plan;

    public DitchOptions(ToolPlan plan, DitchType type, DitchSteps steps) => _plan = plan;

    public int WidthMm { get; }

    public int Depth { get; }

    public int IntakeDepth { get; }

    public Ratio Slope { get; }

    public void Widen() => Change();

    public void Narrow() => Change();

    public void Deepen() => Change();

    public void Shallow() => Change();

    public void DeepenIntake() => Change();

    public void ShallowIntake() => Change();

    public void Steepen() => Change();

    public void Flatten() => Change();

    private void Change() => _ = _plan.Version;
}
