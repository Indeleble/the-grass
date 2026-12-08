using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Whether the partner link of a living settler lets them pair (ciclo-de-vida, rules 13 and 14).</summary>
internal static class WidowhoodRule
{
    /// <summary>
    /// True with no partner, or when the partner died <paramref name="waitYears"/> or longer before
    /// <paramref name="counter"/>.
    /// </summary>
    // The link to a deceased partner stays on the sheet: the mourning is counted from that death.
    public static bool IsFreeToPair(SettlerTable settlers, SettlerId partner, Ratio counter, Ratio waitYears)
    {
        if (partner == default)
        {
            return true;
        }

        var record = settlers.Get(partner);
        return record.State == LifecycleState.Deceased
            && SettlerAge.YearsAt(counter, record.Death.Counter) >= waitYears;
    }
}
