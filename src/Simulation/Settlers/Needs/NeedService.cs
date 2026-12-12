using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What a settler takes from the world to serve a need, as one indivisible request.</summary>
/// <param name="Amount">In the unit of what serves the need (litres, kg), already scaled by k.</param>
public readonly record struct NeedConsumption(SettlerId Settler, int NeedId, Ratio Amount);

/// <summary>
/// Where a service sends its consumption: the owner of the stock or of the water turns it into its command,
/// sent as <see cref="NeedService.SystemId"/> under <see cref="NeedService.ConsumptionFlow"/> (ADR-0003 D10).
/// </summary>
public interface IServiceSupply
{
    void Consume(in NeedConsumption consumption);
}

/// <summary>The stock needs takes from: what is consumed and what is burnt.</summary>
public interface INeedSupply : IServiceSupply, IFuelBurnSupply;

/// <summary>
/// Recovery of the levels of needs when they are served and while sleeping (necesidades, F2). Every member
/// costs O(1). Where a need is served from and when a settler goes there is not decided here.
/// </summary>
/// <param name="needs">The needs, whose points per unit and caps per service are data.</param>
/// <param name="scale">The scale k of what is taken from the world.</param>
/// <param name="supply">Where consumption is sent.</param>
/// <param name="stepHours">The hours of a step of the world (dt_h), exact.</param>
public sealed class NeedService(NeedsDefinition needs, FlowScale scale, IServiceSupply supply, Ratio stepHours)
{
    public const string SystemId = "needs";

    // The top of the scale of every level (necesidades, rule 2).
    private static readonly Ratio Full = new(100, 1);

    private static readonly Ratio One = new(1, 1);

    public static StockFlowId ConsumptionFlow { get; } = new("needs.consumption");

    /// <returns>The natural amount, in the unit of what serves the need, that takes the level to full, capped.</returns>
    public Ratio NaturalAmount(int needId, Ratio level)
    {
        var need = ServedByAmount(needId);
        var wanted = RatioMath.Divide(RatioMath.Subtract(Full, level), need.PointsPerUnit);
        return wanted > need.MaxUnitsPerService ? need.MaxUnitsPerService : wanted;
    }

    /// <summary>Asks for the amount of one service; a full level asks for nothing.</summary>
    public void Serve(SettlerId settler, int needId, Ratio level)
    {
        var natural = NaturalAmount(needId, level);
        if (natural.Numerator > 0)
        {
            supply.Consume(new NeedConsumption(settler, needId, scale.ToWorldFlow(natural)));
        }
    }

    /// <param name="consumed">What was really taken, scaled by k; less than asked when it was scarce.</param>
    /// <returns>The level once the consumption has been applied.</returns>
    public Ratio Served(int needId, Ratio level, Ratio consumed)
    {
        var points = RatioMath.Multiply(scale.ToNatural(consumed), ServedByAmount(needId).PointsPerUnit);
        return CappedAtFull(RatioMath.Add(level, points));
    }

    /// <returns>The level of rest after one step of sleep at home; without a place to live it recovers less.</returns>
    public Ratio Slept(Ratio level, bool hasHousing)
    {
        var perHour = RatioMath.Multiply(
            needs.RestRecoveryPerHour, hasHousing ? One : needs.ShelterlessRestFactor);
        return CappedAtFull(RatioMath.Add(level, RatioMath.Multiply(perHour, stepHours)));
    }

    private static Ratio CappedAtFull(Ratio level) => level > Full ? Full : level;

    private NeedDefinition ServedByAmount(int needId)
    {
        var need = needs.Needs[needId];
        return need.PointsPerUnit.Numerator > 0
            ? need
            : throw new ArgumentException($"Need '{need.TextId}' is not served by an amount.", nameof(needId));
    }
}
