using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The warmth of a settler: the level and what the night fire still has to pay, in points.</summary>
public readonly record struct WarmthStatus(Ratio Level, Ratio Pending);

/// <summary>Who burns, which fuel and where.</summary>
public readonly record struct BurnSite(SettlerId Settler, FuelDefinition Fuel, Mm2 Point);

/// <summary>
/// One burn as an indivisible request: the fuel leaves, consumed by a need, and the ash enters a loose pile in
/// the free cell nearest to the point. The rest of the mass is returned to the atmosphere by the owner of the
/// resources, which knows the masses. Amounts in m³, already scaled by k.
/// </summary>
public readonly record struct FuelBurn(
    SettlerId Settler, string FuelId, Ratio Fuel, string AshId, Ratio Ash, Mm2 Point);

/// <summary>
/// Where a burn sends its request: the owner of the stock turns it into its command, sent as
/// <see cref="NeedService.SystemId"/> under <see cref="NeedService.ConsumptionFlow"/> (ADR-0003 D10).
/// </summary>
public interface IFuelBurnSupply
{
    void Burn(in FuelBurn burn);
}

/// <summary>Warmth served by burning fuel (necesidades, F2 and F5). Every member costs O(1).</summary>
/// <param name="needs">The cap of a burn and the ash it leaves, which are data.</param>
/// <param name="scale">The scale k of what is taken from and left in the world.</param>
/// <param name="supply">Where burns are sent.</param>
public sealed class FuelBurning(NeedsDefinition needs, FlowScale scale, IFuelBurnSupply supply)
{
    // The top of the scale of every level (necesidades, rule 2).
    private static readonly Ratio Full = new(100, 1);

    private static readonly Ratio Zero = new(0, 1);

    /// <returns>The natural volume that covers the level and the pending, up to the cap of a burn.</returns>
    public Ratio NaturalAmount(FuelDefinition fuel, WarmthStatus warmth)
    {
        var points = RatioMath.Add(RatioMath.Subtract(Full, warmth.Level), warmth.Pending);
        var wanted = RatioMath.Divide(points, fuel.WarmthPointsPerUnit);
        return wanted > needs.Burning.MaxFuelPerBurn ? needs.Burning.MaxFuelPerBurn : wanted;
    }

    /// <summary>Asks for one burn; with nothing to cover it asks for nothing.</summary>
    public void Burn(in BurnSite site, WarmthStatus warmth)
    {
        var natural = NaturalAmount(site.Fuel, warmth);
        if (natural <= Zero)
        {
            return;
        }

        var burnt = scale.ToWorldFlow(natural);
        var ash = RatioMath.Multiply(burnt, needs.Burning.AshPerFuelVolume);
        supply.Burn(new FuelBurn(
            site.Settler, site.Fuel.ResourceId, burnt, needs.Burning.AshResourceId, ash, site.Point));
    }

    /// <param name="burnt">What was really burnt, scaled by k; less than asked when it was scarce.</param>
    /// <returns>The warmth once burnt: the level fills first and the rest pays the pending.</returns>
    public WarmthStatus Burnt(FuelDefinition fuel, WarmthStatus warmth, Ratio burnt)
    {
        var points = RatioMath.Multiply(scale.ToNatural(burnt), fuel.WarmthPointsPerUnit);
        var room = RatioMath.Subtract(Full, warmth.Level);
        var toLevel = points < room ? points : room;
        var pending = RatioMath.Subtract(warmth.Pending, RatioMath.Subtract(points, toLevel));
        return new WarmthStatus(RatioMath.Add(warmth.Level, toLevel), pending < Zero ? Zero : pending);
    }
}
