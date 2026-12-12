using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Session;

/// <summary>Steps 4 and 5 of ADR-0029 D3: the states of the world and the events between systems.</summary>
internal static class SessionStates
{
    public static void RequireSavable(IReadOnlyList<IHashableState> states) =>
        throw new NotImplementedException();
}
