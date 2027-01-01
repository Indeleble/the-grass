using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Vegetation;

/// <summary>What a cell offers the spontaneous grass on a day. Shades go from 0 to 1.</summary>
public readonly record struct HerbSite(
    bool IsFree, double EffectiveMoisturePct, double Fertility, double CanopyCover, double DeckShade);

/// <summary>The grass after a step, and the dry biomass that withered in it.</summary>
public readonly record struct HerbStep(double Cover, double WitheredKgPerM2);

/// <summary>What is left of the way from the cover to its target after a step, growing and withering.</summary>
public readonly record struct HerbDecay(double Growing, double Withering)
{
    /// <remarks>Apart from the step of a cell so that it is computed once a day and not once a cell.</remarks>
    public static HerbDecay Over(double elapsedNaturalDays, HerbParameters herb)
    {
        ArgumentNullException.ThrowIfNull(herb);
        return new HerbDecay(
            DetMath.Exp(-herb.GrowthPerDay * elapsedNaturalDays),
            DetMath.Exp(-herb.WitheringPerDay * elapsedNaturalDays));
    }
}

/// <summary>How the spontaneous grass of one cell grows and withers (vegetation F8).</summary>
public static class HerbaceousGrowth
{
    /// <returns>The green cover the cell tends to, from 0 to 1: that of its most limiting factor.</returns>
    public static double Target(in HerbSite site, HerbParameters herb)
    {
        ArgumentNullException.ThrowIfNull(herb);
        if (!site.IsFree)
        {
            return 0;
        }

        var moisture = SiteFactors.Moisture(
            site.EffectiveMoisturePct, herb.MinMoisturePct, herb.MaxMoisturePct, herb.MoistureMarginPct);
        var soil = Math.Max(
            herb.MinSoilFactor, SiteFactors.Soil(site.Fertility, herb.MinFertility, herb.OptimalFertility));
        return Math.Min(moisture, Math.Min(soil, Light(site, herb)));
    }

    public static HerbStep Next(double cover, double target, in HerbDecay decay, HerbParameters herb)
    {
        ArgumentNullException.ThrowIfNull(herb);
        var remaining = target >= cover ? decay.Growing : decay.Withering;
        var next = target + ((cover - target) * remaining);
        return new HerbStep(next, Math.Max(0, cover - next) * herb.BiomassKgPerM2);
    }

    private static double Light(in HerbSite site, HerbParameters herb)
    {
        var shade = 1 - ((1 - site.CanopyCover) * (1 - site.DeckShade));
        return 1 - (shade * (1 - herb.ShadeTolerance));
    }
}
