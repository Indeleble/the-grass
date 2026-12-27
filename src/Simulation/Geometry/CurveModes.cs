using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits of a curve, in millimetres, given by the caller. None of them can be negative.</summary>
/// <param name="MinRadiusMm">From data/.</param>
/// <param name="ToleranceMm">From data/.</param>
/// <param name="MaxReachMm">
/// How far from the start the split of a curve of over half a turn may be, such as the size of the map. Measured on
/// the curve asked for, before an arc tighter than the minimum radius is opened. Null for no bound.
/// </param>
public readonly record struct CurveLimits(int MinRadiusMm, int ToleranceMm, int? MaxReachMm = null)
{
    private readonly int _minRadiusMm = NotNegative(MinRadiusMm, nameof(MinRadiusMm));
    private readonly int _toleranceMm = NotNegative(ToleranceMm, nameof(ToleranceMm));
    private readonly int? _maxReachMm = NotNegative(MaxReachMm, nameof(MaxReachMm));

    public int MinRadiusMm
    {
        get => _minRadiusMm;
        init => _minRadiusMm = NotNegative(value, nameof(MinRadiusMm));
    }

    public int ToleranceMm
    {
        get => _toleranceMm;
        init => _toleranceMm = NotNegative(value, nameof(ToleranceMm));
    }

    public int? MaxReachMm
    {
        get => _maxReachMm;
        init => _maxReachMm = NotNegative(value, nameof(MaxReachMm));
    }

    private static int NotNegative(int value, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value, name);

        return value;
    }

    private static int? NotNegative(int? value, string name) =>
        value is { } declared ? NotNegative(declared, name) : null;
}

/// <summary>The curve modes in plan (ADR-0016 D3). Ghost and evaluator call the same functions.</summary>
/// <remarks>
/// An arc tighter than the minimum radius keeps its turn and grows, so what follows it, the end of the curve
/// included, moves with it. Points closer than the tolerance coincide.
/// </remarks>
public static class CurveModes
{
    /// <summary>The arc that leaves the start along the tangent and reaches the end, in two if over half a turn.</summary>
    public static CurveFit FromTangent(Mm2 start, Tangent departure, Mm2 end, CurveLimits limits)
    {
        if (Coincide(start, end, limits))
        {
            return CurveFit.NoSolution;
        }

        var chord = SubMmVector.Between(start, end);
        var ahead = departure.Ahead(chord);
        if (departure.IsAlmostOnLine(chord, limits.ToleranceMm))
        {
            // Straight behind, no arc gets there.
            return ahead > 0 ? Line(end) : CurveFit.NoSolution;
        }

        return ahead >= 0
            ? Chain(start, [new RequestedArc(departure, chord)], limits)
            : OverHalfATurn(start, end, departure, limits);
    }

    /// <summary>
    /// One or two tangent arcs that leave the start towards the control point and arrive from it at the end.
    /// </summary>
    public static CurveFit ThreePoints(Mm2 start, Mm2 control, Mm2 end, CurveLimits limits)
    {
        if (Coincide(start, control, limits) || Coincide(control, end, limits) || Coincide(start, end, limits))
        {
            return CurveFit.NoSolution;
        }

        var chord = SubMmVector.Between(start, end);
        var toControl = SubMmVector.Between(start, control);
        if (!Tangent.Along(start, end).IsAlmostOnLine(toControl, limits.ToleranceMm))
        {
            return Bent(start, control, end, limits);
        }

        // Outside the ends, the curve would have to double back.
        var along = ((Int128)toControl.X * chord.X) + ((Int128)toControl.Z * chord.Z);

        return along > 0 && along < (Int128)chord.LengthSquared ? Line(end) : CurveFit.NoSolution;
    }

    // Two arcs that meet at the incentre of the three points, where both run parallel to the line from start
    // to end. With equal arms they are one and the same circle.
    private static CurveFit Bent(Mm2 start, Mm2 control, Mm2 end, CurveLimits limits)
    {
        var departure = Tangent.Along(start, control);
        var chord = SubMmVector.Between(start, end);
        var toControl = SubMmVector.Between(start, control);
        if (AreAlmostEqual(toControl, chord - toControl, limits.ToleranceMm))
        {
            return Chain(start, [new RequestedArc(departure, chord)], limits);
        }

        Int128 first = toControl.Length();
        Int128 length = chord.Length();
        var perimeter = first + (chord - toControl).Length() + length;
        var join = new SubMmVector(
            (long)Exact.Rounded((length * toControl.X) + (first * chord.X), perimeter),
            (long)Exact.Rounded((length * toControl.Z) + (first * chord.Z), perimeter));

        return TwoArcs(start, end, departure, join, limits);
    }

    // Split at its middle, where the arc runs parallel to its chord.
    private static CurveFit OverHalfATurn(Mm2 start, Mm2 end, Tangent departure, CurveLimits limits)
    {
        var chord = SubMmVector.Between(start, end);
        var left = departure.Left(chord);
        var reach = (chord.Length() * departure.Length()) - departure.Ahead(chord);
        var middleX = Exact.Rounded((chord.X * left) - (chord.Z * reach), 2 * left);
        var middleZ = Exact.Rounded((chord.Z * left) + (chord.X * reach), 2 * left);

        // Almost straight behind, the circle is so large that its middle is off the grid.
        if (!IsOnGrid(start.X, middleX) || !IsOnGrid(start.Z, middleZ))
        {
            return CurveFit.NoSolution;
        }

        var middle = new SubMmVector((long)middleX, (long)middleZ);

        return IsBeyondReach(middle, limits) ? CurveFit.NoSolution : TwoArcs(start, end, departure, middle, limits);
    }

    private static bool IsBeyondReach(SubMmVector fromStart, CurveLimits limits)
    {
        if (limits.MaxReachMm is not { } reachMm)
        {
            return false;
        }

        var reach = (UInt128)reachMm * SubMmVector.Unit;

        return fromStart.LengthSquared > reach * reach;
    }

    // Both ways of needing two arcs join them where the curve runs parallel to the line from start to end.
    private static CurveFit TwoArcs(
        Mm2 start, Mm2 end, Tangent departure, SubMmVector join, CurveLimits limits) =>
        Chain(
            start,
            [
                new RequestedArc(departure, join),
                new RequestedArc(Tangent.Along(start, end), SubMmVector.Between(start, end) - join),
            ],
            limits);

    // |a - b| < t without roots: a^2 + b^2 - t^2 < 2 a b, squared when the left side is not already negative.
    private static bool AreAlmostEqual(SubMmVector first, SubMmVector second, int toleranceMm)
    {
        var firstSquared = first.LengthSquared;
        var secondSquared = second.LengthSquared;
        var tolerance = (UInt128)toleranceMm * SubMmVector.Unit;
        var excess = (Int128)(firstSquared + secondSquared) - (Int128)(tolerance * tolerance);

        return excess < 0
            || UInt256.Product((UInt128)excess, (UInt128)excess)
                .IsLessThan(UInt256.Product(4 * firstSquared, secondSquared));
    }

    // Each arc starts where the previous one ended on the grid. Where each one has to end is followed off the
    // grid, so that rounding a joint does not move the end of the curve; only opening an arc does.
    private static CurveFit Chain(Mm2 start, ReadOnlySpan<RequestedArc> arcs, CurveLimits limits)
    {
        var fit = CurveFit.NoSolution;
        var from = start;
        var (askedX, askedZ) = (start.X * SubMmVector.Unit, start.Z * SubMmVector.Unit);
        foreach (var arc in arcs)
        {
            askedX += arc.Chord.X;
            askedZ += arc.Chord.Z;
            var askedEnd = new Mm2(
                Exact.ToGrid(Exact.Rounded(askedX, SubMmVector.Unit)),
                Exact.ToGrid(Exact.Rounded(askedZ, SubMmVector.Unit)));
            if (ArcFromTangent.Fit(from, askedEnd, arc, limits.MinRadiusMm) is not { } part)
            {
                return CurveFit.NoSolution;
            }

            if (part.IsAdjusted)
            {
                (askedX, askedZ) = (part.End.X * SubMmVector.Unit, part.End.Z * SubMmVector.Unit);
            }

            // An arc shorter than the grid adds nothing.
            if (part.End != from)
            {
                fit = fit.Followed(part);
                from = part.End;
            }
        }

        return fit;
    }

    private static CurveFit Line(Mm2 end) =>
        CurveFit.NoSolution.Followed(new FittedPart(end, new Primitive(0), false));

    private static bool Coincide(Mm2 first, Mm2 second, CurveLimits limits)
    {
        Int128 dx = (long)second.X - first.X;
        Int128 dz = (long)second.Z - first.Z;
        Int128 tolerance = limits.ToleranceMm;

        return (dx * dx) + (dz * dz) < tolerance * tolerance;
    }

    private static bool IsOnGrid(int start, Int128 offset)
    {
        var position = ((Int128)start * SubMmVector.Unit) + offset;

        return position > (Int128)int.MinValue * SubMmVector.Unit
            && position < (Int128)int.MaxValue * SubMmVector.Unit;
    }
}
