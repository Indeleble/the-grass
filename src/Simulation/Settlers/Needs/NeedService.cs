using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Stock a settler takes from the world to serve a need.</summary>
public readonly record struct NeedConsumption(SettlerId Settler, int NeedId, Ratio Amount);

/// <summary>Where a service sends its consumption.</summary>
public interface IServiceSupply
{
    void Consume(in NeedConsumption consumption);
}

/// <summary>Recovery of the levels of needs when they are served and while sleeping (necesidades, F2).</summary>
public sealed class NeedService(NeedsDefinition needs, FlowScale scale, IServiceSupply supply, Ratio stepHours)
{
    public const string SystemId = "needs";

    public static StockFlowId ConsumptionFlow { get; } = new("needs.consumption");

    public Ratio NaturalAmount(int needId, Ratio level) => throw Missing();

    public void Serve(SettlerId settler, int needId, Ratio level) => throw Missing();

    public Ratio Served(int needId, Ratio level, Ratio consumed) => throw Missing();

    public Ratio Slept(Ratio level, bool hasHousing) => throw Missing();

    private NotImplementedException Missing() => new($"{needs} {scale} {supply} {stepHours}");
}
