using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The radius of an arc given by its ends and sagitta, compared without computing it (ADR-0016 D3).</summary>
public static class ArcRadius
{
    /// <summary>
    /// Whether the radius is at least the minimum. A line, of zero sagitta, always is; the sign of the sagitta
    /// does not matter.
    /// </summary>
    public static bool IsAtLeast(Mm2 start, Mm2 end, int sagittaMm, int minRadiusMm)
    {
        if (sagittaMm == 0)
        {
            return true;
        }

        Int128 dx = (long)end.X - start.X;
        Int128 dz = (long)end.Z - start.Z;
        Int128 sagitta = Int128.Abs(sagittaMm);

        // c^2 / 4 + f^2 >= 2 |f| r, times four to stay in integers. Int128 holds it for any positions.
        return (dx * dx) + (dz * dz) + (4 * sagitta * sagitta) >= 8 * sagitta * minRadiusMm;
    }
}
