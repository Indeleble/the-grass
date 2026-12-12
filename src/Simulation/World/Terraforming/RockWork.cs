using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The rock a cut takes out of one cell, between two levels.</summary>
/// <param name="Reference">
/// The depth reference of the cell, fixed for the whole game: the base of the outcrop in an outcrop cell, the initial
/// surface elsewhere (rule 7).
/// </param>
/// <param name="IsOutcrop">Whether generation made the cell an outcrop, even if it is gone by now.</param>
/// <param name="VolumePerElevationUnit">The volume of one unit of elevation over the area of the cell.</param>
public readonly record struct RockCut(
    Elevation Top, Elevation Bottom, Elevation Reference, bool IsOutcrop, Volume VolumePerElevationUnit);

/// <summary>The work of cutting rock (terraforming, F3).</summary>
public static class RockWork
{
    public static ExactWork Of(TerraformingParameters parameters, RockCut cut) => throw new NotImplementedException();
}
