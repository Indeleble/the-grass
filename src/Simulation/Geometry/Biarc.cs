using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The straight stretch from one vertex of a simplified stroke to the next.</summary>
internal readonly record struct Leg(long X, long Z)
{
    public Int128 LengthSquared => ((Int128)X * X) + ((Int128)Z * Z);

    public static Leg Between(Mm2 from, Mm2 to) => new((long)to.X - from.X, (long)to.Z - from.Z);

    public long Length() => (long)Exact.Root((UInt128)LengthSquared);

    public Tangent Heading() => Biarc.Heading(X, Z);

    /// <summary>The point at that distance from the origin along the leg, on the grid.</summary>
    public Mm2 Along(Mm2 origin, long distance)
    {
        var length = Length();

        return new(
            Exact.ToGrid(origin.X + Exact.Rounded((Int128)X * distance, length)),
            Exact.ToGrid(origin.Z + Exact.Rounded((Int128)Z * distance, length)));
    }
}

/// <summary>How far an arc that rounds a turn reaches along each leg: its radius times the tangent of half the turn.</summary>
/// <remarks>As a fraction, across / (lengths + along), so that whoever compares it stays in integers.</remarks>
internal readonly record struct TurnReach(Int128 Across, Int128 Divisor)
{
    /// <summary>Of the turn from one leg to the next. The divisor is zero when it goes straight back.</summary>
    public static TurnReach Between(Leg arriving, Leg leaving)
    {
        var across = Int128.Abs(((Int128)arriving.X * leaving.Z) - ((Int128)arriving.Z * leaving.X));
        var along = ((Int128)arriving.X * leaving.X) + ((Int128)arriving.Z * leaving.Z);

        return new(across, Exact.Root((UInt128)(arriving.LengthSquared * leaving.LengthSquared)) + along);
    }

    // Rounding the root down makes it zero for the sharpest turns between legs of a millimetre or two.
    private Int128 LeastDivisor => Int128.Max(1, Divisor);

    /// <summary>How far the arc of that radius reaches, rounded up.</summary>
    public Int128 Of(long radiusMm) => ((radiusMm * Across) + LeastDivisor - 1) / LeastDivisor;

    /// <summary>
    /// How much of a leg between this turn and another is of this one when the arcs of both take all of it with the same
    /// radius: at least a millimetre for each.
    /// </summary>
    /// <remarks>The products stay under 2^127 for legs of up to 30 km, far over the side of a map.</remarks>
    public long ShareOf(long lengthMm, TurnReach other)
    {
        var (mine, theirs) = (Across * other.LeastDivisor, other.Across * LeastDivisor);

        return Math.Clamp((long)Exact.Rounded(lengthMm * mine, mine + theirs), 1, Math.Max(1, lengthMm - 1));
    }
}

/// <summary>The arc that rounds a kink, from a point of one leg to a point of the next.</summary>
/// <param name="Reach">How far from the kink it starts and ends, along each leg.</param>
internal readonly record struct Fillet(long Reach, Mm2 Start, FittedPart Arc)
{
    // Technical values: the arc aims just over the minimum radius, and grows by one part in 512 while
    // rounding to the grid leaves it under, or turned away from a leg.
    private const int GridMarginMm = 1;
    private const int GrowthShift = 9;

    /// <summary>Technical value: under this reach, in millimetres, rounding to the grid turns the ends of an arc as much as
    /// the arc does, and none is made.</summary>
    public const int LeastReachMm = 10;

    /// <summary>The arc of the minimum radius that rounds the kink, or null when the legs are too short.</summary>
    public static Fillet? Round(Mm2 before, Mm2 kink, Mm2 after, int minRadiusMm)
    {
        var (arriving, leaving) = (Leg.Between(before, kink), Leg.Between(kink, after));
        var turn = TurnReach.Between(arriving, leaving);
        var room = Math.Min(arriving.Length(), leaving.Length());
        var (departure, arrival) = (arriving.Heading(), leaving.Heading());
        for (long radius = minRadiusMm + GridMarginMm; turn.Divisor > 0; radius += Math.Max(1, radius >> GrowthShift))
        {
            var reach = turn.Of(radius);
            if (reach > room || reach == 0)
            {
                break;
            }

            var start = arriving.Along(kink, -(long)reach);
            var end = leaving.Along(kink, (long)reach);
            if (Biarc.Arc(start, end, departure, minRadiusMm) is { } arc
                && Biarc.ArrivesAlong(start, arc, arrival)
                && Biarc.ArrivesAlong(end, Biarc.Backwards(start, arc), Biarc.Reversed(departure)))
            {
                return new Fillet((long)reach, start, arc with { IsAdjusted = true });
            }
        }

        return null;
    }

    /// <summary>
    /// The arc that rounds the kink from that far along each leg, however tight, or null when none comes out in
    /// millimetres.
    /// </summary>
    /// <remarks>Where it starts is measured from the start of its leg, as the arc of the kink before measures where it ends:
    /// two that share a leg whole meet at the very same point.</remarks>
    public static Fillet? Within(StraightCorner corner, long reach)
    {
        var (arriving, leaving) = (Leg.Between(corner.Before, corner.At), Leg.Between(corner.At, corner.After));
        var start = arriving.Along(corner.Before, arriving.Length() - reach);
        var end = leaving.Along(corner.At, reach);

        return reach >= LeastReachMm && Biarc.Arc(start, end, arriving.Heading(), minRadiusMm: 0) is { } arc
            && arc.Primitive.SagittaMm != 0
                ? new Fillet(reach, start, arc with { IsAdjusted = true })
                : null;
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

    /// <summary>The same direction the other way round.</summary>
    public static Tangent Reversed(Tangent tangent)
    {
        var direction = ComponentsOf(tangent);

        return Heading(-direction.X, -direction.Z);
    }

    /// <summary>The same arc walked from its end to its start.</summary>
    public static FittedPart Backwards(Mm2 start, in FittedPart part) =>
        new(start, new Primitive(-part.Primitive.SagittaMm), part.IsAdjusted);

    /// <summary>
    /// Whether two arcs that meet are one cut in halves by a node, as <see cref="ArcSampling.Halve"/> cuts it; null, or the
    /// sagitta of the whole arc.
    /// </summary>
    public static int? WholeOf(Mm2 start, in FittedPart first, in FittedPart second)
    {
        if (Math.Sign(first.Primitive.SagittaMm) != Math.Sign(second.Primitive.SagittaMm))
        {
            return null;
        }

        // The middle of the arc is a sagitta away from that of its chord, but for the rounding of both to the grid.
        var middle = first.End;
        var toItsStart = Leg.Between(start, middle);
        var toItsEnd = Leg.Between(middle, second.End);
        var twice = new Leg(toItsStart.X - toItsEnd.X, toItsStart.Z - toItsEnd.Z).Length();
        for (var size = Math.Max(1, (twice / 2) - 1); size <= (twice / 2) + 2; size++)
        {
            var whole = Exact.ToGrid(Math.Sign(first.Primitive.SagittaMm) * size);
            if (ArcSampling.FitsItsChord(start, second.End, whole)
                && ArcSampling.Halve(start, second.End, whole, minRadiusMm: 0) == new ArcHalves(middle, first.Primitive, second.Primitive))
            {
                return whole;
            }
        }

        return null;
    }

    /// <summary>
    /// The arc that leaves the start along the tangent and ends at the end, with its sagitta to the nearest
    /// millimetre. Null when it would be over half a turn, or tighter than the minimum radius.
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

    /// <summary>Whether the first tangent turns further away from the line than the second.</summary>
    public static bool BendsMore(Tangent first, Tangent second, Leg line)
    {
        var along = new SubMmVector(line.X, line.Z);

        // The tangents of both angles, cross-multiplied.
        return UInt256.Product(Absolute(second.Left(along)), Absolute(first.Ahead(along)))
            .IsLessThan(UInt256.Product(Absolute(first.Left(along)), Absolute(second.Ahead(along))));
    }

    /// <summary>
    /// Two tangent arcs from the start, leaving along one tangent, to the end, arriving along the other, with
    /// control legs of equal length. No solution when they cannot be built.
    /// </summary>
    public static CurveFit Join(
        (Mm2 Point, Tangent Tangent) from, (Mm2 Point, Tangent Tangent) to, int minRadiusMm)
    {
        if (Middle(from, to) is not { } ideal || !Through(from, to.Point, ideal, minRadiusMm).HasSolution)
        {
            return CurveFit.NoSolution;
        }

        // Rounding turns the arrival: of the grid points around the ideal one, the nearest that arrives well.
        for (var ring = 0; ring <= SearchRingsMm; ring++)
        {
            for (var x = -ring; x <= ring; x++)
            {
                for (var z = -ring; z <= ring; z++)
                {
                    if (Math.Max(Math.Abs(x), Math.Abs(z)) != ring)
                    {
                        continue;
                    }

                    var middle = new Mm2(ideal.X + x, ideal.Z + z);
                    var fit = Through(from, to.Point, middle, minRadiusMm);
                    if (fit.HasSolution
                        && ArrivesAlong(fit.Count == 1 ? from.Point : fit[0].End, fit[fit.Count - 1], to.Tangent))
                    {
                        return fit;
                    }
                }
            }
        }

        return CurveFit.NoSolution;
    }

    // The two arcs that meet at the middle. The second leaves as the first arrives on the grid, so that
    // rounding the middle leaves no kink there.
    private static CurveFit Through((Mm2 Point, Tangent Tangent) from, Mm2 end, Mm2 middle, int minRadiusMm)
    {
        var fit = CurveFit.NoSolution;
        var (start, departure) = from;
        if (middle != start && middle != end)
        {
            if (Arc(start, middle, departure, minRadiusMm) is not { } first)
            {
                return CurveFit.NoSolution;
            }

            fit = fit.Followed(first);
            departure = Tangent.AtEndOf(start, middle, first.Primitive.SagittaMm);
            start = middle;
        }

        return Arc(start, end, departure, minRadiusMm) is { } second ? fit.Followed(second) : CurveFit.NoSolution;
    }

    // Halfway between the control points, which lie at the same distance d from each end and 2 d from each
    // other.
    private static Mm2? Middle((Mm2 Point, Tangent Tangent) from, (Mm2 Point, Tangent Tangent) to)
    {
        var chord = Leg.Between(from.Point, to.Point);
        var first = UnitOf(from.Tangent);
        var last = UnitOf(to.Tangent);
        var sum = ((Int128)chord.X * (first.X + last.X)) + ((Int128)chord.Z * (first.Z + last.Z));
        var difference = new Leg(first.X - last.X, first.Z - last.Z);
        var root = Exact.Root((UInt128)((sum * sum) + (difference.LengthSquared * chord.LengthSquared)));

        // d = chord^2 / (sum + root): the form of the root that still holds when both tangents are the same.
        var divisor = sum + root;
        if (divisor <= 0)
        {
            return null;
        }

        var reach = chord.LengthSquared * UnitLength * SubMmVector.Unit / divisor;
        var x = (chord.X * SubMmVector.Unit) + (difference.X * reach / UnitLength);
        var z = (chord.Z * SubMmVector.Unit) + (difference.Z * reach / UnitLength);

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

    private static UInt128 Absolute(Int128 value) => (UInt128)Int128.Abs(value);
}
