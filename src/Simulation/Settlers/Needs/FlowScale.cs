using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Scale k of what settlers take from the world (necesidades, rule 21).</summary>
public sealed class FlowScale(Ratio calendarFactor)
{
    public Ratio ToWorldFlow(Ratio natural) => throw new NotImplementedException($"{calendarFactor}");

    public Ratio ToNatural(Ratio worldFlow) => throw new NotImplementedException($"{calendarFactor}");
}
