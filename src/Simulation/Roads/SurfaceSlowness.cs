using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Routing;

namespace TheGrass.Simulation.Roads;

/// <summary>What the water of a site is compared with (roads rule 8), in whole millimetres.</summary>
/// <param name="VisibleMinDepthMm">`visible_min_depth_m`, owned by hydrology: shallower water does not slow.</param>
/// <param name="MaxWadeableDepthMm">`max_wadeable_depth_m`: deeper water cannot be crossed.</param>
/// <param name="WadingFactor">`wading_factor`.</param>
public readonly record struct RoadWadingRule(int VisibleMinDepthMm, int MaxWadeableDepthMm, Ratio WadingFactor);

/// <summary>
/// The factors a site puts on the walking speed (roads F1) and their inverse, the slowness that the cost of a step
/// reads (ADR-0014 D2). The slope is not part of it: it belongs to the step, not to the site.
/// </summary>
public static class SurfaceSlowness
{
    private static readonly Ratio Neutral = new(1, 1);

    /// <param name="surface">The factor of the road, path or substrate; a footbridge deck counts as a dirt road.
    /// </param>
    public static Ratio SurfaceFactor(Ratio surface, Ratio mudFactor, bool isMuddy, bool isFootbridge) =>
        isMuddy && !isFootbridge ? Product(surface, mudFactor) : surface;

    /// <summary>The water factor of a site that is not on a footbridge; zero is impassable.</summary>
    /// <param name="depthMm">The depth of water on the site.</param>
    /// <param name="isImpassable">The state of the site: it stays blocked until the water falls far enough.</param>
    public static Ratio WaterFactor(int depthMm, bool isImpassable, RoadWadingRule rule)
    {
        if (isImpassable || depthMm > rule.MaxWadeableDepthMm)
        {
            return default;
        }

        return depthMm < rule.VisibleMinDepthMm ? Neutral : rule.WadingFactor;
    }

    public static Ratio FootbridgeWaterFactor(bool isCut) => isCut ? default : Neutral;

    /// <param name="maxSlowdown">`max_vegetation_slowdown`.</param>
    /// <param name="density">The vegetation of the site, from 0 to 1.</param>
    public static Ratio VegetationFactor(Ratio maxSlowdown, Ratio density)
    {
        var slowdown = Product(maxSlowdown, density);

        return new(checked(slowdown.Denominator - slowdown.Numerator), slowdown.Denominator);
    }

    /// <summary>The slowness in Q10, rounded to the nearest, halves up; null if the site cannot be crossed.
    /// </summary>
    public static int? SlownessQ10(Ratio surface, Ratio water, Ratio vegetation)
    {
        var speed = Product(Product(surface, water), vegetation);
        if (speed.Numerator <= 0)
        {
            return null;
        }

        // 128 bits: the denominator of a fine factor times the Q10 unit may not fit in 64.
        var dividend = (Int128)StepCost.NeutralQ10 * speed.Denominator;

        return checked((int)((dividend + (speed.Numerator / 2)) / speed.Numerator));
    }

    /// <summary>A slope steeper than the table of Tobler holds counts as its end.</summary>
    public static int ClampedSlopePermille(int slopePermille) =>
        Math.Clamp(slopePermille, ToblerTable.MinSlopePermille, ToblerTable.MaxSlopePermille);

    private static Ratio Product(Ratio first, Ratio second) => new(
        checked(first.Numerator * second.Numerator), checked(first.Denominator * second.Denominator));
}
