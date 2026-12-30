using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>Where a ramp starts in the samples of a profile.</summary>
/// <param name="From">The sample at the end of the deck.</param>
/// <param name="To">The last sample the ramp may reach, which it never moves: a node.</param>
/// <param name="Height">The height of the deck, in the fine units of the ground.</param>
internal readonly record struct RampStart(int From, int To, long Height);

/// <summary>The part of a profile on the ramp of a deck, from and to along its axis: up to its foot.</summary>
internal readonly record struct DeckRamp(long FromMm, long ToMm);

/// <summary>The ramp a road that follows the terrain leaves a deck with (roads rule 9). Pure.</summary>
internal static class AccessRamp
{
    // Millionths: a unit conversion.
    private const int PpmPerOne = 1_000_000;

    /// <summary>
    /// Takes a profile down, or up, from the ends of the decks it starts or ends at. Two that do not both fit in it
    /// are one uniform ramp from deck to deck.
    /// </summary>
    /// <param name="starts">The one at the start of the profile first.</param>
    /// <returns>The samples on a ramp, which rule 4 governs and not the adjustment to the terrain.</returns>
    public static bool[] LayAll(
        long[] heights, ReadOnlySpan<long> distancesMm, IReadOnlyList<RampStart> starts, int maxRisePpm)
    {
        var isRamp = new bool[heights.Length];
        if (starts is [var first, var second] && first.To == second.From && second.To == first.From)
        {
            LayBetween(heights, distancesMm, (first, second), maxRisePpm, isRamp);

            return isRamp;
        }

        foreach (var start in starts)
        {
            var isOffProfile = IsOffProfile(heights, start);
            Mark(isRamp, start, Lay(heights, distancesMm, start, maxRisePpm), isOffProfile);
        }

        return isRamp;
    }

    /// <summary>
    /// Takes the samples from the end of the deck at the limit until the profile is within reach or crosses the ramp.
    /// </summary>
    /// <returns>The first sample left on the profile; null when the ramp does not reach it.</returns>
    public static int? Lay(Span<long> heights, ReadOnlySpan<long> distancesMm, RampStart start, int maxRisePpm)
    {
        var direction = Math.Sign(start.To - start.From);
        var fromDeck = heights[start.From] - start.Height;
        var side = 0;
        heights[start.From] = start.Height;
        for (var i = start.From + direction; ; i += direction)
        {
            var run = Math.Abs(distancesMm[i] - distancesMm[i - direction]);
            // Rounded down, so that no step of the ramp is over the limit.
            var reach = (long)((Int128)maxRisePpm * GroundSurface.FineOfMm(run) / PpmPerOne);
            var rise = heights[i] - heights[i - direction];

            // An end within a step of the profile already touches it, and is on neither side.
            if (i == start.From + direction && Math.Abs(fromDeck) > reach)
            {
                side = Math.Sign(fromDeck);
            }

            if (Math.Abs(rise) <= reach || side * Math.Sign(rise) < 0)
            {
                return i;
            }

            if (i == start.To)
            {
                return null;
            }

            side = Math.Sign(rise);
            heights[i] = heights[i - direction] + (side * reach);
        }
    }

    private static void LayBetween(
        long[] heights, ReadOnlySpan<long> distancesMm, (RampStart First, RampStart Second) decks, int maxRisePpm,
        bool[] isRamp)
    {
        var (first, second) = decks;
        var (forwards, backwards) = ((long[])heights.Clone(), (long[])heights.Clone());
        var firstFoot = Lay(forwards, distancesMm, first, maxRisePpm);
        var secondFoot = Lay(backwards, distancesMm, second, maxRisePpm);
        if (firstFoot <= secondFoot)
        {
            Mark(isRamp, first, firstFoot, IsOffProfile(heights, first));
            Mark(isRamp, second, secondFoot, IsOffProfile(heights, second));
            forwards.AsSpan(0, firstFoot.Value).CopyTo(heights);
            var after = secondFoot.Value + 1;
            backwards.AsSpan(after).CopyTo(heights.AsSpan(after));

            return;
        }

        var (length, rise) = (distancesMm[^1], (Int128)(second.Height - first.Height));
        for (var i = 0; i < heights.Length; i++)
        {
            heights[i] = first.Height + (long)Exact.Rounded(rise * distancesMm[i], length);
            isRamp[i] = true;
        }
    }

    // Less than a tenth of a millimetre is the rounding of the height of the deck.
    private static bool IsOffProfile(long[] heights, RampStart start) =>
        Math.Abs(heights[start.From] - start.Height) >= GroundSurface.FinePerTenthMm;

    // From a deck flush with the profile to a foot next to it there is no ramp.
    private static void Mark(bool[] isRamp, RampStart start, int? foot, bool isOffProfile)
    {
        var end = foot ?? start.To;
        if (!isOffProfile && Math.Abs(end - start.From) <= 1)
        {
            return;
        }

        var direction = Math.Sign(end - start.From);
        for (var i = start.From; i != end; i += direction)
        {
            isRamp[i] = true;
        }
    }
}
