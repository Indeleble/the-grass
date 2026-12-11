namespace TheGrass.Simulation.Saving;

/// <summary>
/// What the player chooses before entering a save that does not match what is installed (partida/opciones-y-mods,
/// rule 20). Answering false cancels the load, and nothing has been touched by then.
/// </summary>
public interface ILoadDecisions
{
    /// <summary>Whether to enter in spite of the differences of the mods.</summary>
    bool EnterWithModDifferences(ModSetReport report);

    /// <summary>Whether to enter, with the same mods, although the hash of <c>data/</c> is another one.</summary>
    bool EnterWithChangedData(string savedHash, string currentHash);
}
