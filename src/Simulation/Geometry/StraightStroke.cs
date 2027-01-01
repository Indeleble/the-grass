using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits of a straight stroke, taken from data/ and converted by the caller.</summary>
/// <param name="Curve">The minimum radius of the type of road and the geometric tolerance.</param>
/// <param name="Junctions">The narrowest angle two branches may make, also at a kink of one stroke.</param>
public readonly record struct StraightStrokeLimits(CurveLimits Curve, JunctionLimits Junctions);

/// <summary>A vertex of a straight stroke and the points before and after it.</summary>
public readonly record struct StraightCorner(Mm2 Before, Mm2 At, Mm2 After);

/// <summary>What a vertex between two lines of a straight stroke is.</summary>
public enum StraightVertex
{
    /// <summary>No further off the chord of its neighbours than the tolerance, and between them.</summary>
    Aligned,

    /// <summary>
    /// A turn so slight that the arc of the minimum radius would have a sagitta under the tolerance: the kink is
    /// already within the tolerance of a curve of that radius, needs no arc and is built as drawn. Only with legs
    /// of twice the reach of that arc at least: on shorter ones it is a kink, and it is rejected.
    /// </summary>
    Gentle,

    /// <summary>A turn with branches closer than the minimum angle of a junction: never rounded.</summary>
    TooSharp,

    /// <summary>A turn that the minimum radius rounds, if it has room.</summary>
    Kink,
}

/// <summary>Rounds the kinks of a straight stroke with the minimum radius (roads rule 2; ADR-0016 D3).</summary>
public static class StraightStroke
{
    // Technical value: what rounding to the grid turns a joint, as the sagitta it amounts to, past the tolerance of a
    // curve. Kinks, tangent curves and freehand strokes, whole or split at their nodes, strayed 1.94 mm at most.
    private const int JointRoundingMm = 2;

    /// <summary>
    /// The stroke through the points with an arc of the minimum radius at each kink, marked as adjusted, or null
    /// when the points draw none. Its ends never move.
    /// </summary>
    /// <remarks>
    /// Two kinks in a row whose arcs have no room on the leg between them share it with arcs of one radius, under the
    /// minimum as much as it takes (rule 11 of the tool, story 068b).
    /// [PREGUNTA: aplicada la recomendada] A kink with no room for its arc on a leg it shares with no other is left
    /// as drawn and not dropped as in a free stroke: each click is a node the player put. The evaluator then rejects it
    /// with the minimum radius.
    /// </remarks>
    public static FittedStroke? Round(ReadOnlySpan<Mm2> points, int widthMm, StraightStrokeLimits limits)
    {
        var distinct = Distinct(points);
        if (distinct.Count < 2)
        {
            return null;
        }

        var fillets = FilletsOf(distinct, widthMm, limits);
        RoundWhatTheArcsBend(distinct, fillets, widthMm, limits);

        return Built(distinct, fillets);
    }

    /// <summary>What the vertex between two lines is, for a road that wide.</summary>
    public static StraightVertex Classify(StraightCorner corner, int widthMm, StraightStrokeLimits limits)
    {
        if (IsAligned(corner, limits.Curve.ToleranceMm))
        {
            return StraightVertex.Aligned;
        }

        if (IsGentleTurn(corner, limits.Curve))
        {
            return LeavesRoomForItsArc(corner, limits.Curve.MinRadiusMm) ? StraightVertex.Gentle : StraightVertex.Kink;
        }

        JunctionBranch[] branches = [new(0, corner.Before, widthMm), new(1, corner.After, widthMm)];

        return limits.Junctions.CheckAngles(corner.At, branches) is null ? StraightVertex.Kink : StraightVertex.TooSharp;
    }

    /// <summary>
    /// Whether the vertex is a kink to round. A gentle turn without room is a kink, but never rounded: its arc would have a
    /// sagitta under the tolerance, which the grid makes a line marked as adjusted (previa r457 S1). It is left as drawn,
    /// and rejected.
    /// </summary>
    internal static bool IsToRound(StraightCorner corner, int widthMm, StraightStrokeLimits limits) =>
        Classify(corner, widthMm, limits) == StraightVertex.Kink && !IsGentleTurn(corner, limits.Curve);

    /// <summary>
    /// Whether two arcs, or a line and an arc, go on from each other along their tangent, within the tolerance of a curve and
    /// what rounding them to the grid turns them.
    /// </summary>
    internal static bool AreTangent(JointWay one, JointWay other, CurveLimits curve)
    {
        var (arriving, leaving) = LegsOf(one, other);

        return IsAligned(arriving, leaving, (curve.ToleranceMm + JointRoundingMm) * SubMmVector.Unit);
    }

    /// <summary>
    /// Whether they turn where they meet no more than a gentle turn or than the grid turns them: two lines as an aligned
    /// click, and any with an arc as tangent as <see cref="AreTangent"/> asks.
    /// </summary>
    internal static bool GoOn(JointWay one, JointWay other, CurveLimits curve)
    {
        if (one.SagittaMm != 0 || other.SagittaMm != 0)
        {
            return IsGentleTurn(one, other, curve) || AreTangent(one, other, curve);
        }

        var (arriving, leaving) = LegsOf(one, other);

        return IsGentleTurn(arriving, leaving, curve) || IsAligned(arriving, leaving, curve.ToleranceMm * SubMmVector.Unit);
    }

    /// <summary>
    /// Whether a line so short that the grid may turn it any way passes for the rounding what is a corner between the line or
    /// arc before it and the one after it.
    /// </summary>
    internal static bool HidesACorner(JointWay before, JointWay line, JointWay after, CurveLimits curve) =>
        line.SagittaMm == 0
        && !IsGentleTurn(line, after, curve)
        && GoOn(line, after, curve)
        && line.Arriving().LengthSquared < after.Arriving().LengthSquared
        && !GoOn(before, after, curve);

    /// <summary>
    /// Whether the stroke turns at that point inside it more than the grid could turn it, also when a line of a few
    /// millimetres beside the point hides it.
    /// </summary>
    internal static bool TurnsAt(Stroke stroke, int point, CurveLimits curve)
    {
        var (arriving, leaving) = (JointWay.Of(stroke, point - 1, toItsEnd: true), JointWay.Of(stroke, point, toItsEnd: false));

        return !GoOn(arriving, leaving, curve)
            || (point > 1 && HidesACorner(JointWay.Of(stroke, point - 2, toItsEnd: true), arriving, leaving, curve))
            || (point + 1 < stroke.Primitives.Length
                && HidesACorner(JointWay.Of(stroke, point + 1, toItsEnd: false), leaving, arriving, curve));
    }

    /// <summary>Whether the turn from one to the other where they meet is a gentle one.</summary>
    internal static bool IsGentleTurn(JointWay one, JointWay other, CurveLimits curve)
    {
        var (arriving, leaving) = LegsOf(one, other);

        return IsGentleTurn(arriving, leaving, curve);
    }

    private static (Leg Arriving, Leg Leaving) LegsOf(JointWay one, JointWay other)
    {
        var back = other.Arriving();

        return (one.Arriving(), new(-back.X, -back.Z));
    }

    private static bool IsAligned(StraightCorner corner, int toleranceMm) =>
        IsAligned(Leg.Between(corner.Before, corner.At), Leg.Between(corner.At, corner.After), toleranceMm);

    // Off the chord of its neighbours by the tolerance at most, |chord × offset| <= tolerance |chord|, and on the
    // way from one to the other rather than past it. The tolerance is in the unit of the legs.
    private static bool IsAligned(Leg arriving, Leg leaving, long tolerance)
    {
        if (((Int128)arriving.X * leaving.X) + ((Int128)arriving.Z * leaving.Z) <= 0)
        {
            return false;
        }

        var chord = new Leg(arriving.X + leaving.X, arriving.Z + leaving.Z);
        var across = ((Int128)chord.X * arriving.Z) - ((Int128)chord.Z * arriving.X);

        var offSquared = UInt256.Product((UInt128)Int128.Abs(across), (UInt128)Int128.Abs(across));

        return !UInt256.Product((UInt128)((Int128)tolerance * tolerance), (UInt128)chord.LengthSquared)
            .IsLessThan(offSquared);
    }

    // The arc of radius R through a turn θ has a sagitta of R (1 - cos θ/2), under the tolerance t when
    // cos θ > k / R² with k = 2 (R - t)² - R². With cos θ = a·b / |a||b|, squared to stay in integers. A turn of a
    // right angle or more is never gentle: its sagitta is 0.29 R at least, far over any tolerance of data/.
    // Also the bound under which a node of two branches is a node of a curve, with one cut (story 078).
    internal static bool IsGentleTurn(StraightCorner corner, CurveLimits curve) =>
        IsGentleTurn(Leg.Between(corner.Before, corner.At), Leg.Between(corner.At, corner.After), curve);

    private static bool IsGentleTurn(Leg arriving, Leg leaving, CurveLimits curve)
    {
        var along = ((Int128)arriving.X * leaving.X) + ((Int128)arriving.Z * leaving.Z);
        if (along <= 0)
        {
            return false;
        }

        var radiusSquared = (Int128)curve.MinRadiusMm * curve.MinRadiusMm;
        var flatter = (Int128)(curve.MinRadiusMm - curve.ToleranceMm);
        var k = (2 * flatter * flatter) - radiusSquared;
        if (k <= 0)
        {
            return true;
        }

        var cosine = (UInt128)(along * radiusSquared);

        return UInt256.Product((UInt128)(k * arriving.LengthSquared), (UInt128)(k * leaving.LengthSquared))
            .IsLessThan(UInt256.Product(cosine, cosine));
    }

    // A gentle turn is within the tolerance of its arc only if that arc fits along each leg. Each turn claims half of
    // each leg at most, so that the slight turns of a chain of short legs, which add up to a curve tighter than R, never
    // pass for one (previa r457 m5).
    private static bool LeavesRoomForItsArc(StraightCorner corner, int radiusMm)
    {
        var (arriving, leaving) = (Leg.Between(corner.Before, corner.At), Leg.Between(corner.At, corner.After));
        var (across, divisor) = TurnReach.Between(arriving, leaving);
        var shorter = Math.Min(arriving.Length(), leaving.Length());

        return 2 * radiusMm * across <= shorter * divisor;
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
            fillets[i] = FilletOf(CornerAt(points, i), widthMm, limits);
        }

        var turns = KinksWithRoom(points, widthMm, limits);
        var shares = SharesOf(points, fillets, turns, limits.Curve.MinRadiusMm);
        for (var i = 1; i < points.Count - 1; i++)
        {
            if (shares[i] is { } share)
            {
                fillets[i] = Fillet.Within(CornerAt(points, i), share);
            }
        }

        TellApartFromHalves(fillets, shares);

        return fillets;
    }

    private static StraightCorner CornerAt(List<Mm2> points, int i) => new(points[i - 1], points[i], points[i + 1]);

    // The turn of each kink to round, but for those whose arc has no room on a leg they share with no other: they get none,
    // and then the leg to them is shared no more.
    private static TurnReach?[] KinksWithRoom(List<Mm2> points, int widthMm, StraightStrokeLimits limits)
    {
        var turns = new TurnReach?[points.Count];
        for (var i = 1; i < points.Count - 1; i++)
        {
            turns[i] = IsToRound(CornerAt(points, i), widthMm, limits)
                ? TurnReach.Between(Leg.Between(points[i - 1], points[i]), Leg.Between(points[i], points[i + 1]))
                : null;
        }

        for (var changed = true; changed;)
        {
            changed = false;
            for (var i = 1; i < points.Count - 1; i++)
            {
                if (turns[i] is { } turn && turn.Of(limits.Curve.MinRadiusMm) > RoomBeside(points, turns, i))
                {
                    turns[i] = null;
                    changed = true;
                }
            }
        }

        return turns;
    }

    // What the legs of a kink that it shares with no other leave for its arc.
    private static long RoomBeside(List<Mm2> points, TurnReach?[] turns, int i) => Math.Min(
        turns[i - 1] is null ? Leg.Between(points[i - 1], points[i]).Length() : long.MaxValue,
        turns[i + 1] is null ? Leg.Between(points[i], points[i + 1]).Length() : long.MaxValue);

    // How far along its legs the arc of each kink goes when it shares one with another and both arcs of the minimum radius
    // have no room there; null for the rest. Of two such legs, the one that gives the lesser radius.
    private static long?[] SharesOf(List<Mm2> points, Fillet?[] fillets, TurnReach?[] turns, int minRadiusMm)
    {
        var shares = new long?[points.Count];
        for (var i = 1; i < points.Count - 2; i++)
        {
            var leg = Leg.Between(points[i], points[i + 1]);
            if (turns[i] is { } first && turns[i + 1] is { } second
                && (fillets[i] is { } one && fillets[i + 1] is { } other
                    ? !AreInOrder(one.Arc.End, other.Start, leg)
                    : first.Of(minRadiusMm) + second.Of(minRadiusMm) > leg.Length()))
            {
                var share = first.ShareOf(leg.Length(), second);
                shares[i] = Math.Min(shares[i] ?? share, share);
                shares[i + 1] = leg.Length() - share;
            }
        }

        return shares;
    }

    // Two arcs on one leg must end and start in that order, or at the same point.
    private static bool AreInOrder(Mm2 end, Mm2 start, Leg leg)
    {
        var between = Leg.Between(end, start);

        return end == start || ((Int128)between.X * leg.X) + ((Int128)between.Z * leg.Z) > 0;
    }

    // Two arcs that turn the same way and meet may be, to the millimetre, one arc cut in halves by a node, which is not two
    // kinks for the evaluator. Halves are rounded towards the line: one of these is rounded away from it. Only of those that
    // share their leg: any other keeps the minimum radius.
    private static void TellApartFromHalves(Fillet?[] fillets, long?[] shares)
    {
        for (var i = 1; i < fillets.Length - 1; i++)
        {
            if (shares[i] is not null && fillets[i] is { } first && fillets[i + 1] is { } second && first.Arc.End == second.Start
                && Biarc.WholeOf(first.Start, first.Arc, second.Arc) is not null)
            {
                var sagitta = first.Arc.Primitive.SagittaMm;
                fillets[i] = first with { Arc = first.Arc with { Primitive = new(sagitta + Math.Sign(sagitta)) } };
            }
        }
    }

    private static Fillet? FilletOf(StraightCorner corner, int widthMm, StraightStrokeLimits limits) =>
        IsToRound(corner, widthMm, limits)
            ? Fillet.Round(corner.Before, corner.At, corner.After, limits.Curve.MinRadiusMm)
            : null;

    // An arc moves the neighbour of the next point from the click to its own end, on the grid, and the turn there
    // changes by a fraction of a millimetre: a gentle point can become a kink. The evaluator measures it against
    // the neighbours it is built with, so it is measured again against them, and rounded if it now turns enough.
    private static void RoundWhatTheArcsBend(List<Mm2> points, Fillet?[] fillets, int widthMm, StraightStrokeLimits limits)
    {
        for (var changed = true; changed;)
        {
            changed = false;
            for (var i = 1; i < points.Count - 1; i++)
            {
                var built = BuiltCorner(points, fillets, i);

                // Only when an arc took the place of a neighbour: otherwise the point was already measured.
                if (fillets[i] is null && built != CornerAt(points, i)
                    && built.Before != built.At && built.After != built.At
                    && FilletOf(built, widthMm, limits) is { } fillet)
                {
                    fillets[i] = fillet;
                    changed = true;
                }
            }
        }
    }

    // The vertex between the lines it is built with: from the end of the arc before, to the start of the next.
    private static StraightCorner BuiltCorner(List<Mm2> points, Fillet?[] fillets, int i) =>
        new(fillets[i - 1]?.Arc.End ?? points[i - 1], points[i], fillets[i + 1]?.Start ?? points[i + 1]);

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
