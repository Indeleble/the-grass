using System;

namespace TheGrass.Simulation.Water;

/// <summary>How the settlement ended.</summary>
/// <param name="Days">The game days that were simulated.</param>
/// <param name="Converged">False when it was cut at the maximum number of days.</param>
internal readonly record struct WaterSettlingResult(int Days, bool Converged);

/// <summary>Simulates game days until the volume of water of the valley holds (hydrology rule 16).</summary>
internal static class WaterSettlingRun
{
    public static WaterSettlingResult Run(IWaterSettlingDay day, HydrologySettlementParameters parameters)
    {
        throw new NotImplementedException();
    }
}
