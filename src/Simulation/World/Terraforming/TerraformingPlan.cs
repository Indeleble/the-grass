using System;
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
/// One stroke of a terraforming plan, with its own size: a change of the width or the depth of the tool is for what is
/// drawn from then on (interface rule 6).
/// </summary>
/// <param name="Points">A polyline in <see cref="TerraformingForm.Line"/>, a polygon in
/// <see cref="TerraformingForm.Area"/>.</param>
/// <param name="WidthMm">Only for <see cref="TerraformingForm.Line"/>.</param>
/// <param name="Level">In a line, the depth under the ground at the first point of the stroke; in an area, the
/// absolute target level.</param>
public readonly record struct TerraformingStroke(ImmutableArray<Mm2> Points, int WidthMm, int Level)
{
    // Records compare an immutable array by its backing array, so the points are compared by element.
    public bool Equals(TerraformingStroke other) =>
        WidthMm == other.WidthMm && Level == other.Level && Points.AsSpan().SequenceEqual(other.Points.AsSpan());

    public override int GetHashCode()
    {
        var hash = StableHash.Combine(WidthMm, Level);
        foreach (var point in Points.AsSpan())
        {
            hash = StableHash.Combine(hash, StableHash.Combine(point.X, point.Z));
        }

        return StableHash.Combine(hash, Points.AsSpan().Length);
    }
}

/// <summary>
/// A terraforming plan as the tools draw it, before it is resolved to cells (interface rules 17 to 19, 23). Levels
/// are plain <see cref="int"/> units of <c>Elevation</c>, as in the crown height of a road, so that the
/// presentation need not name the terrain.
/// </summary>
/// <param name="Strokes">Each with its own width and level.</param>
/// <param name="WallMaterial">Index of the material of a free wall; 0 for the other actions.</param>
/// <param name="WallHeight">Height of a free wall; 0 for the other actions.</param>
public sealed record TerraformingPlan(
    TerraformingAction Action,
    TerraformingForm Form,
    ImmutableArray<TerraformingStroke> Strokes,
    int WallMaterial = 0,
    int WallHeight = 0)
{
    // Records compare an immutable array by its backing array, so the strokes are compared by element.
    public bool Equals(TerraformingPlan? other) =>
        other is not null
        && Action == other.Action
        && Form == other.Form
        && WallMaterial == other.WallMaterial
        && WallHeight == other.WallHeight
        && Strokes.IsDefault == other.Strokes.IsDefault
        && Strokes.AsSpan().SequenceEqual(other.Strokes.AsSpan());

    public override int GetHashCode()
    {
        var hash = StableHash.Combine(StableHash.Combine((int)Action, (int)Form), StableHash.Combine(WallMaterial, WallHeight));
        foreach (var stroke in Strokes.AsSpan())
        {
            hash = StableHash.Combine(hash, stroke.GetHashCode()); // premisas-ok: the stable hash of the stroke, above
        }

        return hash;
    }
}

/// <summary>Not <see cref="HashCode"/>: it is seeded per process, and nothing in the simulation may depend on
/// that.</summary>
file static class StableHash
{
    private const int Prime = 31; // a technical constant of the hash, not a design value

    public static int Combine(int seed, int value) => unchecked((seed * Prime) + value);
}
