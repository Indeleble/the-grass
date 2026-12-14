using System.Collections.Immutable;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>The ids of the costs of a roads plan.</summary>
public static class RoadPlanCosts
{
    /// <summary>Reference work of the surface and the earthworks, in milliseconds (roads F5).</summary>
    public const string Work = "road_work";
}

/// <summary>The levels a plan section asks of terraforming.</summary>
/// <param name="Strip">The cells under its width, in ascending order of cell; none where it reuses a road.
/// </param>
/// <param name="Platforms">Those of the junctions it is a branch of; they prevail over the strip.</param>
public sealed record RoadSectionSurface(
    ImmutableArray<TargetCell> Strip, ImmutableArray<JunctionPlatform> Platforms);
