using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The straight stretch from one vertex of a simplified stroke to the next.</summary>
internal readonly record struct Leg(long X, long Z)
{
    public Int128 LengthSquared => ((Int128)X * X) + ((Int128)Z * Z);

    public static Leg Between(Mm2 from, Mm2 to) => new((long)to.X - from.X, (long)to.Z - from.Z);

    public long Length() => (long)Exact.Root((UInt128)LengthSquared);

    /// <summary>The point at that distance from the origin along the leg, on the grid.</summary>
    public Mm2 Along(Mm2 origin, long distance)
    {
        var length = Length();

        return new(
            Exact.ToGrid(origin.X + Exact.Rounded((Int128)X * distance, length)),
            Exact.ToGrid(origin.Z + Exact.Rounded((Int128)Z * distance, length)));
    }
}

/// <summary>Arcs that keep the direction of what they join, with the tangent of ADR-0016 D3.</summary>
internal static class Biarc
{
    // Technical value: the fraction of a millimetre of the unit vectors; the root stays under 2^100.
    private const long UnitLength = 1L << 20;

    // Technical value: how far from its ideal place the middle of a biarc is looked for.
    private const int SearchRingsMm = 3;

    private static readonly Mm2 Origin = new(0, 0);

    /// <summary>A tangent with the given components, however long.</summary>
    public static Tangent Heading(Int128 x, Int128 z)
    {
        while (Int128.Max(Int128.Abs(x), Int128.Abs(z)) > int.MaxValue)
        {
            x /= 2;
            z /= 2;
        }

        return Tangent.Along(Origin, new Mm2((int)x, (int)z));
    }

    /// <summary>
    /// The arc that leaves the start along the tangent and ends at the end, with its sagitta to the nearest
    /// millimetre. Null when it would be half a turn or more, or tighter than the minimum radius.
    /// </summary>
    public static FittedPart? Arc(Mm2 start, Mm2 end, Tangent departure, int minRadiusMm)
    {
        if (departure.Ahead(SubMmVector.Between(start, end)) <= 0)
        {
            return null;
        }

        // At twice the size the sagitta comes in half millimetres, which round to the nearest one.
        var leg = Leg.Between(start, end);
        var doubled = new Mm2(Exact.ToGrid(2 * leg.X), Exact.ToGrid(2 * leg.Z));
        var request = new RequestedArc(departure, SubMmVector.Between(Origin, doubled));
        if (ArcFromTangent.Fit(Origin, doubled, request, 0) is not { } twice)
        {
            return null;
        }

        var halves = twice.Primitive.SagittaMm;
        var sagitta = (halves + Math.Sign(halves)) / 2;

        // Almost at half a turn, rounding up can pass half the chord.
        if (4 * (Int128)sagitta * sagitta > leg.LengthSquared)
        {
            sagitta -= Math.Sign(sagitta);
        }

        return ArcRadius.IsAtLeast(start, end, sagitta, minRadiusMm)
            ? new FittedPart(end, new Primitive(sagitta), false)
            : null;
    }

    /// <summary>
    /// Whether the part, arriving at its end, is within half a millimetre of sagitta of the tangent wanted
    /// there. Two such halves make the millimetre a joint is allowed.
    /// </summary>
    public static bool ArrivesAlong(Mm2 start, in FittedPart part, Tangent wanted)
    {
        var arrival = Tangent.AtEndOf(start, part.End, part.Primitive.SagittaMm);
        var direction = ComponentsOf(wanted);
        var ahead = arrival.Ahead(direction);

        // The turn times the chord over four is the sagitta it amounts to.
        return ahead > 0 && Int128.Abs(arrival.Left(direction)) * Leg.Between(start, part.End).Length() <= 2 * ahead;
    }

    /// <summary>The same direction the other way round.</summary>
    public static Tangent Reversed(Tangent tangent)
    {
        var direction = ComponentsOf(tangent);

        return Heading(-direction.X, -direction.Z);
    }

    /// <summary>
    /// Two tangent arcs from the start, leaving along one tangent, to the end, arriving along the other, with
    /// control legs of equal length. False when they cannot be built.
    /// </summary>
    public static bool TryJoin(
        (Mm2 Point, Tangent Tangent) from, (Mm2 Point, Tangent Tangent) to, int minRadiusMm, out CurveFit fit)
    {
        fit = CurveFit.NoSolution;
        if (Middle(from, to) is not { } ideal)
        {
            return false;
        }

        // Rounding turns the arrival: of the grid points around the ideal one, the nearest that arrives well.
        for (var ring = 0; ring <= SearchRingsMm; ring++)
        {
            for (var x = -ring; x <= ring; x++)
            {
                for (var z = -ring; z <= ring; z++)
                {
                    if (Math.Max(Math.Abs(x), Math.Abs(z)) == ring
                        && TryJoinAt(from, to, new Mm2(ideal.X + x, ideal.Z + z), minRadiusMm, out fit))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool TryJoinAt(
        (Mm2 Point, Tangent Tangent) from,
        (Mm2 Point, Tangent Tangent) to,
        Mm2 middle,
        int minRadiusMm,
        out CurveFit fit)
    {
        fit = CurveFit.NoSolution;
        var departure = from.Tangent;
        var start = from.Point;
        if (middle != from.Point && middle != to.Point)
        {
            if (Arc(start, middle, departure, minRadiusMm) is not { } first)
            {
                return false;
            }

            // The second leaves as the first arrives on the grid, so that rounding the middle leaves no kink.
            fit = fit.Followed(first);
            departure = Tangent.AtEndOf(start, middle, first.Primitive.SagittaMm);
            start = middle;
        }

        if (Arc(start, to.Point, departure, minRadiusMm) is not { } second
            || !ArrivesAlong(start, second, to.Tangent))
        {
            return false;
        }

        fit = fit.Followed(second);

        return true;
    }

    // Where the arcs meet: halfway between the control points, which lie at the same distance d from each end
    // and 2 d from each other.
    private static Mm2? Middle((Mm2 Point, Tangent Tangent) from, (Mm2 Point, Tangent Tangent) to)
    {
        var chord = Leg.Between(from.Point, to.Point);
        var first = UnitOf(from.Tangent);
        var last = UnitOf(to.Tangent);
        var sum = ((Int128)chord.X * (first.X + last.X)) + ((Int128)chord.Z * (first.Z + last.Z));
        var difference = new Leg(first.X - last.X, first.Z - last.Z).LengthSquared;
        var root = Exact.Root((UInt128)((sum * sum) + (difference * chord.LengthSquared)));

        // d = chord^2 / (sum + root): the form of the root that still holds when both tangents are the same.
        var divisor = sum + root;
        if (divisor <= 0)
        {
            return null;
        }

        var reach = chord.LengthSquared * UnitLength * SubMmVector.Unit / divisor;
        var scale = (Int128)UnitLength;
        var x = (chord.X * SubMmVector.Unit) + ((first.X - last.X) * reach / scale);
        var z = (chord.Z * SubMmVector.Unit) + ((first.Z - last.Z) * reach / scale);

        return new Mm2(
            Exact.ToGrid(from.Point.X + Exact.Rounded(x, 2 * SubMmVector.Unit)),
            Exact.ToGrid(from.Point.Z + Exact.Rounded(z, 2 * SubMmVector.Unit)));
    }

    private static (long X, long Z) UnitOf(Tangent tangent)
    {
        var length = tangent.Length();
        var direction = ComponentsOf(tangent);

        return (
            (long)Exact.Rounded((Int128)direction.X * UnitLength, length),
            (long)Exact.Rounded((Int128)direction.Z * UnitLength, length));
    }

    // How far the tangent goes along each axis: its components.
    private static SubMmVector ComponentsOf(Tangent tangent) =>
        new((long)tangent.Ahead(new SubMmVector(1, 0)), (long)tangent.Ahead(new SubMmVector(0, 1)));
}
