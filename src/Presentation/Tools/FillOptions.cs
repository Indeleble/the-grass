using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>The values of the fill, in metres and square metres, as the data of the drawing tools says them.</summary>
public sealed record FillLimits(double HeightStepM, double MinAreaM2, double MinWidthM);

/// <summary>
/// The target level of the areas to fill (tools rules 9 and 19) and the smallest area kept. Each change is a step of the
/// plan (rule 6). It belongs to the view thread.
/// </summary>
public sealed class FillOptions
{
    private const int CentimetresPerMetre = 100;
    private const int MillimetresPerMetre = 1000;
    private const long SquareMmPerSquareMetre = (long)MillimetresPerMetre * MillimetresPerMetre;

    private readonly ToolPlan _plan;
    private readonly Func<Mm2, double> _groundHeightM;
    private readonly int _step;

    // Null until the first vertex ever; an emptied plan keeps the last one, which nobody sees.
    private int? _level;

    // Which step on the content put the level in force: a change of level is taken back or done again only over the
    // same one, so that it does nothing once its step is gone from under it.
    private object? _origin;

    /// <param name="groundHeightM">The height of the ground under a point, in metres.</param>
    /// <param name="activeSubTool">Which sub-tool of the terrain tool the player has.</param>
    public FillOptions(
        ToolPlan plan, FillLimits limits, Func<Mm2, double> groundHeightM, Func<SubTool> activeSubTool)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(groundHeightM);
        ArgumentNullException.ThrowIfNull(activeSubTool);
        (_plan, _groundHeightM) = (plan, groundHeightM);
        _step = Rounded(limits.HeightStepM * Elevation.UnitsPerMetre);
        MinWidthMm = Rounded(limits.MinWidthM * MillimetresPerMetre);
        var minArea = (long)Math.Round(limits.MinAreaM2 * SquareMmPerSquareMetre, MidpointRounding.AwayFromZero);
        plan.Register(new StrokeRule(SubTool.Fill)
        {
            Area = new AreaRule(
                minArea,
                () => _level,
                point => Becoming(GroundLevel(point), LevelLeftInPlan),
                level => Becoming(level, () => null)),
        });
        plan.FollowSubTool(activeSubTool);
    }

    /// <summary>In units of elevation; null while the plan holds no fill.</summary>
    public int? Level => _plan.SubTool == SubTool.Fill ? _level : null;

    /// <summary>The width the first side of an area is drawn with, before there is an area.</summary>
    public int MinWidthMm { get; }

    public void Raise() => Change(_step);

    public void Lower() => Change(-_step);

    // No limit: what cannot be done is said by the evaluator.
    private void Change(int by)
    {
        if (Level is { } previous)
        {
            var next = previous + by;
            var origin = _origin;
            _plan.Adjust(() => Move(origin, next), () => Move(origin, previous));
        }
    }

    private void Move(object? origin, int level)
    {
        if (_origin == origin)
        {
            _level = level;
        }
    }

    // The level that goes with a step on the content. Taking it back remembers the value it had then: the back chain of
    // rule 2b can take a vertex from under a later change, and doing it again has to give that change back.
    // leftInPlan is the level of what stays in the plan without the step, which goes before the one there was.
    private PlanOption Becoming(int level, Func<int?> leftInPlan)
    {
        var origin = new object();
        (int? Level, object? Origin) previous = default;
        return new(
            () =>
            {
                previous = (_level, _origin);
                (_level, _origin) = (level, origin);
            },
            () =>
            {
                level = _level ?? level;
                (_level, _origin) = (leftInPlan() ?? previous.Level, previous.Origin);
            });
    }

    // Only an area that came back can still be there once the first vertex is taken from under it.
    private int? LevelLeftInPlan() => _plan.Strokes.LastOrDefault(stroke => stroke.Level is not null)?.Level;

    // To the centimetre.
    private int GroundLevel(Mm2 point) =>
        Rounded(_groundHeightM(point) * CentimetresPerMetre) * (Elevation.UnitsPerMetre / CentimetresPerMetre);

    private static int Rounded(double value) => checked((int)Math.Round(value, MidpointRounding.AwayFromZero));
}
