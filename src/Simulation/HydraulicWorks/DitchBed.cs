using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>A bed height the player fixes on one face of the chain.</summary>
public readonly record struct PinnedBed(int Face, Elevation Bed);

/// <summary>The bed of a ditch, face by face from its start.</summary>
/// <param name="BedUnits">Bed below the elevation of the row of each face, in units of elevation; negative where the
/// bed is above it, as in a mouth. Empty when refused.</param>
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

    /// <summary>F1 for a ditch without mouths: the depth and the rows are both measured from the elevation of the
    /// faces.</summary>
    public static DitchBedResult Resolve(
        ChannelChain chain,
        IReadOnlyList<Elevation> faceGrounds,
        DitchType type,
        Ratio slope,
        IReadOnlyList<PinnedBed> pins) =>
        Resolve(chain, faceGrounds, faceGrounds, type, slope, pins);

    /// <param name="chain">The faces of the ditch, from its start; without a fault.</param>
    /// <param name="faceGrounds">The ground the ditch runs on at each face, in the order of the chain: the depth and
    /// the earth are measured from it. It is the elevation of the face (<see cref="GroundOf"/>), but in a mouth, where
    /// the ditch opens into a trench or the river, it is that of the cell of the land.</param>
    /// <param name="rowReferences">The elevation of each face (<see cref="GroundOf"/>), which the bed of its row is
    /// below.</param>
    /// <param name="type">The type of the ditch, with the width and depth of this one.</param>
    /// <param name="slope">Fall of the bed per metre of ditch; never negative.</param>
    /// <param name="pins">None, or the intake: the bed of the first face, within the range of its type below the
    /// ground of that face. The rest of fixed beds come after the MVP.</param>
    /// <returns>The bed of each face and the earth taken out, or why it cannot be dug.</returns>
    /// <exception cref="ArgumentException">The chain has a fault, or there is not one elevation per face.</exception>
    public static DitchBedResult Resolve(
        ChannelChain chain,
        IReadOnlyList<Elevation> faceGrounds,
        IReadOnlyList<Elevation> rowReferences,
        DitchType type,
        Ratio slope,
        IReadOnlyList<PinnedBed> pins)
    {
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentNullException.ThrowIfNull(faceGrounds);
        ArgumentNullException.ThrowIfNull(rowReferences);
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(pins);
        ArgumentOutOfRangeException.ThrowIfNegative(slope.Numerator, nameof(slope));
        ThrowIfUnfit(chain, faceGrounds, rowReferences, pins);

        if (pins.Count > 0 && chain.Faces.Count > 0 && !IsIntakeInRange(faceGrounds[0].Units, pins[0].Bed, type))
        {
            return new DitchBedResult([], default, DitchReasons.IntakeOutOfRange, 0);
        }

        var below = new int[chain.Faces.Count];

        // Int128 because a slope may be any ratio: a fall that no elevation can hold must end as too deep.
        var bed = Int128.Zero;
        var product = 0L;
        for (var i = 0; i < below.Length; i++)
        {
            var (ground, lengthMm) = (faceGrounds[i].Units, chain.Faces[i].LengthMm);
            long atDepth = ground - type.DepthUnits;
            // The first face takes the intake if the player fixed one; the rest only fall from there.
            bed = i > 0 ? Int128.Min(bed - DropOf(slope, lengthMm), atDepth) : StartBed(pins, atDepth);

            var depth = ground - bed;
            if (depth > type.MaxDepthUnits)
            {
                return new DitchBedResult([], default, DitchReasons.TooDeep, i);
            }

            below[i] = (int)(rowReferences[i].Units - bed);
            product += (long)type.WidthCm * (int)depth * lengthMm;
        }

        return new DitchBedResult(below, new Volume((long)Exact.Rounded(product, ProductPerCubicCentimetre)));
    }

    private static void ThrowIfUnfit(
        ChannelChain chain,
        IReadOnlyList<Elevation> faceGrounds,
        IReadOnlyList<Elevation> rowReferences,
        IReadOnlyList<PinnedBed> pins)
    {
        if (chain.Fault != ChannelFault.None)
        {
            throw new ArgumentException($"A chain with a fault ({chain.Fault}) is not a ditch.", nameof(chain));
        }

        if (faceGrounds.Count != chain.Faces.Count)
        {
            throw new ArgumentException(
                $"There are {faceGrounds.Count} elevations for {chain.Faces.Count} faces.", nameof(faceGrounds));
        }

        if (rowReferences.Count != chain.Faces.Count)
        {
            throw new ArgumentException(
                $"There are {rowReferences.Count} references for {chain.Faces.Count} faces.", nameof(rowReferences));
        }

        if (pins.Count > 1 || (pins.Count == 1 && pins[0].Face != 0))
        {
            throw new NotSupportedException("Only the bed of the first face can be fixed yet.");
        }
    }

    private static long StartBed(IReadOnlyList<PinnedBed> pins, long atDepth) =>
        pins.Count == 0 ? atDepth : pins[0].Bed.Units;

    private static bool IsIntakeInRange(int ground, Elevation bed, DitchType type)
    {
        var depth = (long)ground - bed.Units;

        return depth >= type.MinIntakeDepthUnits && depth <= type.MaxDepthUnits;
    }

    // The slope times the length, rounded once. Internal so that the preview meets a joint with the fall of F1.
    internal static Int128 DropOf(Ratio slope, int lengthMm) =>
        Exact.Rounded((Int128)slope.Numerator * lengthMm * UnitsPerMm, slope.Denominator);
}
