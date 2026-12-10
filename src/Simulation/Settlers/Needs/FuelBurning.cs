using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The warmth of a settler: the level and what the night fire still has to pay.</summary>
public readonly record struct WarmthStatus(Ratio Level, Ratio Pending);

/// <summary>Who burns, which fuel and where.</summary>
public readonly record struct BurnSite(SettlerId Settler, FuelDefinition Fuel, Mm2 Point);

/// <summary>One burn as an indivisible request: fuel leaves and ash enters. Amounts in m³, scaled by k.</summary>
public readonly record struct FuelBurn(
    SettlerId Settler, string FuelId, Ratio Fuel, string AshId, Ratio Ash, Mm2 Point);

/// <summary>Where a burn sends its request to the owner of the stock.</summary>
public interface IFuelBurnSupply
{
    void Burn(in FuelBurn burn);
}

/// <summary>Warmth served by burning fuel (necesidades, F2 and F5).</summary>
public sealed class FuelBurning(NeedsDefinition needs, FlowScale scale, IFuelBurnSupply supply)
{
    public Ratio NaturalAmount(FuelDefinition fuel, WarmthStatus warmth) =>
        throw new NotImplementedException($"{needs}{scale}{supply}");

    public void Burn(in BurnSite site, WarmthStatus warmth) =>
        throw new NotImplementedException($"{needs}{scale}{supply}");

    public WarmthStatus Burnt(FuelDefinition fuel, WarmthStatus warmth, Ratio burnt) =>
        throw new NotImplementedException($"{needs}{scale}{supply}");
}
