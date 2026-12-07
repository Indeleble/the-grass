using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits of a curve, taken from data/ and converted to millimetres by the caller.</summary>
public readonly record struct CurveLimits(int MinRadiusMm, int ToleranceMm);

/// <summary>The curve modes in plan (ADR-0016 D3). Ghost and evaluator call the same functions.</summary>
public static class CurveModes
{
    /// <summary>The arc that leaves the start along the tangent and reaches the end.</summary>
    public static CurveFit FromTangent(Mm2 start, Tangent departure, Mm2 end, CurveLimits limits) =>
        throw new NotImplementedException();

    /// <summary>
    /// One or two tangent arcs that leave the start towards the control point and arrive from it at the end.
    /// </summary>
    public static CurveFit ThreePoints(Mm2 start, Mm2 control, Mm2 end, CurveLimits limits) =>
        throw new NotImplementedException();
}
