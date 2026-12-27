#pragma warning disable CA1822 // Signatures without behaviour, for the failing tests.
using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>The values of the fill, in metres and square metres, as the data of the drawing tools says them.</summary>
public sealed record FillLimits(double HeightStepM, double MinAreaM2, double MinWidthM);

/// <summary>
/// The target level of the areas to fill (tools rules 9 and 19) and the smallest area kept. Each change is a step of the
/// plan (rule 6). It belongs to the view thread.
/// </summary>
public sealed class FillOptions
{
    /// <param name="groundHeightM">The height of the ground under a point, in metres.</param>
    /// <param name="activeSubTool">Which sub-tool of the terrain tool the player has.</param>
    public FillOptions(
        ToolPlan plan, FillLimits limits, Func<Mm2, double> groundHeightM, Func<SubTool> activeSubTool)
    {
    }

    /// <summary>In units of elevation; null while there is no vertex of a fill.</summary>
    public int? Level => null;

    /// <summary>The width the first side of an area is drawn with, before there is an area.</summary>
    public int MinWidthMm => 0;

    public void Raise()
    {
    }

    public void Lower()
    {
    }
}
