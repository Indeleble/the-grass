using System;
using System.Collections.Generic;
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
                if (IsPair(axis, vertex, chord, widthMm))
                {
                    return (vertex, chord);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The vertex where an axis that comes back beside itself is cut in two, or null if it does not: of those
    /// between each pair <see cref="Find"/> could give, the lowest by (z, x), so that it does not hang on the way
    /// the axis is walked.
    /// </summary>
    public static int? CutVertex(ReadOnlySpan<Mm2> axis, int widthMm)
    {
        int? cut = null;
        for (var vertex = 0; vertex < axis.Length; vertex++)
        {
            for (var chord = 0; chord + 1 < axis.Length; chord++)
            {
                if (IsPair(axis, vertex, chord, widthMm))
                {
                    var between = Between((vertex, chord));
                    cut = cut is { } best && !IsLower(axis[between], axis[best]) ? best : between;
                }
            }
        }

        return cut;
    }

    private static bool IsLower(Mm2 point, Mm2 than) => (point.Z, point.X).CompareTo((than.Z, than.X)) < 0;

    /// <summary>
    /// Every vertex and chord that <see cref="Find"/> finds on the axis or on a run of it, with what it says of them on
    /// each run: a run that starts at the lower of the two or ends at the higher has no chord around it there.
    /// </summary>
    public static List<RunPair> All(ReadOnlySpan<Mm2> axis, int widthMm)
    {
        var pairs = new List<RunPair>();
        for (var vertex = 0; vertex < axis.Length; vertex++)
        {
            for (var chord = 0; chord + 1 < axis.Length; chord++)
            {
                if (chord != vertex - 1 && chord != vertex && IsWithin(axis, vertex, chord, widthMm)
                    && PairOf(axis, vertex, chord, widthMm) is { } pair)
                {
                    pairs.Add(pair);
                }
            }
        }

        return pairs;
    }

    // Only the chords just below the lower and just over the higher of the two are looked at around them.
    private static RunPair? PairOf(ReadOnlySpan<Mm2> axis, int vertex, int chord, int widthMm)
    {
        var (low, high) = (Math.Min(vertex, chord), Math.Max(vertex, chord + 1));
        var pair = new RunPair(
            low,
            high,
            AreApartAndWithin(axis, vertex, chord, widthMm),
            AreApartAndWithin(axis[low..], vertex - low, chord - low, widthMm),
            AreApartAndWithin(axis[..(high + 1)], vertex, chord, widthMm),
            AreApartAndWithin(axis[low..(high + 1)], vertex - low, chord - low, widthMm));

        return pair.Inside || pair.FromLow || pair.ToHigh || pair.Both ? pair : null;
    }

    private static bool IsPair(ReadOnlySpan<Mm2> axis, int vertex, int chord, int widthMm) =>
        chord != vertex - 1 && chord != vertex && AreApartAndWithin(axis, vertex, chord, widthMm);

    private static bool IsWithin(ReadOnlySpan<Mm2> axis, int vertex, int chord, int widthMm)
    {
        var point = axis[vertex];
        var (foot, _) = Foot(point, axis[chord], axis[chord + 1]);

        return Squared(point.X - foot.X, point.Z - foot.Z) <= (double)widthMm * widthMm;
    }

    /// <summary>A vertex strictly between the two of a pair, where a cut leaves them in different parts.</summary>
    public static int Between((int Vertex, int Chord) pair) =>
        pair.Chord > pair.Vertex ? (pair.Vertex + pair.Chord + 1) / 2 : (pair.Chord + 1 + pair.Vertex) / 2;

    // A vertex on the chord is a contact whatever is around it (CA-H082-1): every chord is as close there. One at an
    // end of the chord that is an end of the axis, as the last vertex of a closed axis, or the vertex next to it, as
    // one a chord of a millimetre past a turn, is that end: the axis goes on through it, which is no contact
    // (CA-H082-4). At any other vertex of the axis it is a contact, as an end closed on a vertex of its own (previa
    // r667, m2).
    private static bool AreApartAndWithin(ReadOnlySpan<Mm2> axis, int vertex, int chord, int widthMm)
    {
        var point = axis[vertex];
        var (foot, along) = Foot(point, axis[chord], axis[chord + 1]);
        var squared = Squared(point.X - foot.X, point.Z - foot.Z);
        if (squared > (double)widthMm * widthMm || IsThroughAnEnd(axis, vertex, chord) || IsThroughAnEnd(axis, vertex, chord + 1))
        {
            return false;
        }

        if (squared <= RoundingMm * RoundingMm)
        {
            return true;
        }

        var nearer = DetMath.Sqrt(squared) - RoundingMm;
        var aroundFoot = along <= 0 ? chord - 1 : along >= 1 ? chord + 1 : -1;

        return !IsNearer(axis, aroundFoot, (point.X, point.Z), nearer)
            && !IsNearer(axis, vertex - 1, foot, nearer)
            && !IsNearer(axis, vertex, foot, nearer);
    }

    private static bool IsThroughAnEnd(ReadOnlySpan<Mm2> axis, int vertex, int end) =>
        (end == 0 || end == axis.Length - 1 || Math.Abs(end - vertex) == 1)
        && Squared(axis[vertex].X - axis[end].X, axis[vertex].Z - axis[end].Z) <= RoundingMm * RoundingMm;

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

/// <summary>
/// A vertex and a chord of an axis, from the lower of the two (Low) to the higher end (High), and whether
/// <see cref="AxisSelfOverlap.Find"/> finds them on a run that goes past both, starts at Low, ends at High or both.
/// </summary>
internal readonly record struct RunPair(int Low, int High, bool Inside, bool FromLow, bool ToHigh, bool Both)
{
    /// <summary>Whether Find finds them on the run from one vertex to another of the axis.</summary>
    public bool IsIn(int start, int end) =>
        start <= Low && High <= end
        && (start == Low ? (end == High ? Both : FromLow) : (end == High ? ToHigh : Inside));
}

/// <summary>
/// The axis of a row of pieces joined end to end, scanned once with <see cref="AxisSelfOverlap.All"/>: whether the axis
/// from one piece to another comes back on itself, as <see cref="AxisSelfOverlap.Find"/> says of that run.
/// </summary>
internal sealed class RowScan
{
    // The vertex of the axis where each piece starts, and where the last one ends.
    private readonly int[] _offsets;
    private readonly List<RunPair> _pairs;

    private RowScan(int[] offsets, List<RunPair> pairs) => (_offsets, _pairs) = (offsets, pairs);

    public static RowScan Of(IReadOnlyList<ReadOnlyMemory<Mm2>> pieces, int widthMm)
    {
        var axis = new List<Mm2>(pieces[0].ToArray());
        var offsets = new int[pieces.Count + 1];
        offsets[1] = axis.Count - 1;
        for (var k = 1; k < pieces.Count; k++)
        {
            // A piece of one vertex or none adds nothing past the end of the one before.
            if (pieces[k].Length > 1)
            {
                axis.AddRange(pieces[k].Span[1..].ToArray());
            }

            offsets[k + 1] = axis.Count - 1;
        }

        return new(offsets, AxisSelfOverlap.All(axis.ToArray(), widthMm));
    }

    /// <summary>Whether the axis from the start of one piece to the end of a later one comes back on itself.</summary>
    public bool Overlaps(int from, int to) => _pairs.Exists(pair => pair.IsIn(_offsets[from], _offsets[to + 1]));
}
