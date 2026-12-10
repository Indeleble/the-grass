using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// The scale k of what settlers take from the world (necesidades, rule 21): what is seen (levels, hours) is not
/// scaled, and every amount taken from or left in the world is. Values of data/ are natural, never scaled.
/// </summary>
/// <param name="calendarFactor">Natural days that one day of the game is worth: the calendar factor.</param>
public sealed class FlowScale(Ratio calendarFactor)
{
    /// <returns>The amount that leaves the world for a natural amount.</returns>
    public Ratio ToWorldFlow(Ratio natural) => RatioMath.Multiply(natural, calendarFactor);

    /// <returns>The natural amount that an amount of the world is worth.</returns>
    public Ratio ToNatural(Ratio worldFlow) => RatioMath.Divide(worldFlow, calendarFactor);
}
