using System;
using System.IO;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Session;

/// <param name="Result">How the load ended.</param>
/// <param name="Session">The loaded game, or null if the load did not end well.</param>
public sealed record SessionLoadResult(LoadResult Result, GameSession? Session);

/// <summary>Loads a saved game by mounting it with the root (ADR-0029 D2).</summary>
public static class SessionLoad
{
    /// <param name="request">
    /// What the host hands for the game of a header: its mods and the valley of its seed (ADR-0029 D2, D15).
    /// </param>
    public static SessionLoadResult Load(
        Stream save, Func<SaveHeader, SessionRequest> request, ContentAliasTable aliases) =>
        throw new NotImplementedException();
}
