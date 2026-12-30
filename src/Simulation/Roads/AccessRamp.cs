using System;

namespace TheGrass.Simulation.Roads;

/// <summary>Where a ramp starts in the samples of a profile.</summary>
/// <param name="From">The sample at the end of the deck.</param>
/// <param name="To">The last sample the ramp may reach, which it never moves: a node.</param>
/// <param name="Height">The height of the deck, in the fine units of the ground.</param>
internal readonly record struct RampStart(int From, int To, long Height);

/// <summary>The ramp a road that follows the terrain leaves a deck with (roads rule 9). Pure.</summary>
internal static class AccessRamp
{
    /// <summary>Takes the samples from the end of the deck at the limit until the profile is within reach.</summary>
    /// <returns>The first sample left on the profile; null when the ramp does not reach it.</returns>
    public static int? Lay(Span<long> heights, ReadOnlySpan<long> distancesMm, RampStart start, int maxRisePpm) =>
        throw new NotImplementedException();
}
