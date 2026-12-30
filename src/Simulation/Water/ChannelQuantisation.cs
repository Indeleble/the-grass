using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The channel of a face as both solvers receive it (ADR-0020 D3): the row of the grid with its length in cm.
/// </summary>
/// <param name="WidthCm">Width of its ditch; the opening does not change it.</param>
/// <param name="BedUnits">Bed below the elevation of the face, in units of <see cref="Elevation"/>.</param>
/// <param name="LengthCm">Its share of the length of the stroke, or the minimum of data/ if that is longer.</param>
/// <param name="OpeningPermille">How open it is, in thousandths; 0 is shut.</param>
/// <param name="IsConduit">One of the two faces of a conduit under a wall.</param>
/// <param name="IsOpenEnd">Not a canal of the grid: the open side of the end or of a corner of a ditch, towards
/// lower ground (obras hidráulicas 046).</param>
public readonly record struct ChannelFace(
    ushort WidthCm, int BedUnits, ushort LengthCm, ushort OpeningPermille, bool IsConduit,
    bool IsOpenEnd = false);

/// <summary>The new channel of a face, or the removal of its row when <see cref="Channel"/> is null (ADR-0020 D1).
/// </summary>
public readonly record struct ChannelEdit(FaceIndex Face, ChannelFace? Channel)
{
    public static ChannelEdit Removal(FaceIndex face) => new(face, null);
}

/// <summary>The one quantisation of the channels for the twin and the GPU (ADR-0020 D3).</summary>
public static class ChannelQuantisation
{
    // Unit conversions, not design values.
    private const int MmPerCm = 10;
    private const int CmPerMetre = 100;

    /// <summary>The shortest length in mm that does not round to 0 cm.</summary>
    public const int MinLengthMm = MmPerCm / 2;

    /// <summary>The channel of <paramref name="row"/> for the water, a face shorter than
    /// <paramref name="minLengthCm"/> taking that length (ADR-0020, note of 2026-12-29).</summary>
    /// <exception cref="ArgumentOutOfRangeException">A length that rounds to 0 cm.</exception>
    public static ChannelFace Of(in FaceChannelRow row, int minLengthCm) =>
        new(
            row.WidthCm,
            row.BedUnits,
            (ushort)Math.Max(LengthCm(row.LengthMm), minLengthCm),
            row.OpeningPermille,
            row.IsConduit);

    /// <summary>The shortest length a face has for the water, to the nearest cm, halves up.</summary>
    public static int MinLengthCm(Ratio metres) =>
        (int)new Ratio(checked((2 * CmPerMetre * metres.Numerator) + metres.Denominator), checked(2 * metres.Denominator))
            .FloorOf(1);

    /// <summary>To the nearest cm, halves up: at most 0.5 cm away.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A length that rounds to 0 cm: the flow of the face would
    /// divide by it.</exception>
    public static ushort LengthCm(ushort lengthMm)
    {
        var lengthCm = (lengthMm + (MmPerCm / 2)) / MmPerCm;

        return lengthCm > 0
            ? (ushort)lengthCm
            : throw new ArgumentOutOfRangeException(
                nameof(lengthMm), lengthMm, "A channel face shorter than half a cm has no length for the water.");
    }
}
