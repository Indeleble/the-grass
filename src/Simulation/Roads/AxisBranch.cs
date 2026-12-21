using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The branch a road gives a junction at the first vertex of its axis: the longest line or arc from there that its
/// vertices keep to, so that it leaves along its tangent however short its first chord is (TD-478, story 070).
/// It is read off the sampled axis, stopped at the points of its stroke, so that a road of the plan and one of the
/// network are read alike. Public so that the announcement before the click reads a branch as the evaluator does
/// (story 044). Pure.
/// </summary>
public static class AxisBranch
{
    // Technical value: every vertex of a sampled arc is rounded to the millimetre, and so is the sagitta read off
    // three of them; a vertex further than this from the arc is not one of its own.
    private const double RoundingMm = 3;

    /// <summary>The branch of an axis that starts at the node, of at least two vertices.</summary>
    /// <param name="strokePoints">Where two lines or arcs of its stroke meet: the branch ends at the first one.</param>
    public static JunctionBranch Of(long segmentId, ReadOnlySpan<Mm2> axis, int widthMm, IReadOnlySet<Mm2> strokePoints)
    {
        var branch = new JunctionBranch(segmentId, axis[1], widthMm);
        for (var end = 2; end < axis.Length && !strokePoints.Contains(axis[end - 1]); end++)
        {
            if (ArcThrough(axis[..(end + 1)]) is not { } sagitta)
            {
                break;
            }

            branch = new(segmentId, axis[end], widthMm, sagitta);
        }

        return branch;
    }

    /// <summary>
    /// The points of a stroke that a branch does not run past: where an arc meets a line or another arc, and where
    /// two lines bend. A road of the network split off an arc keeps its chords as lines (TD-495), which do not bend
    /// there, so its branch is read as the arc of the plan it was.
    /// </summary>
    public static IReadOnlySet<Mm2> StopsOf(Stroke stroke)
    {
        var points = stroke.Points;
        var primitives = stroke.Primitives;

        // Only looked up, never walked.
        var stops = new HashSet<Mm2>();
        for (var i = 1; i < points.Length - 1; i++)
        {
            if (primitives[i - 1].SagittaMm != 0 || primitives[i].SagittaMm != 0
                || PiecePartition.Turns(points[i - 1].Position, points[i].Position, points[i + 1].Position))
            {
                stops.Add(points[i].Position);
            }
        }

        return stops;
    }

    // The sagitta of the arc from the first vertex to the last that the others keep to, in order; null if none.
    // The node may be where two chords cut, as much as a chord strays from its arc, so the arc is fitted from the
    // next vertex on when there is one past the middle, and the node is held to the arc only that loosely.
    private static int? ArcThrough(ReadOnlySpan<Mm2> vertices)
    {
        var (middle, end) = (vertices[vertices.Length / 2], vertices[^1]);
        var fitFrom = vertices.Length > 3 ? 1 : 0;
        if (SagittaThrough(vertices[fitFrom], middle, end) is not { } fitted)
        {
            return null;
        }

        var arc = Arc.Of(vertices[fitFrom], end, fitted);
        var along = double.NegativeInfinity;
        for (var i = 0; i < vertices.Length - 1; i++)
        {
            var next = arc.Along(vertices[i]);
            var toleranceMm = i == 0 ? ArcSampling.ToleranceMm : RoundingMm;
            if (next <= along || !arc.Holds(vertices[i], toleranceMm))
            {
                return null;
            }

            along = next;
        }

        return fitFrom == 0 ? fitted : SagittaThrough(vertices[0], middle, end);
    }

    // The signed sagitta of the arc through three points, no more than a half circle; null if it would be more.
    private static int? SagittaThrough(Mm2 start, Mm2 middle, Mm2 end)
    {
        var (toMiddleX, toMiddleZ) = ((double)middle.X - start.X, (double)middle.Z - start.Z);
        var (toEndX, toEndZ) = ((double)end.X - start.X, (double)end.Z - start.Z);
        var cross = (toEndX * toMiddleZ) - (toEndZ * toMiddleX);
        if (cross == 0)
        {
            return 0;
        }

        // The arc through the middle is the lesser one when the angle there is obtuse.
        var (backX, backZ) = ((double)start.X - middle.X, (double)start.Z - middle.Z);
        var (onX, onZ) = ((double)end.X - middle.X, (double)end.Z - middle.Z);
        if ((backX * onX) + (backZ * onZ) >= 0)
        {
            return null;
        }

        var chord = DetMath.Sqrt((toEndX * toEndX) + (toEndZ * toEndZ));
        var radius = DetMath.Sqrt((toMiddleX * toMiddleX) + (toMiddleZ * toMiddleZ))
            * DetMath.Sqrt((onX * onX) + (onZ * onZ)) * chord / (2 * Math.Abs(cross));
        var size = Math.Min(radius - DetMath.Sqrt((radius * radius) - (chord * chord / 4)), Math.Floor(chord / 2));

        // South is +Z, so a middle to the left of the way from start to end has a negative cross product.
        return GeoRound.ToInt32(cross < 0 ? size : -size);
    }

    // An arc of a given sagitta, or the line when it is zero, with how far along it and how far off it a point is.
    private readonly record struct Arc(
        Mm2 Start, double WayX, double WayZ, double CentreX, double CentreZ, double Radius)
    {
        public static Arc Of(Mm2 start, Mm2 end, int sagitta)
        {
            var (x, z) = ((double)end.X - start.X, (double)end.Z - start.Z);
            var chord = DetMath.Sqrt((x * x) + (z * z));
            var (wayX, wayZ) = (x / chord, z / chord);
            if (sagitta == 0)
            {
                return new(start, wayX, wayZ, 0, 0, 0);
            }

            // The centre is on the side away from the bulge, which is to the left, (z, -x), when the sagitta is
            // positive.
            var radius = ((chord * chord / 4) + ((double)sagitta * sagitta)) / (2 * Math.Abs(sagitta));
            var fromMiddle = sagitta - (Math.Sign(sagitta) * radius);
            var (middleX, middleZ) = (start.X + (x / 2), start.Z + (z / 2));

            return new(start, wayX, wayZ, middleX + (wayZ * fromMiddle), middleZ - (wayX * fromMiddle), radius);
        }

        public double Along(Mm2 point) => (((double)point.X - Start.X) * WayX) + (((double)point.Z - Start.Z) * WayZ);

        public bool Holds(Mm2 point, double toleranceMm)
        {
            if (Radius == 0)
            {
                var off = (((double)point.Z - Start.Z) * WayX) - (((double)point.X - Start.X) * WayZ);

                return Math.Abs(off) <= toleranceMm;
            }

            var (x, z) = (point.X - CentreX, point.Z - CentreZ);

            return Math.Abs(DetMath.Sqrt((x * x) + (z * z)) - Radius) <= toleranceMm;
        }
    }
}
