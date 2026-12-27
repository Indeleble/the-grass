using System;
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
            Area = new AreaRule(minArea, GroundLevelAt),
        });
        plan.FollowSubTool(activeSubTool);
    }

    /// <summary>In units of elevation; null while the plan holds no fill.</summary>
    public int? Level => _plan.SubTool == SubTool.Fill ? _plan.Level : null;

    /// <summary>The width the first side of an area is drawn with, before there is an area.</summary>
    public int MinWidthMm { get; }

    public void Raise() => Change(_step);

    public void Lower() => Change(-_step);

    // No limit: what cannot be done is said by the evaluator.
    private void Change(int by)
    {
        if (Level is { } level)
        {
            _plan.ChangeLevel(level + by);
        }
    }

    /// <summary>The level the first vertex of an area puts there: that of the ground, to the centimetre, in units of
    /// elevation.</summary>
    internal int GroundLevelAt(Mm2 point) =>
        Rounded(_groundHeightM(point) * CentimetresPerMetre) * (Elevation.UnitsPerMetre / CentimetresPerMetre);

    private static int Rounded(double value) => checked((int)Math.Round(value, MidpointRounding.AwayFromZero));
}
