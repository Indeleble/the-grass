using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

// Where a strip ends: its right and left corners seen from the node it ends at, and how far along it the cut is.
internal readonly record struct StripEnd(Mm2 Right, Mm2 Left, long CutMm)
{
    public static StripEnd? Of(BranchCut? branch) => branch is { } cut
        ? new(cut.Axis.PointAt(cut.Cut, BranchSide.Right), cut.Axis.PointAt(cut.Cut, BranchSide.Left), cut.Cut)
        : null;

    // South is +Z, so the way out of the node is the line from the right corner to the left one turned (-z, x).
    // In exact integers.
    public bool IsPast(Mm2 point) =>
        (((long)point.X - Right.X) * ((long)Right.Z - Left.Z))
        + (((long)point.Z - Right.Z) * ((long)Left.X - Right.X)) > 0;
}

/// <summary>The contour of a strip along part of the axis of a road, between the cuts of its ends.</summary>
internal static class StripRings
{
    // Technical value: the two corners of a cut are each rounded to the millimetre.
    private const int RoundingMm = 1;

    /// <summary>
    /// The ring of a strip if it is simple and anticlockwise, with every vertex past its cuts or else without those
    /// beside a cut whose edge falls behind it; empty when the two cuts meet, with no strip between them; null otherwise.
    /// </summary>
    public static List<Mm2>? Simple(ReadOnlySpan<Mm2> axis, int widthMm, StripEnd? start, StripEnd? end)
    {
        var ring = Of(axis, widthMm, start, end, marginMm: 0);
        if (IsSimple(ring))
        {
            return ring;
        }

        // Looked at only now: cuts a millimetre apart may still leave a thin strip between them, which is drawn.
        if (start is { } first && end is { } last && ring.Count == 4 && Meet(first, last))
        {
            return [];
        }

        // Farther than half a width from a cut an edge of the strip cannot fall behind it.
        ring = Of(axis, widthMm, start, end, marginMm: widthMm / 2.0);

        return IsSimple(ring) ? ring : null;
    }

    /// <summary>The ring of a strip square at both ends: for a single chord, always a rectangle.</summary>
    public static List<Mm2> Square(ReadOnlySpan<Mm2> axis, int widthMm) =>
        Of(axis, widthMm, null, null, marginMm: 0);

    // The cut at the far end sees the road the other way round: its left is this right.
    private static bool Meet(StripEnd first, StripEnd last) =>
        AreTogether(first.Right, last.Left) && AreTogether(first.Left, last.Right);

    private static bool AreTogether(Mm2 one, Mm2 other) =>
        Math.Abs(one.X - other.X) <= RoundingMm && Math.Abs(one.Z - other.Z) <= RoundingMm;

    // The check of a partition lets through a contour that touches itself at one vertex.
    private static bool IsSimple(List<Mm2> ring)
    {
        var vertices = new SharedVertexList();
        var contour = vertices.Contour(ring);

        // The contour has already merged the repeats in a row: any left is where it comes back to touch itself.
        return new HashSet<int>(contour).Count == contour.Length
            && JunctionOverlap.IsPartition(vertices.ToArray(), [contour]);
    }

    // Up the right edge from the start, across the end and back down the left edge. A free end is square.
    private static List<Mm2> Of(
        ReadOnlySpan<Mm2> axis, int widthMm, StripEnd? start, StripEnd? end, double marginMm)
    {
        var half = widthMm / 2.0;

        // The junction at the far end sees the road the other way round: its left is this right.
        var first = start ?? new StripEnd(Beside(axis, 0, -half), Beside(axis, 0, half), 0);
        var last = end ?? new StripEnd(Beside(axis, axis.Length - 1, half), Beside(axis, axis.Length - 1, -half), 0);
        var inner = VerticesBetweenCuts(axis, half, first, last, marginMm);
        var ring = new List<Mm2> { first.Right };
        foreach (var i in inner)
        {
            ring.Add(Beside(axis, i, -half));
        }

        ring.Add(last.Left);
        ring.Add(last.Right);
        for (var k = inner.Count - 1; k >= 0; k--)
        {
            ring.Add(Beside(axis, inner[k], half));
        }

        ring.Add(first.Left);

        return ring;
    }

    // The inner vertices of the axis past the cuts of its ends: a branch in an arc can be cut beyond its first chords,
    // which lie under the platform (story 070). Within the margin of a cut, nor one where the edge of the strip,
    // across the mean of its two chords, falls behind the cut (story 068).
    private static List<int> VerticesBetweenCuts(
        ReadOnlySpan<Mm2> axis, double half, StripEnd start, StripEnd end, double marginMm)
    {
        var lengths = new double[axis.Length];
        for (var i = 1; i < axis.Length; i++)
        {
            lengths[i] = lengths[i - 1] + DetMath.Sqrt(Predicates.Dot(axis[i - 1], axis[i], axis[i]));
        }

        var (first, last) = (start.CutMm, lengths[^1] - end.CutMm);
        var inner = new List<int>();
        for (var i = 1; i < axis.Length - 1; i++)
        {
            if (lengths[i] > first && lengths[i] < last
                && (lengths[i] - first >= marginMm || IsPast(start, axis, i, half))
                && (last - lengths[i] >= marginMm || IsPast(end, axis, i, half)))
            {
                inner.Add(i);
            }
        }

        return inner;
    }

    // Whether both edges of the strip at a vertex are on the side of a cut away from its node.
    private static bool IsPast(StripEnd cut, ReadOnlySpan<Mm2> axis, int vertex, double half) =>
        cut.IsPast(Beside(axis, vertex, -half)) && cut.IsPast(Beside(axis, vertex, half));

    // Half a width to the left of a vertex of the axis (to the right when negative), across the mean of the ways
    // of its two chords, as the strips of a junction are drawn.
    private static Mm2 Beside(ReadOnlySpan<Mm2> axis, int vertex, double toLeft)
    {
        var before = vertex > 0 ? Unit(axis[vertex - 1], axis[vertex]) : Unit(axis[0], axis[1]);
        var after = vertex < axis.Length - 1 ? Unit(axis[vertex], axis[vertex + 1]) : before;
        var (x, z) = (before.X + after.X, before.Z + after.Z);
        var length = DetMath.Sqrt((x * x) + (z * z));
        var at = axis[vertex];

        // South is +Z, so the left of a way (x, z) is (z, -x).
        return new(GeoRound.ToInt32(at.X + (z / length * toLeft)), GeoRound.ToInt32(at.Z - (x / length * toLeft)));
    }

    private static (double X, double Z) Unit(Mm2 from, Mm2 to)
    {
        var (x, z) = ((double)to.X - from.X, (double)to.Z - from.Z);
        var length = DetMath.Sqrt((x * x) + (z * z));

        return (x / length, z / length);
    }
}
