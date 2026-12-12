using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Water;

/// <summary>How the settlement ended.</summary>
/// <param name="Days">The game days that were simulated.</param>
/// <param name="Converged">False when it was cut at the maximum number of days.</param>
internal readonly record struct WaterSettlingResult(int Days, bool Converged);

/// <summary>Simulates game days until the volume of water of the valley holds (hydrology rule 16).</summary>
internal static class WaterSettlingRun
{
    // Universal: 1 m3 is 1000 L and a unit of water is 0.1 L.
    private const int UnitsPerCubicMetre = 10_000;

    /// <summary>
    /// Runs days until as many stable days in a row as the parameters ask for, or until their maximum. A day is
    /// stable when its close differs from the close before it by less than the larger of the two thresholds, so
    /// the first day, which has no close before it, never is.
    /// </summary>
    public static WaterSettlingResult Run(IWaterSettlingDay day, HydrologySettlementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(day);
        ArgumentNullException.ThrowIfNull(parameters);

        long previousClose = 0;
        var stableDays = 0;
        for (var days = 1; days <= parameters.MaxDays; days++)
        {
            var close = day.SimulateDay();
            stableDays = days > 1 && IsStable(previousClose, close, parameters) ? stableDays + 1 : 0;
            if (stableDays >= parameters.StableDays)
            {
                return new WaterSettlingResult(days, Converged: true);
            }

            previousClose = close;
        }

        return new WaterSettlingResult(parameters.MaxDays, Converged: false);
    }

    private static bool IsStable(long previousClose, long close, HydrologySettlementParameters parameters)
    {
        var variation = Math.Abs(close - previousClose);

        // Under the larger of the two is under either of them.
        return IsUnder(variation, parameters.ThresholdFractionPerDay, close)
            || IsUnder(variation, parameters.MinThresholdM3PerDay, UnitsPerCubicMetre);
    }

    // Whether units < ratio x of, without rounding.
    private static bool IsUnder(long units, Ratio ratio, long of) =>
        (Int128)units * ratio.Denominator < (Int128)ratio.Numerator * of;
}
