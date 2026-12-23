using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What a terraforming plan does to the ground.</summary>
public enum TerraformingAction
{
    Excavate,
    Fill,
    FreeWall,
}

/// <summary>How the strokes of a terraforming plan are read.</summary>
public enum TerraformingForm
{
    /// <summary>Each stroke is a polyline with a width.</summary>
    Line,

    /// <summary>Each stroke is a polygon.</summary>
    Area,
}

/// <summary>
/// A terraforming plan as the tools draw it, before it is resolved to cells (interface rules 17 to 19, 23). Levels
/// are plain <see cref="int"/> units of <c>Elevation</c>, as in the crown height of a road, so that the
/// presentation need not name the terrain.
/// </summary>
/// <param name="Strokes">A polyline per stroke in <see cref="TerraformingForm.Line"/>, a polygon in
/// <see cref="TerraformingForm.Area"/>.</param>
/// <param name="WidthMm">Only for <see cref="TerraformingForm.Line"/>.</param>
/// <param name="Level">In a line, the depth under the ground at the first point of each stroke; in an area, the
/// absolute target level.</param>
/// <param name="WallMaterial">Index of the material of a free wall; 0 for the other actions.</param>
/// <param name="WallHeight">Height of a free wall; 0 for the other actions.</param>
public sealed record TerraformingPlan(
    TerraformingAction Action,
    TerraformingForm Form,
    ImmutableArray<ImmutableArray<Mm2>> Strokes,
    int WidthMm,
    int Level,
    int WallMaterial = 0,
    int WallHeight = 0);
