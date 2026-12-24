namespace TheGrass.Simulation.Vegetation;

/// <summary>How much a place serves a plant, from 0 to 1 (vegetation F2 and F3).</summary>
public static class SiteFactors
{
    public static double Moisture(double effectivePct, double minPct, double maxPct, double marginPct) => 0;

    public static double Soil(double fertility, double minFertility, double optimalFertility) => 0;
}
