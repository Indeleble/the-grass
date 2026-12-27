using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>The values of the free wall, as the data of the drawing tools and of the terraforming say them.</summary>
public sealed record WallLimits(
    double HeightStepM, string DefaultMaterial, IReadOnlyList<WallMaterialParameters> Materials);

public sealed class WallOptions
{
    public WallOptions(ToolPlan plan, WallLimits limits, Func<SubTool> activeSubTool)
    {
    }

    public int Material { get; }

    public int Height { get; private set; }

    public int MaxHeight { get; }

    public void Raise() => Height += 0;

    public void Lower() => Height += 0;
}
