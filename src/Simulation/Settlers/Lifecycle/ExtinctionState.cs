namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// Whether the colony is extinct (ciclo-de-vida, rule 23). It is read from the sheets, so there is nothing of
/// its own to save or hash. Before the founders exist there is no colony to be extinct.
/// </summary>
public sealed class ExtinctionState(SettlerTable settlers)
{
    public bool IsExtinct => settlers.Count > 0 && settlers.AliveCount == 0;
}
