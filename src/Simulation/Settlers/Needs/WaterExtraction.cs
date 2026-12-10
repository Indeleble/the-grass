using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What the extraction of water reads and writes outside itself.</summary>
/// <param name="Hydrology">Serves the water.</param>
/// <param name="Homes">Where the water drunk goes back to.</param>
/// <param name="OtherSupply">Takes what is consumed that is not water.</param>
public sealed record WaterPorts(IWaterSource Hydrology, IHomeCellSource Homes, IServiceSupply OtherSupply);

/// <summary>The water settlers draw and give back (necesidades, rule 13).</summary>
public sealed class WaterExtraction(NeedsDefinition needs, WaterPorts ports)
    : IServiceSupply, IHashableState, IDeathEvents
{
    public string SystemId => "settlers.needs.water";

    public void Consume(in NeedConsumption consumption) =>
        throw new NotImplementedException($"{needs.Needs.Count} {ports.Hydrology}");

    public void SendWithdrawals(IDrinkers drinkers) => throw new NotImplementedException();

    /// <returns>The litres served, scaled by k.</returns>
    public Ratio Receive(in WaterServed served, IDrinkers drinkers) => throw new NotImplementedException();

    public void DepositDay() => throw new NotImplementedException();

    public void SettlerDied(SettlerId settler) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
