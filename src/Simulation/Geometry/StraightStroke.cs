using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits of a straight stroke, taken from data/ and converted by the caller.</summary>
/// <param name="Curve">The minimum radius of the type of road and the geometric tolerance.</param>
/// <param name="Junctions">The narrowest angle two branches may make, also at a kink of one stroke.</param>
public readonly record struct StraightStrokeLimits(CurveLimits Curve, JunctionLimits Junctions);

/// <summary>What a vertex between two lines of a straight stroke is.</summary>
public enum StraightVertex
{
    /// <summary>No further off the chord of its neighbours than the tolerance, and between them.</summary>
    Aligned,

    /// <summary>A turn with branches closer than the minimum angle of a junction: never rounded.</summary>
    TooSharp,

    /// <summary>A turn that the minimum radius rounds, if it has room.</summary>
    Kink,
}

/// <summary>Rounds the kinks of a straight stroke with the minimum radius (roads rule 2; ADR-0016 D3).</summary>
public static class StraightStroke
{
    /// <summary>
    /// The stroke through the points with an arc of the minimum radius at each kink, marked as adjusted, or null
    /// when the points draw none. Its ends never move.
    /// </summary>
    /// <remarks>
    /// [PREGUNTA: aplicada la recomendada] A kink with no room for its arc, or two whose arcs would overlap, is
    /// left as drawn and not dropped as in a free stroke: each click is a node the player put. The evaluator
    /// then rejects it with the minimum radius.
    /// </remarks>
    public static FittedStroke? Round(ReadOnlySpan<Mm2> points, int widthMm, StraightStrokeLimits limits)
    {
        var distinct = Distinct(points);
        if (distinct.Count < 2)
        {
            return null;
        }

        var fillets = FilletsOf(distinct, widthMm, limits);
        DropOverlapping(distinct, fillets);

        return Built(distinct, fillets);
    }

    /// <summary>What the vertex between two lines is, for a road that wide.</summary>
    public static StraightVertex Classify(Mm2 before, Mm2 at, Mm2 after, int widthMm, StraightStrokeLimits limits)
    {
        if (IsAligned(before, at, after, limits.Curve.ToleranceMm))
        {
            return StraightVertex.Aligned;
        }

        JunctionBranch[] branches = [new(0, before, widthMm), new(1, after, widthMm)];

        return limits.Junctions.CheckAngles(at, branches) is null ? StraightVertex.Kink : StraightVertex.TooSharp;
    }

    // Off the chord of its neighbours by the tolerance at most, |chord × offset| <= tolerance |chord|, and on the
    // way from one to the other rather than past it.
    private static bool IsAligned(Mm2 before, Mm2 at, Mm2 after, int toleranceMm)
    {
        var (arriving, leaving) = (Leg.Between(before, at), Leg.Between(at, after));
        if (((Int128)arriving.X * leaving.X) + ((Int128)arriving.Z * leaving.Z) <= 0)
        {
            return false;
        }

        var chord = Leg.Between(before, after);
        var across = ((Int128)chord.X * arriving.Z) - ((Int128)chord.Z * arriving.X);

        var offSquared = UInt256.Product((UInt128)Int128.Abs(across), (UInt128)Int128.Abs(across));

        return !UInt256.Product((UInt128)((Int128)toleranceMm * toleranceMm), (UInt128)chord.LengthSquared)
            .IsLessThan(offSquared);
    }

    private static List<Mm2> Distinct(ReadOnlySpan<Mm2> points)
    {
        var distinct = new List<Mm2>();
        foreach (var point in points)
        {
            if (distinct.Count == 0 || distinct[^1] != point)
            {
                distinct.Add(point);
            }
        }

        return distinct;
    }

    private static Fillet?[] FilletsOf(List<Mm2> points, int widthMm, StraightStrokeLimits limits)
    {
        var fillets = new Fillet?[points.Count];
        for (var i = 1; i < points.Count - 1; i++)
        {
            if (Classify(points[i - 1], points[i], points[i + 1], widthMm, limits) == StraightVertex.Kink)
            {
                fillets[i] = Fillet.Round(points[i - 1], points[i], points[i + 1], limits.Curve.MinRadiusMm);
            }
        }

        return fillets;
    }

    // Two arcs on one leg must end and start in that order, or at the same point. Neither is kept otherwise:
    // dropping one would round a kink the other leaves too close.
    private static void DropOverlapping(List<Mm2> points, Fillet?[] fillets)
    {
        for (var i = 1; i < points.Count - 2; i++)
        {
            if (fillets[i] is { } first && fillets[i + 1] is { } second
                && !AreInOrder(first.Arc.End, second.Start, Leg.Between(points[i], points[i + 1])))
            {
                (fillets[i], fillets[i + 1]) = (null, null);
            }
        }
    }

    private static bool AreInOrder(Mm2 end, Mm2 start, Leg leg)
    {
        var between = Leg.Between(end, start);

        return end == start || ((Int128)between.X * leg.X) + ((Int128)between.Z * leg.Z) > 0;
    }

    private static FittedStroke Built(List<Mm2> points, Fillet?[] fillets)
    {
        var parts = new List<FittedPart>();
        var position = points[0];
        for (var i = 1; i < points.Count; i++)
        {
            var (to, arc) = fillets[i] is { } fillet ? (fillet.Start, fillet.Arc) : (points[i], (FittedPart?)null);
            if (to != position)
            {
                parts.Add(new FittedPart(to, default, false));
            }

            if (arc is { } part)
            {
                parts.Add(part);
            }

            position = arc?.End ?? to;
        }

        return Assembled(points[0], parts);
    }

    private static FittedStroke Assembled(Mm2 start, List<FittedPart> parts)
    {
        var points = new StrokePoint[parts.Count + 1];
        var primitives = new Primitive[parts.Count];
        var adjusted = new bool[parts.Count];
        points[0] = new StrokePoint(start);
        for (var i = 0; i < parts.Count; i++)
        {
            points[i + 1] = new StrokePoint(parts[i].End);
            primitives[i] = parts[i].Primitive;
            adjusted[i] = parts[i].IsAdjusted;
        }

        return new FittedStroke(new Stroke(points, primitives), adjusted);
    }
}
