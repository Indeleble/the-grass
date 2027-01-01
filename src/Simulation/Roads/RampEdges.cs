using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The lines beside the axis of a piece of a plan section: the way they run at both ends of each chord, which turns
/// evenly along it (as the edges of a junction do), and how much shorter than the chord they are. Where the stroke is
/// a line the way is that of the chord, whatever an arc does past its end; two lines that meet share their mitre. Pure.
/// </summary>
internal sealed class RampEdges
{
    // Technical value: how far from a line of a stroke a vertex of its axis may be, both rounded to the millimetre.
    private const double OnLineMm = 2;

    private readonly Mm2[] _axis;
    private readonly ((double X, double Z) From, (double X, double Z) To)[] _ways;

    public RampEdges(ReadOnlySpan<Mm2> axis, Stroke stroke)
    {
        _axis = axis.ToArray();
        var ways = new (double X, double Z)[Math.Max(_axis.Length - 1, 0)];
        var lines = new bool[ways.Length];
        for (var chord = 0; chord < ways.Length; chord++)
        {
            ways[chord] = Unit((double)_axis[chord + 1].X - _axis[chord].X, (double)_axis[chord + 1].Z - _axis[chord].Z);
            lines[chord] = IsOnALine(stroke, _axis[chord], _axis[chord + 1]);
        }

        _ways = new ((double, double), (double, double))[ways.Length];
        for (var chord = 0; chord < ways.Length; chord++)
        {
            _ways[chord] = EndsOf(ways, lines, chord);
        }
    }

    /// <summary>The point beside one of a chord, at that fraction of it, square to the way the line runs there.</summary>
    public Mm2 Beside(Mm2 point, int chord, double fraction, int offsetMm)
    {
        var (from, to) = _ways[chord];
        var way = Unit(from.X + ((to.X - from.X) * fraction), from.Z + ((to.Z - from.Z) * fraction));

        return new(
            GeoRound.ToInt32(point.X - (way.Z * offsetMm)), GeoRound.ToInt32(point.Z + (way.X * offsetMm)));
    }

    /// <summary>
    /// How much shorter than its chord the line at that offset is, in the units of the offset: nothing or less on the
    /// outside of a curve.
    /// </summary>
    public double ShorteningOf(int chord, int offsetMm)
    {
        var way = Unit(
            (double)_axis[chord + 1].X - _axis[chord].X, (double)_axis[chord + 1].Z - _axis[chord].Z);
        var (from, to) = _ways[chord];

        return offsetMm * (TangentOfTurn(from, way) + TangentOfTurn(way, to));
    }

    // The tangent of the turn from one way to another, positive towards the side of the positive offsets. A turn of
    // a right angle or more leaves no line beside the chord: all of it is taken.
    private static double TangentOfTurn((double X, double Z) from, (double X, double Z) to)
    {
        var cross = (from.X * to.Z) - (from.Z * to.X);
        var dot = (from.X * to.X) + (from.Z * to.Z);

        return dot > 0 ? cross / dot : Math.Sign(cross) * (double)int.MaxValue;
    }

    private static ((double, double) From, (double, double) To) EndsOf(
        (double X, double Z)[] ways, bool[] lines, int chord)
    {
        var from = chord > 0 ? JointWay(ways, lines, chord, chord - 1) : ways[chord];
        var to = chord < ways.Length - 1 ? JointWay(ways, lines, chord, chord + 1) : ways[chord];

        // An end of the axis turns as the other end of its chord does, if it is one of an arc: the arc may go on.
        if (!lines[chord])
        {
            from = chord == 0 ? Mirrored(to, ways[chord]) : from;
            to = chord == ways.Length - 1 ? Mirrored(from, ways[chord]) : to;
        }

        return (from, to);
    }

    // Two chords of a kind share the mean of their ways; a line and an arc leave the joint along the line.
    private static (double X, double Z) JointWay((double X, double Z)[] ways, bool[] lines, int chord, int next)
    {
        if (lines[chord] != lines[next])
        {
            return lines[chord] ? ways[chord] : ways[next];
        }

        var (x, z) = (ways[chord].X + ways[next].X, ways[chord].Z + ways[next].Z);

        return x == 0 && z == 0 ? ways[chord] : Unit(x, z);
    }

    private static (double X, double Z) Mirrored((double X, double Z) way, (double X, double Z) across)
    {
        var twice = 2 * ((way.X * across.X) + (way.Z * across.Z));

        return ((twice * across.X) - way.X, (twice * across.Z) - way.Z);
    }

    private static (double X, double Z) Unit(double x, double z)
    {
        var length = DetMath.Sqrt((x * x) + (z * z));

        return length == 0 ? (0, 0) : (x / length, z / length);
    }

    private static bool IsOnALine(Stroke stroke, Mm2 from, Mm2 to)
    {
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var (start, end) = (stroke.Points[i].Position, stroke.Points[i + 1].Position);
            if (stroke.Primitives[i].SagittaMm == 0 && IsNear(start, end, from) && IsNear(start, end, to))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNear(Mm2 start, Mm2 end, Mm2 point)
    {
        var (x, z) = ((double)end.X - start.X, (double)end.Z - start.Z);
        var (px, pz) = ((double)point.X - start.X, (double)point.Z - start.Z);
        var squared = (x * x) + (z * z);
        var along = squared == 0 ? 0 : Math.Clamp(((px * x) + (pz * z)) / squared, 0, 1);
        var (dx, dz) = (px - (x * along), pz - (z * along));

        return (dx * dx) + (dz * dz) <= OnLineMm * OnLineMm;
    }
}
