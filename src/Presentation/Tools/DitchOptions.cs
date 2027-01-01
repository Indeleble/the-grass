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

/// <summary>A value of the ditch the player moves with a pair of buttons.</summary>
public enum DitchOption
{
    Width,
    Depth,
    Intake,
    Slope,
}

/// <summary>
/// The width, depth, intake and slope of the next ditch (rules 31 and 32 of the extension of the trace tools). Each
/// change is a step of the plan, and the values outlast it. A new width or depth cuts the stroke in progress; a new
/// intake or slope goes for the whole of it, and so does "at one height", which is of that stroke alone. It belongs to
/// the view thread.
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

    // Only the preview of the plan knows it.
    private Func<int?> _jointIntake = () => null;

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
        var slope = (int)Math.Min(_slopeRange.Max, limits.DefaultSlope.FloorOf(SlopeUnitsPerMetrePerMetre));
        _plan.Register(new StrokeRule(SubTool.Ditch)
        {
            Size = () => new StrokeSize(WidthMm, Depth),
            FirstBed = new StrokeBed(null, SlopeOf(slope)),
            NeedsAFace = true,
        });
    }

    public int WidthMm { get; private set; }

    /// <summary>Under the ground the ditch runs on, in units of elevation.</summary>
    public int Depth { get; private set; }

    /// <summary>Under the shore at the face of the high side, in units of elevation.</summary>
    public int IntakeDepth => Bed.IntakeDepth ?? UntouchedIntake;

    /// <summary>The intake that meets the ditch the stroke in progress carries on from, which it has while the player
    /// does not touch it, in units of elevation; null if none.</summary>
    public int? JointIntake => _jointIntake();

    /// <summary>Says where <see cref="JointIntake"/> comes from; until then there is none.</summary>
    internal void TakeJointIntakeFrom(Func<int?> source) => _jointIntake = source;

    /// <summary>Fall of the bed per metre of ditch.</summary>
    public Ratio Slope => Bed.Slope;

    public void Widen() => Raise(DitchOption.Width);

    public void Narrow() => Lower(DitchOption.Width);

    public void Deepen() => Raise(DitchOption.Depth);

    public void Shallow() => Lower(DitchOption.Depth);

    public void DeepenIntake() => Raise(DitchOption.Intake);

    public void ShallowIntake() => Lower(DitchOption.Intake);

    public void Steepen() => Raise(DitchOption.Slope);

    public void Flatten() => Lower(DitchOption.Slope);

    public bool CanLower(DitchOption option) => ValueOf(option) > RangeOf(option).Min;

    public bool CanRaise(DitchOption option) => ValueOf(option) < RangeOf(option).Max;

    public void Lower(DitchOption option) => Set(option, Down(ValueOf(option), RangeOf(option)));

    public void Raise(DitchOption option) => Set(option, Up(ValueOf(option), RangeOf(option)));

    /// <summary>Puts or takes off "at one height" on the whole stroke in progress, without cutting it.</summary>
    public void SetLevel(bool isLevel)
    {
        if (_plan.CurrentPlanStroke is { SubTool: SubTool.Ditch })
        {
            ChangeBed(Bed.LevelChoice != isLevel, Bed with { LevelChoice = isLevel });
        }
    }

    // What no touch means: the bed of the ditch it carries on from, or else its own depth.
    private int UntouchedIntake => JointIntake ?? DepthOfTheIntake;

    // The plan has one since the constructor registered it.
    private StrokeBed Bed => _plan.Bed!.Value;

    private int SlopeUnits => (int)Slope.FloorOf(SlopeUnitsPerMetrePerMetre);

    // The intake goes for the whole stroke in progress, whose depth a new one does not change until the next click.
    private int DepthOfTheIntake =>
        _plan.CurrentPlanStroke is { SubTool: SubTool.Ditch, Size: { } size } ? size.Depth : Depth;

    // With a plan of another sub-tool the keys of the ditch do nothing to it (rule 6).
    private bool HasAnotherPlan => _plan.SubTool is { } drawn && drawn != SubTool.Ditch;

    private int ValueOf(DitchOption option) => option switch
    {
        DitchOption.Width => WidthMm,
        DitchOption.Depth => Depth,
        DitchOption.Intake => IntakeDepth,
        DitchOption.Slope => SlopeUnits,
        _ => throw new ArgumentOutOfRangeException(nameof(option), option, null),
    };

    private (int Min, int Max, int Step) RangeOf(DitchOption option) => option switch
    {
        DitchOption.Width => _width,
        DitchOption.Depth => _depth,
        DitchOption.Intake => _intakeRange,
        DitchOption.Slope => _slopeRange,
        _ => throw new ArgumentOutOfRangeException(nameof(option), option, null),
    };

    private void Set(DitchOption option, int next)
    {
        switch (option)
        {
            case DitchOption.Width:
                SetWidth(next);
                break;
            case DitchOption.Depth:
                SetDepth(next);
                break;
            case DitchOption.Intake:
                SetIntake(next);
                break;
            default:
                SetSlope(next);
                break;
        }
    }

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

    // [PREGUNTA: aplicada la recomendada] Only the buttons of the intake leave it untouched again, back at the value it
    // had; a depth that passes over a touched intake leaves it touched.
    private void SetIntake(int next)
    {
        int? chosen = next == UntouchedIntake ? null : next;
        ChangeBed(next != IntakeDepth, TakenOffLevel with { IntakeDepth = chosen });
    }

    private void SetSlope(int next) => ChangeBed(next != SlopeUnits, TakenOffLevel with { Slope = SlopeOf(next) });

    // Touching the intake or the slope takes off a ditch put at one height; left to its ends, they do it by themselves.
    private StrokeBed TakenOffLevel => Bed.LevelChoice is true ? Bed with { LevelChoice = false } : Bed;

    private void ChangeBed(bool isChange, StrokeBed next)
    {
        if (isChange && !HasAnotherPlan)
        {
            _plan.ChangeBed(next);
        }
    }

    // At a limit there is nothing to change, and no step to undo.
    private void Change(bool isChange, Action apply, Action revert)
    {
        if (isChange && !HasAnotherPlan)
        {
            _plan.Adjust(apply, revert);
        }
    }

    private static Ratio SlopeOf(int units) => new(units, SlopeUnitsPerMetrePerMetre);

    // A joint may ask for an intake past the deepest: that is not raised, and lowered it comes back in range.
    private static int Up(int value, (int Min, int Max, int Step) range) =>
        Math.Max(value, Math.Min(range.Max, value + range.Step));

    private static int Down(int value, (int Min, int Max, int Step) range) =>
        Math.Clamp(value - range.Step, range.Min, range.Max);

    private static int Millimetres(double metres) => Rounded(metres, MillimetresPerMetre);

    private static int Units(double metres) => Rounded(metres, Elevation.UnitsPerMetre);

    private static int Rounded(double value, int unitsPerOne) =>
        checked((int)Math.Round(value * unitsPerOne, MidpointRounding.AwayFromZero));
}
