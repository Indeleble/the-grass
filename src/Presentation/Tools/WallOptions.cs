using System;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>The values of the free wall, as the data of the drawing tools and of the terraforming say them.</summary>
/// <param name="HeightStepM">The height of a new wall, and what each change adds or takes.</param>
/// <param name="Material">The material the wall is built of, that of <c>default_wall_material</c>: its place among the
/// wall materials of the terraforming.</param>
/// <param name="MaxHeightM">The tallest wall that material holds.</param>
public sealed record WallLimits(double HeightStepM, int Material, double MaxHeightM);

/// <summary>
/// The height of the free wall (story 088d2), one for the whole plan, and what its strokes are drawn like. Each change
/// of height is a step of the plan (rule 6) and it outlasts the plan. It belongs to the view thread.
/// </summary>
public sealed class WallOptions
{
    private readonly ToolPlan _plan;
    private readonly int _step;

    /// <param name="activeSubTool">Which sub-tool of the terrain tool the player has.</param>
    public WallOptions(ToolPlan plan, WallLimits limits, Func<SubTool> activeSubTool)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(activeSubTool);
        _plan = plan;
        _step = checked((int)Math.Round(limits.HeightStepM * Elevation.UnitsPerMetre, MidpointRounding.AwayFromZero));
        Height = _step;
        Material = limits.Material;

        // Rounded as the validation of the owner does.
        MaxHeight = checked((int)Math.Round(limits.MaxHeightM * Elevation.UnitsPerMetre));

        // No size and no area: a wall is a line, and its width is that of a cell.
        plan.Register(new StrokeRule(SubTool.Wall));
        plan.FollowSubTool(activeSubTool);
        plan.Keep(SubTool.Wall, HoldHeight);
    }

    /// <summary>The place of the material of the wall among those of the terraforming.</summary>
    public int Material { get; }

    /// <summary>The crown over the ground of the first point, in units of elevation.</summary>
    public int Height { get; private set; }

    /// <summary>The tallest wall the material holds, in units of elevation. The height is not held to it: the evaluator
    /// says when it is passed.</summary>
    public int MaxHeight { get; }

    public void Raise() => SetHeight(checked(Height + _step));

    public void Lower() => SetHeight(Math.Max(_step, Height - _step));

    /// <summary>Takes the height of a plan that comes back to the tool; it is not a step of the player.</summary>
    internal void Restore(int height) => Height = height;

    /// <summary>The stroke to terraform for a stroke of the plan.</summary>
    internal static TerraformingStroke StrokeOf(PlanStroke stroke) => new([.. stroke.Points], GridResolve.CellSizeMm, 0);

    private Action HoldHeight()
    {
        var held = Height;
        return () => Height = held;
    }

    // With a plan of another sub-tool the keys of the wall do nothing to it (rule 6).
    private void SetHeight(int next)
    {
        var previous = Height;
        if (next != previous && (_plan.SubTool ?? SubTool.Wall) == SubTool.Wall)
        {
            _plan.Adjust(() => Height = next, () => Height = previous);
        }
    }
}
