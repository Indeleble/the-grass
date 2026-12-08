using System;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Whether the colony is extinct (ciclo-de-vida, rule 23).</summary>
public sealed class ExtinctionState(SettlerTable settlers)
{
    public bool IsExtinct => throw new NotImplementedException($"{settlers}");
}
