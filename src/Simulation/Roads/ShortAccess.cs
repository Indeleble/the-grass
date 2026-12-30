using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>A road off one deck that nothing but its length keeps from the ground.</summary>
/// <param name="IsDeckFirst">Whether it is drawn from the deck.</param>
/// <param name="Deck">Its end on the deck.</param>
/// <param name="Free">Its other end.</param>
/// <param name="DeckHeight">In tenths of a millimetre.</param>
/// <param name="LengthMm">Along its axis.</param>
/// <param name="MaxRisePpm">The slope of its ramp.</param>
internal readonly record struct FreeEndedAccess(
    bool IsDeckFirst, Mm2 Deck, Mm2 Free, int DeckHeight, long LengthMm, int MaxRisePpm);

/// <summary>A road too short to come down from a footbridge, told from a steep one (roads rule 9). Pure.</summary>
internal static class ShortAccess
{
    /// <summary>
    /// The faults of an access. The last step of a ramp that rides to its free end, and is still off the ground there,
    /// is not a slope of the road: it is too short. The fault then gives two lengths, not where it is.
    /// </summary>
    public static IEnumerable<ProfileFault> Naming(
        FreeEndedAccess access, TerrainFollowingProfile profile, IReadOnlyList<ProfileFault> faults,
        GroundSurface ground)
    {
        var length = access.LengthMm;
        bool IsLastStep(ProfileFault fault) => fault.Code == RoadPlanReasons.SlopeTooSteep
            && (access.IsDeckFirst ? fault.ToMm == length : fault.FromMm == 0);

        // A ramp that reaches the ground before the end does not cover the whole road.
        if (profile.DeckRamps() is not [var ramp] || ramp != new DeckRamp(0, length) || !faults.Any(IsLastStep))
        {
            return faults;
        }

        // One that crosses it on the last step does, and that step is a bank, which a longer road climbs too.
        var last = faults.First(IsLastStep);
        var (deck, foot, free) = access.IsDeckFirst ? (0L, last.FromMm, length) : (length, last.ToMm, 0L);
        var side = Math.Sign(profile.HeightAt(deck) - profile.HeightAt(foot));
        if (side == 0 || side != Math.Sign(profile.HeightAt(foot) - profile.HeightAt(free)))
        {
            return faults;
        }

        return faults.Where(fault => !IsLastStep(fault))
            .Append(new(RoadPlanReasons.AccessTooShort, length, LengthNeededBy(access, side, ground)));
    }

    // [PREGUNTA: aplicada la recomendada] Past the free end the ground is taken to go on as it does from the deck to
    // it, on a straight line. Zero when the ramp gets no nearer to it.
    // The side is 1 for a ramp down and -1 for one up.
    private static long LengthNeededBy(FreeEndedAccess access, int side, GroundSurface ground)
    {
        var length = access.LengthMm;
        var deck = (long)access.DeckHeight * GroundSurface.FinePerTenthMm;
        var (under, ahead) = (ground.FineAt(access.Deck), ground.FineAt(access.Free));
        var gap = side * (deck - under);
        var fall = (long)((Int128)access.MaxRisePpm * GroundSurface.FineOfMm(length) / 1_000_000);
        var closed = fall + (side * (ahead - under));
        if (closed <= 0)
        {
            return 0;
        }

        // Rounded up, and never the length it has, which the rounding of the ramp can leave a hair short; a ground
        // falling all but as fast as the ramp asks for more than a parameter holds.
        var needed = (((Int128)length * gap) + closed - 1) / closed;

        return (long)Int128.Clamp(needed, length + 1, int.MaxValue);
    }
}
