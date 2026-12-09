using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Where work and attributes read the work efficiency factor of a settler.</summary>
public interface IWorkEfficiencySource
{
    Ratio FactorOf(SettlerId settler);
}

/// <summary>The work efficiency factor of the needs of a settler (necesidades, F3).</summary>
public sealed class WorkEfficiency(NeedsDefinition needs)
{
    private static readonly Ratio One = new(1, 1);

    /// <param name="levels">The level of each need, by need id.</param>
    public Ratio FactorOf(ReadOnlySpan<Ratio> levels)
    {
        var factor = One;
        for (var id = 0; id < needs.Needs.Count; id++)
        {
            var need = needs.Needs[id];
            if (need.Kind == NeedKind.Level && levels[id] <= need.ShortageThreshold && need.ShortageFactor < factor)
            {
                factor = need.ShortageFactor;
            }
        }

        return factor;
    }
}
