using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>A bed height the player fixes on one face of the chain.</summary>
public readonly record struct PinnedBed(int Face, Elevation Bed);

/// <summary>The bed of a ditch, face by face from its start.</summary>
/// <param name="BedUnits">Bed below the elevation of each face, in units of elevation; empty when refused.</param>
/// <param name="Excavated">The earth of the whole ditch; zero when refused.</param>
/// <param name="Reason">One of <see cref="DitchReasons"/>; null if the ditch can be dug.</param>
/// <param name="FaultFace">The place in the chain of the first face at fault.</param>
public sealed record DitchBedResult(
    IReadOnlyList<int> BedUnits, Volume Excavated, string? Reason = null, int? FaultFace = null);

/// <summary>Formula F1 of hydraulic works, the same for the tool and for the command handler (ADR-0020 D2).</summary>
public static class DitchBed
{
    // Widths are in cm, depths in 0.1 mm and lengths in mm: their product over this is in cm3.
    private const long ProductPerCubicCentimetre = 1_000;

    private const int UnitsPerMm = Elevation.UnitsPerMetre / 1_000;

    /// <summary>The elevation of a face is that of the lower of its two cells.</summary>
    public static Elevation GroundOf(Elevation first, Elevation second) => new(Math.Min(first.Units, second.Units));

    /// <param name="chain">The faces of the ditch, from its start.</param>
    /// <param name="faceGrounds">The elevation of each face, in the order of the chain (<see cref="GroundOf"/>).</param>
    /// <param name="type">The type of the ditch.</param>
    /// <param name="slope">Fall of the bed per metre of ditch; never negative.</param>
    /// <param name="pins">Fixed beds; none until they come after the MVP.</param>
    /// <returns>The bed of each face and the earth taken out, or why it cannot be dug.</returns>
    public static DitchBedResult Resolve(
        ChannelChain chain,
        IReadOnlyList<Elevation> faceGrounds,
        DitchType type,
        Ratio slope,
        IReadOnlyList<PinnedBed> pins)
    {
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentNullException.ThrowIfNull(faceGrounds);
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(pins);
        ArgumentOutOfRangeException.ThrowIfNegative(slope.Numerator, nameof(slope));
        if (pins.Count > 0)
        {
            throw new NotSupportedException("Fixed beds are not supported yet.");
        }

        var below = new int[chain.Faces.Count];
        var bed = 0L;
        var product = 0L;
        for (var i = 0; i < below.Length; i++)
        {
            var (ground, lengthMm) = (faceGrounds[i].Units, chain.Faces[i].LengthMm);
            long atDepth = ground - type.DepthUnits;
            bed = i == 0 ? atDepth : Math.Min(bed - DropOf(slope, lengthMm), atDepth);
            var depth = ground - bed;
            if (depth > type.MaxDepthUnits)
            {
                return new DitchBedResult([], default, DitchReasons.TooDeep, i);
            }

            below[i] = (int)depth;
            product += type.WidthCm * depth * lengthMm;
        }

        return new DitchBedResult(below, new Volume(Rounded(product, ProductPerCubicCentimetre)));
    }

    // The slope times the length, rounded once.
    private static long DropOf(Ratio slope, int lengthMm) =>
        Rounded(checked(slope.Numerator * lengthMm * UnitsPerMm), slope.Denominator);

    // Halves up; neither number is ever negative here.
    private static long Rounded(long dividend, long divisor) => checked((2 * dividend) + divisor) / (2 * divisor);
}
