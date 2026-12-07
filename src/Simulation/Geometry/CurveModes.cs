using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits of a curve, taken from data/ and converted to millimetres by the caller.</summary>
public readonly record struct CurveLimits(int MinRadiusMm, int ToleranceMm);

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

        var (x, z) = Vector(start, end);
        var ahead = departure.Ahead(x, z);
        if (Math.Abs(departure.Left(x, z)) < limits.ToleranceMm)
        {
            // Straight behind, no arc gets there.
            return ahead > 0 ? Line(end) : CurveFit.NoSolution;
        }

        return ahead >= 0
            ? Chain(start, [new RequestedArc(departure, x, z)], limits)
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

        var overall = Tangent.Along(start, end);
        var (controlX, controlZ) = Vector(start, control);
        if (Math.Abs(overall.Left(controlX, controlZ)) >= limits.ToleranceMm)
        {
            return Bent(start, control, end, limits);
        }

        // Outside the ends, the curve would have to double back.
        var along = overall.Ahead(controlX, controlZ);
        var (x, z) = Vector(start, end);

        return along > 0 && along < Length(x, z) ? Line(end) : CurveFit.NoSolution;
    }

    // Two arcs that meet at the incentre of the three points, where both run parallel to the line from start
    // to end. With equal arms they are one and the same circle.
    private static CurveFit Bent(Mm2 start, Mm2 control, Mm2 end, CurveLimits limits)
    {
        var departure = Tangent.Along(start, control);
        var (x, z) = Vector(start, end);
        var (controlX, controlZ) = Vector(start, control);
        var first = Length(controlX, controlZ);
        var second = Length(x - controlX, z - controlZ);
        if (Math.Abs(first - second) < limits.ToleranceMm)
        {
            return Chain(start, [new RequestedArc(departure, x, z)], limits);
        }

        var length = Length(x, z);
        var perimeter = first + second + length;
        var joinX = ((length * controlX) + (first * x)) / perimeter;
        var joinZ = ((length * controlZ) + (first * z)) / perimeter;
        var overall = Tangent.Along(start, end);

        return Chain(
            start,
            [new RequestedArc(departure, joinX, joinZ), new RequestedArc(overall, x - joinX, z - joinZ)],
            limits);
    }

    // Split at its middle, where the arc runs parallel to its chord.
    private static CurveFit OverHalfATurn(Mm2 start, Mm2 end, Tangent departure, CurveLimits limits)
    {
        var (x, z) = Vector(start, end);
        var chord = Length(x, z);
        var sagitta = -chord * (chord - departure.Ahead(x, z)) / (2 * departure.Left(x, z));
        var middleX = (x / 2) + (z * sagitta / chord);
        var middleZ = (z / 2) - (x * sagitta / chord);

        // Almost straight behind, the circle is so large that its middle is off the grid.
        if (!IsOnGrid(start.X + middleX) || !IsOnGrid(start.Z + middleZ))
        {
            return CurveFit.NoSolution;
        }

        var parallel = Tangent.Along(start, end);

        return Chain(
            start,
            [new RequestedArc(departure, middleX, middleZ), new RequestedArc(parallel, x - middleX, z - middleZ)],
            limits);
    }

    // Each arc starts where the previous one ended on the grid. Where each one has to end is followed off the
    // grid, so that rounding a joint does not move the end of the curve; only opening an arc does.
    private static CurveFit Chain(Mm2 start, ReadOnlySpan<RequestedArc> arcs, CurveLimits limits)
    {
        var fit = CurveFit.NoSolution;
        var from = start;
        var (askedX, askedZ) = ((double)start.X, (double)start.Z);
        foreach (var arc in arcs)
        {
            askedX += arc.X;
            askedZ += arc.Z;
            var askedEnd = new Mm2(GeoRound.ToInt32(askedX), GeoRound.ToInt32(askedZ));
            if (ArcFromTangent.Fit(from, askedEnd, arc, limits.MinRadiusMm) is not { } part)
            {
                return CurveFit.NoSolution;
            }

            if (part.IsAdjusted)
            {
                (askedX, askedZ) = (part.End.X, part.End.Z);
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

    private static (double X, double Z) Vector(Mm2 from, Mm2 to) => ((double)to.X - from.X, (double)to.Z - from.Z);

    private static double Length(double x, double z) => DetMath.Sqrt((x * x) + (z * z));

    private static bool IsOnGrid(double value) => value > int.MinValue && value < int.MaxValue;
}
