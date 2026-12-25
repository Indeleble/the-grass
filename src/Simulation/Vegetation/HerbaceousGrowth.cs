namespace TheGrass.Simulation.Vegetation;

/// <summary>What a cell offers the spontaneous grass on a day. Shades go from 0 to 1.</summary>
public readonly record struct HerbSite(
    bool IsFree, double EffectiveMoisturePct, double Fertility, double CanopyCover, double DeckShade);

/// <summary>The grass after a step, and the dry biomass that withered in it.</summary>
public readonly record struct HerbStep(double Cover, double WitheredKgPerM2);

/// <summary>How the spontaneous grass of one cell grows and withers (vegetation F8).</summary>
public static class HerbaceousGrowth
{
    /// <returns>The green cover the cell tends to, from 0 to 1.</returns>
    public static double Target(in HerbSite site, HerbParameters herb) => 0;

    public static HerbStep Next(double cover, double target, double elapsedDays, HerbParameters herb) => default;
}
