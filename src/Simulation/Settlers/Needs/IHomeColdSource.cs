using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Where the minimum temperature of the day at the home of a settler is read (clima, F7; ADR-0023).</summary>
public interface IHomeColdSource
{
    /// <returns>
    /// The minimum temperature of the day, in °C, of the microclimate cell of the site of the settler's home,
    /// without interpolating. It is constant all day.
    /// </returns>
    Ratio HomeMinimumCelsiusOf(SettlerId settler);
}
