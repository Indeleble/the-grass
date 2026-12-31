using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>The limits and first values of a ditch of the type the player traces, in metres, as its data says them.
/// </summary>
/// <param name="MaxDepthM">The deepest the player may choose.</param>
/// <param name="MaxIntakeM">The deepest a ditch may be cut.</param>
/// <param name="DefaultSlope">Fall of the bed per metre of ditch.</param>
public sealed record DitchLimits(
    double MinWidthM,
    double MaxWidthM,
    double DefaultWidthM,
    double MinDepthM,
    double MaxDepthM,
    double DefaultDepthM,
    double MinIntakeM,
    double MaxIntakeM,
    Ratio DefaultSlope);

/// <summary>What one press of the buttons of the ditch moves, and the highest slope they reach, as the data of the
/// drawing tools says them.</summary>
public sealed record DitchSteps(
    double WidthStepM, double DepthStepM, double IntakeStepM, double SlopeStepMPerM, double MaxSlopeMPerM);

/// <summary>
/// The width, depth, intake and slope of the next ditch (rules 31 and 32 of the extension of the trace tools). Each
/// change is a step of the plan, and the values outlast it. A new width or depth cuts the stroke in progress; a new
/// intake or slope goes for the whole of it. It belongs to the view thread.
/// </summary>
public sealed class DitchOptions
{
    private const int MillimetresPerMetre = 1000;

    // The slope is counted in millionths of a metre per metre, a hundredth of the finest step data/ allows.
    private const int SlopeUnitsPerMetrePerMetre = 1_000_000;

    private readonly ToolPlan _plan;
    private readonly (int Min, int Max, int Step) _width;
    private readonly (int Min, int Max, int Step) _depth;
    private readonly (int Min, int Max, int Step) _intakeRange;
    private readonly (int Min, int Max, int Step) _slopeRange;

    // Null while the player leaves the intake at the depth, which it then follows.
    private int? _intake;
    private int _slope;

    public DitchOptions(ToolPlan plan, DitchLimits limits, DitchSteps steps)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(steps);
        _plan = plan;
        _width = (
            Millimetres(limits.MinWidthM), Millimetres(limits.MaxWidthM), Millimetres(steps.WidthStepM));
        _depth = (Units(limits.MinDepthM), Units(limits.MaxDepthM), Units(steps.DepthStepM));
        _intakeRange = (Units(limits.MinIntakeM), Units(limits.MaxIntakeM), Units(steps.IntakeStepM));
        _slopeRange = (
            0,
            Rounded(steps.MaxSlopeMPerM, SlopeUnitsPerMetrePerMetre),
            Rounded(steps.SlopeStepMPerM, SlopeUnitsPerMetrePerMetre));
        (WidthMm, Depth) = (Millimetres(limits.DefaultWidthM), Units(limits.DefaultDepthM));
        _slope = (int)Math.Min(_slopeRange.Max, limits.DefaultSlope.FloorOf(SlopeUnitsPerMetrePerMetre));
        Register();
    }

    public int WidthMm { get; private set; }

    /// <summary>Under the ground the ditch runs on, in units of elevation.</summary>
    public int Depth { get; private set; }

    /// <summary>Under the shore at the first face, in units of elevation.</summary>
    public int IntakeDepth => _intake ?? Depth;

    /// <summary>Fall of the bed per metre of ditch.</summary>
    public Ratio Slope => new(_slope, SlopeUnitsPerMetrePerMetre);

    public void Widen() => SetWidth(Up(WidthMm, _width));

    public void Narrow() => SetWidth(Down(WidthMm, _width));

    public void Deepen() => SetDepth(Up(Depth, _depth));

    public void Shallow() => SetDepth(Down(Depth, _depth));

    public void DeepenIntake() => SetIntake(Up(IntakeDepth, _intakeRange));

    public void ShallowIntake() => SetIntake(Down(IntakeDepth, _intakeRange));

    public void Steepen() => SetSlope(Up(_slope, _slopeRange));

    public void Flatten() => SetSlope(Down(_slope, _slopeRange));

    private void Register()
    {
        _plan.Register(new StrokeRule(SubTool.Ditch)
        {
            Size = () => new StrokeSize(WidthMm, Depth),
            Bed = () => new StrokeBed(_intake, Slope),
            AtCut = FollowingTheDepth,
        });

        // The intake and the slope are not of any point, so they go with the plan as a whole.
        _plan.Keep(SubTool.Ditch, () =>
        {
            var (intake, slope) = (_intake, _slope);
            return () => (_intake, _slope) = (intake, slope);
        });
    }

    // [PREGUNTA: aplicada la recomendada] The ditch a cut starts takes its depth as intake, so a touched intake is let
    // go with the cut and comes back when it is undone.
    private OptionAdjusted FollowingTheDepth()
    {
        var previous = _intake;
        return new(() => _intake = null, () => _intake = previous);
    }

    // With a plan of another sub-tool the keys of the ditch do nothing to it (rule 6).
    private bool HasAnotherPlan => _plan.SubTool is { } drawn && drawn != SubTool.Ditch;

    private void SetWidth(int next)
    {
        var previous = WidthMm;
        Change(next != previous, () => WidthMm = next, () => WidthMm = previous);
    }

    private void SetDepth(int next)
    {
        var previous = Depth;
        Change(next != previous, () => Depth = next, () => Depth = previous);
    }

    // [PREGUNTA: aplicada la recomendada] Only the buttons of the intake make it equal to the depth again; a depth
    // that passes over a touched intake leaves it touched.
    private void SetIntake(int next)
    {
        var (previous, chosen) = (_intake, next == Depth ? (int?)null : next);
        Change(next != IntakeDepth, () => _intake = chosen, () => _intake = previous);
    }

    private void SetSlope(int next)
    {
        var previous = _slope;
        Change(next != previous, () => _slope = next, () => _slope = previous);
    }

    // At a limit there is nothing to change, and no step to undo.
    private void Change(bool isChange, Action apply, Action revert)
    {
        if (isChange && !HasAnotherPlan)
        {
            _plan.Adjust(apply, revert);
        }
    }

    private static int Up(int value, (int Min, int Max, int Step) range) => Math.Min(range.Max, value + range.Step);

    private static int Down(int value, (int Min, int Max, int Step) range) => Math.Max(range.Min, value - range.Step);

    private static int Millimetres(double metres) => Rounded(metres, MillimetresPerMetre);

    private static int Units(double metres) => Rounded(metres, Elevation.UnitsPerMetre);

    private static int Rounded(double value, int unitsPerOne) =>
        checked((int)Math.Round(value * unitsPerOne, MidpointRounding.AwayFromZero));
}
