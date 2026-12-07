using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>The direction in which a curve has to leave its start.</summary>
public readonly record struct Tangent
{
    private Tangent(double x, double z)
    {
        var length = DetMath.Sqrt((x * x) + (z * z));
        X = x / length;
        Z = z / length;
    }

    internal double X { get; }

    internal double Z { get; }

    /// <summary>The way of the straight line from one point to the other.</summary>
    /// <exception cref="ArgumentException">Both are the same point.</exception>
    public static Tangent Along(Mm2 from, Mm2 to)
    {
        Predicates.RequireDirection(from, to, nameof(to));

        return new((double)to.X - from.X, (double)to.Z - from.Z);
    }

    /// <summary>The way a line or arc is going when it reaches its end.</summary>
    /// <exception cref="ArgumentException">Start and end are the same point.</exception>
    public static Tangent AtEndOf(Mm2 start, Mm2 end, int sagittaMm)
    {
        var chord = Along(start, end);
        if (sagittaMm == 0)
        {
            return chord;
        }

        var dx = (double)end.X - start.X;
        var dz = (double)end.Z - start.Z;
        var length = DetMath.Sqrt((dx * dx) + (dz * dz));
        var fourSagittaSquared = 4.0 * sagittaMm * sagittaMm;

        // The chord turned by half the angle of the arc: its cosine and sine, both times c^2 + 4 f^2.
        var cosine = (length * length) - fourSagittaSquared;
        var sine = -4.0 * sagittaMm * length;

        return new((cosine * chord.X) + (sine * chord.Z), (cosine * chord.Z) - (sine * chord.X));
    }

    // How far a vector goes along the tangent, and how far to its left.
    internal double Ahead(double x, double z) => (x * X) + (z * Z);

    internal double Left(double x, double z) => (x * Z) - (z * X);
}

/// <summary>An arc as asked for, before the grid: how it leaves and the vector from its start to its end.</summary>
internal readonly record struct RequestedArc(Tangent Departure, double X, double Z);

/// <summary>Puts a requested arc on the grid, opening it when it is tighter than the minimum radius.</summary>
internal static class ArcFromTangent
{
    // Technical value: an arc opened to exactly the minimum could round to just under it.
    private const int GridMarginMm = 1;

    /// <summary>
    /// The part that leaves the start and, unless the arc has to be opened, reaches the end asked for. Null
    /// when no arc on the grid meets the minimum radius.
    /// </summary>
    public static FittedPart? Fit(Mm2 start, Mm2 askedEnd, in RequestedArc arc, int minRadiusMm)
    {
        var radius = Radius(arc);
        if (radius >= minRadiusMm && OnGrid(start, askedEnd, arc.Departure, minRadiusMm) is { } asAsked)
        {
            return asAsked;
        }

        // Same turn, larger radius: the chord grows in proportion.
        var scale = Math.Max(1, (minRadiusMm + GridMarginMm) / radius);
        var end = new Mm2(
            GeoRound.ToInt32(start.X + (arc.X * scale)), GeoRound.ToInt32(start.Z + (arc.Z * scale)));

        return OnGrid(start, end, arc.Departure, minRadiusMm) is { } opened
            ? opened with { IsAdjusted = true }
            : null;
    }

    // From the middle of the chord to the middle of the arc, positive to the left of the chord. Arcs of up to
    // half a turn: a chord that the grid leaves just behind gets that of half a turn.
    private static double Sagitta(Tangent departure, double x, double z)
    {
        var left = departure.Left(x, z);
        if (left == 0)
        {
            return 0;
        }

        var chord = DetMath.Sqrt((x * x) + (z * z));

        return -chord * left / (2 * (chord + Math.Max(0, departure.Ahead(x, z))));
    }

    private static double Radius(in RequestedArc arc)
    {
        var left = Math.Abs(arc.Departure.Left(arc.X, arc.Z));

        return left == 0 ? double.PositiveInfinity : ((arc.X * arc.X) + (arc.Z * arc.Z)) / (2 * left);
    }

    private static FittedPart? OnGrid(Mm2 start, Mm2 end, Tangent departure, int minRadiusMm)
    {
        // Towards zero: a flatter arc never has a smaller radius, nor a sagitta over half its chord.
        var exact = Sagitta(departure, (double)end.X - start.X, (double)end.Z - start.Z);
        var sagitta = GeoRound.ToInt32(Math.Truncate(exact));

        // The rounded end can leave a shallow arc just under the minimum: a millimetre flatter settles it.
        if (!ArcRadius.IsAtLeast(start, end, sagitta, minRadiusMm))
        {
            sagitta -= Math.Sign(sagitta);
        }

        if (!ArcRadius.IsAtLeast(start, end, sagitta, minRadiusMm))
        {
            return null;
        }

        // Called for its check alone: the limit of half the chord is written only there.
        _ = ArcSampling.ChordCount(start, end, sagitta);

        return new FittedPart(end, new Primitive(sagitta), false);
    }
}
