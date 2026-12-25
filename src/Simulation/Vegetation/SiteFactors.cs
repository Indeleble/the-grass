using System;

namespace TheGrass.Simulation.Vegetation;

/// <summary>How much a place serves a plant, from 0 to 1 (vegetation F2 and F3).</summary>
public static class SiteFactors
{
    /// <summary>1 inside the range, and a ramp as wide as the margin down to 0 at each side.</summary>
    public static double Moisture(double effectivePct, double minPct, double maxPct, double marginPct)
    {
        var outside = Math.Max(minPct - effectivePct, effectivePct - maxPct);
        return Math.Clamp(1 - (outside / marginPct), 0, 1);
    }

    public static double Soil(double fertility, double minFertility, double optimalFertility) =>
        Math.Clamp((fertility - minFertility) / (optimalFertility - minFertility), 0, 1);
}
