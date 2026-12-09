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
    /// <param name="levels">The level of each need, by need id.</param>
    public Ratio FactorOf(ReadOnlySpan<Ratio> levels) => throw new NotImplementedException(needs.ToString());
}
