using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Where the axis of a piece comes back within its width of itself without a node there, so that the two sides of
/// its strip would cross (CA-H065a). The one test the evaluator and the partition share, so that they agree.
/// </summary>
internal static class AxisSelfOverlap
{
    // Technical value: the vertices are rounded to the millimetre, so a neighbouring chord no more than this much
    // closer is as close.
    private const double RoundingMm = 1;

    /// <summary>
    /// The first vertex and chord, not next to each other, within the width apart where each is the closest of the
    /// axis around it to the other; or null. Two places of one arc never are: the next chord is always closer.
    /// </summary>
    public static (int Vertex, int Chord)? Find(ReadOnlySpan<Mm2> axis, int widthMm)
    {
        for (var vertex = 0; vertex < axis.Length; vertex++)
        {
            for (var chord = 0; chord + 1 < axis.Length; chord++)
            {
                if (chord != vertex - 1 && chord != vertex && AreApartAndWithin(axis, vertex, chord, widthMm))
                {
                    return (vertex, chord);
                }
            }
        }

        return null;
    }

    /// <summary>A vertex strictly between the two of a pair, where a cut leaves them in different parts.</summary>
    public static int Between((int Vertex, int Chord) pair) =>
        pair.Chord > pair.Vertex ? (pair.Vertex + pair.Chord + 1) / 2 : (pair.Chord + 1 + pair.Vertex) / 2;

    private static bool AreApartAndWithin(ReadOnlySpan<Mm2> axis, int vertex, int chord, int widthMm)
    {
        var point = axis[vertex];
        var (foot, along) = Foot(point, axis[chord], axis[chord + 1]);
        var squared = Squared(point.X - foot.X, point.Z - foot.Z);
        if (squared > (double)widthMm * widthMm)
        {
            return false;
        }

        var nearer = DetMath.Sqrt(squared) - RoundingMm;
        var aroundFoot = along <= 0 ? chord - 1 : along >= 1 ? chord + 1 : -1;

        return !IsNearer(axis, aroundFoot, (point.X, point.Z), nearer)
            && !IsNearer(axis, vertex - 1, foot, nearer)
            && !IsNearer(axis, vertex, foot, nearer);
    }

    // A chord of the axis, if there is one, comes nearer the point than the distance.
    private static bool IsNearer(ReadOnlySpan<Mm2> axis, int chord, (double X, double Z) point, double distance)
    {
        if (chord < 0 || chord + 1 >= axis.Length)
        {
            return false;
        }

        var (foot, _) = Foot(point, axis[chord], axis[chord + 1]);

        return Squared(point.X - foot.X, point.Z - foot.Z) < distance * distance;
    }

    private static ((double X, double Z) Foot, double Along) Foot(Mm2 point, Mm2 from, Mm2 to) =>
        Foot(((double)point.X, (double)point.Z), from, to);

    private static ((double X, double Z) Foot, double Along) Foot((double X, double Z) point, Mm2 from, Mm2 to)
    {
        var (x, z) = ((double)to.X - from.X, (double)to.Z - from.Z);
        var length = Squared(x, z);
        var along = length == 0 ? 0 : Math.Clamp((((point.X - from.X) * x) + ((point.Z - from.Z) * z)) / length, 0, 1);

        return ((from.X + (along * x), from.Z + (along * z)), along);
    }

    private static double Squared(double x, double z) => (x * x) + (z * z);
}
