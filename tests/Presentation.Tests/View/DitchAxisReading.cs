using System;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Tests.View;

/// <summary>What the field says at a point between its samples: how far to the drawn edge, and the bed there.</summary>
internal readonly record struct DitchReading(double EdgeMm, double BedUnits);

/// <summary>
/// Reads the field as the shader of the ground does (prototype ancho-minimo-acequia, «A with direction»): every sample
/// is a straight piece of a ditch; the samples of one turn are mixed, and those of different turns are joined.
/// </summary>
internal static class DitchAxisReading
{
    private const double OffsetUnitMm = 0.1;
    private const double HalfWidthUnitMm = 5;
    private const double PastUnitMm = 5;
    private const double PastZeroMm = 605;
    private const double BedUnit = 5;

    public static (double OffsetMm, int Turn, double NormalX, double NormalZ) Way(DitchAxisSample sample)
    {
        var turn = (sample.Way & 16_383) / 4_096.0;
        var x = Math.Abs(turn - 2) - 1;
        var z = turn <= 2 ? 1 - Math.Abs(turn - 1) : Math.Abs(turn - 3) - 1;
        var length = Math.Sqrt((x * x) + (z * z));

        return ((sample.Offset - 32_768) * OffsetUnitMm, sample.Way >> 14, x / length, z / length);
    }

    public static int WidthMm(DitchAxisSample sample) => (sample.Shape & 127) * 10;

    /// <summary>Null where no sample around the point draws a ditch.</summary>
    public static DitchReading? At(DitchAxisTile tile, int sampleMm, double localXMm, double localZMm)
    {
        var (column, row) = (localXMm / sampleMm, localZMm / sampleMm);
        var west = Math.Clamp((int)column, 0, tile.SamplesPerSide - 2);
        var north = Math.Clamp((int)row, 0, tile.SamplesPerSide - 2);
        var (fx, fz) = (column - west, row - north);
        Span<Corner> corners = stackalloc Corner[4];
        for (var i = 0; i < 4; i++)
        {
            var sample = tile.Samples[((north + (i / 2)) * tile.SamplesPerSide) + west + (i % 2)];
            var (offset, turn, nx, nz) = Way(sample);
            var (qx, qz) = ((fx - (i % 2)) * sampleMm, (fz - (i / 2)) * sampleMm);
            var weight = (i % 2 == 0 ? 1 - fx : fx) * (i / 2 == 0 ? 1 - fz : fz);
            var past = ((sample.Shape >> 8) * PastUnitMm) - PastZeroMm + (nz * qx) - (nx * qz);
            corners[i] = new Corner(
                (sample.Shape & 127) * HalfWidthUnitMm, (sample.Shape & 128) != 0, turn, weight + 1e-4,
                offset + (nx * qx) + (nz * qz), nx, nz, past, tile.BaseBedUnits + (sample.Bed * BedUnit));
        }

        DitchReading? best = null;
        for (var first = 0; first < 4; first++)
        {
            if (corners[first].HalfWidthMm > 0 && Mix(corners, first) is { } here && (best is not { } has || here.EdgeMm < has.EdgeMm))
            {
                best = here;
            }
        }

        return best;
    }

    private static DitchReading? Mix(ReadOnlySpan<Corner> corners, int first)
    {
        var (total, offset, past, bed) = (0.0, 0.0, 0.0, 0.0);
        var lead = corners[first];
        for (var i = 0; i < 4; i++)
        {
            var corner = corners[i];
            if (corner.HalfWidthMm <= 0 || corner.Turn != lead.Turn)
            {
                continue;
            }

            if (i < first)
            {
                return null;
            }

            var sameWay = (corner.NormalX * lead.NormalX) + (corner.NormalZ * lead.NormalZ) + 1e-5 < 0 ? -1 : 1;
            total += corner.Weight;
            offset += corner.Weight * sameWay * corner.OffsetMm;
            past += corner.Weight * corner.PastMm;
            bed += corner.Weight * corner.BedUnits;
        }

        (offset, past, bed) = (offset / total, past / total, bed / total);
        var edge = Math.Abs(offset) - lead.HalfWidthMm;
        if (lead.GoesOn && past > 0)
        {
            edge = Math.Sqrt((offset * offset) + (past * past)) - lead.HalfWidthMm;
        }
        else if (!lead.GoesOn)
        {
            edge = Math.Max(edge, past);
        }

        return new DitchReading(edge, bed);
    }

    private readonly record struct Corner(
        double HalfWidthMm, bool GoesOn, int Turn, double Weight, double OffsetMm, double NormalX, double NormalZ,
        double PastMm, double BedUnits);
}
