using System.Collections.Generic;

namespace TheGrass.Simulation.Saving;

/// <summary>What a system may ask of the load that is importing it (ADR-0012, "Interfaces").</summary>
public interface ILoadContext
{
    /// <summary>The header of the save being loaded, whose parameters rule over <c>data/</c>.</summary>
    SaveHeader Header { get; }

    /// <summary>
    /// Maps a saved list of text ids of a content table to the load integers of this run, in the same order. A
    /// missing id fails the load (D11).
    /// </summary>
    int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds);
}
