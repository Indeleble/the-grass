using System;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>The limits and first values of the trench, in metres, as the data of the drawing tools says them.</summary>
public sealed record TrenchLimits(
    double MinWidthM,
    double MaxWidthM,
    double WidthStepM,
    double DefaultWidthM,
    double HeightStepM,
    double DefaultDepthM,
    double MaxDepthM);

/// <summary>
/// The width and depth of the next trench (tools rules 9, 18 and 19). Each change is a step of the plan (rule 6), and
/// the values outlast the plan, so the next trench starts with them. It belongs to the view thread.
/// </summary>
public sealed class TrenchOptions
{
    private const int MillimetresPerMetre = 1000;

    private readonly ToolPlan _plan;
    private readonly (int Min, int Max, int Step) _width;

    // [PREGUNTA: aplicada la recomendada] The bottom never comes up to the ground: the least depth is one step.
    private readonly (int Min, int Max, int Step) _depth;

    public TrenchOptions(ToolPlan plan, TrenchLimits limits)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(limits);
        _plan = plan;
        _width = (Millimetres(limits.MinWidthM), Millimetres(limits.MaxWidthM), Millimetres(limits.WidthStepM));
        _depth = (Units(limits.HeightStepM), Units(limits.MaxDepthM), Units(limits.HeightStepM));
        (WidthMm, Depth) = (Millimetres(limits.DefaultWidthM), Units(limits.DefaultDepthM));
        plan.Register(new StrokeRule(SubTool.Excavate) { Size = () => new StrokeSize(WidthMm, Depth) });
    }

    public int WidthMm { get; private set; }

    /// <summary>Under the ground at the first point of each stroke, in units of elevation.</summary>
    public int Depth { get; private set; }

    public void Widen() => SetWidth(Math.Min(_width.Max, WidthMm + _width.Step));

    public void Narrow() => SetWidth(Math.Max(_width.Min, WidthMm - _width.Step));

    public void Deepen() => SetDepth(Math.Min(_depth.Max, Depth + _depth.Step));

    /// <summary>Raises the bottom: a trench less deep.</summary>
    public void Shallow() => SetDepth(Math.Max(_depth.Min, Depth - _depth.Step));

    /// <summary>
    /// The stroke to terraform for a stroke of the plan: with the size it was placed with, and with the one in force
    /// while it has none, which is what is about to be drawn.
    /// </summary>
    internal TerraformingStroke StrokeOf(PlanStroke stroke)
    {
        var size = stroke.Size ?? new StrokeSize(WidthMm, Depth);
        return new([.. stroke.Points], size.WidthMm, size.Depth);
    }

    // With a plan of another sub-tool the keys of the trench do nothing to it (rule 6).
    private bool HasAnotherPlan => _plan.SubTool is { } drawn && drawn != SubTool.Excavate;

    // At a limit there is nothing to change, and no step to undo.
    private void SetWidth(int next)
    {
        var previous = WidthMm;
        if (next != previous && !HasAnotherPlan)
        {
            _plan.Adjust(() => WidthMm = next, () => WidthMm = previous);
        }
    }

    private void SetDepth(int next)
    {
        var previous = Depth;
        if (next != previous && !HasAnotherPlan)
        {
            _plan.Adjust(() => Depth = next, () => Depth = previous);
        }
    }

    private static int Millimetres(double metres) =>
        checked((int)Math.Round(metres * MillimetresPerMetre, MidpointRounding.AwayFromZero));

    private static int Units(double metres) =>
        checked((int)Math.Round(metres * Elevation.UnitsPerMetre, MidpointRounding.AwayFromZero));
}
