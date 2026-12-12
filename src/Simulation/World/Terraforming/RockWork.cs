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
    // Hours per cubic metre times cubic centimetres gives milliseconds by 3 600 000 / 1 000 000.
    internal const int MsPerHourCm3Numerator = 18;
    internal const int MsPerHourCm3Denominator = 5;

    public static ExactWork Of(TerraformingParameters parameters, RockCut cut)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var split = Math.Clamp(cut.Reference.Units, cut.Bottom.Units, cut.Top.Units);
        var aboveFactor = cut.IsOutcrop ? parameters.OutcropRockWorkFactor : parameters.MassiveRockWorkFactor;

        return Part(parameters, cut, cut.Top.Units, split, aboveFactor)
            + Part(parameters, cut, split, cut.Bottom.Units, parameters.MassiveRockWorkFactor);
    }

    // One side of the reference: the work is linear in the depth there, so the centre gives the exact value.
    private static ExactWork Part(TerraformingParameters parameters, RockCut cut, int top, int bottom, Ratio factor)
    {
        var volumeCm3 = (Int128)(top - bottom) * cut.VolumePerElevationUnit.CubicCentimetres;

        // Twice the depth of the centre, to stay in whole units.
        var doubleDepth = Math.Max(0, (2L * cut.Reference.Units) - top - bottom);
        var excavation = parameters.ExcavationWorkPerM3H;
        var increase = parameters.RockWorkIncreasePerM;
        var depthScale = (Int128)increase.Denominator * 2 * Elevation.UnitsPerMetre;

        return new ExactWork(
            checked(volumeCm3 * MsPerHourCm3Numerator * excavation.Numerator * factor.Numerator
                * (depthScale + ((Int128)increase.Numerator * doubleDepth))),
            checked((Int128)MsPerHourCm3Denominator * excavation.Denominator * factor.Denominator * depthScale));
    }
}
