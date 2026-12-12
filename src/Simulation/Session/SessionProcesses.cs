using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Session;

/// <summary>Steps 6 to 8 of ADR-0029 D3: the mods, the processes and the publication.</summary>
internal static class SessionProcesses
{
    public static void RequireAudit(
        IReadOnlyList<IHashableState> states, IReadOnlyList<IStepProcess> processes) =>
        throw new NotImplementedException();

    public static IReadOnlyList<string> AbsentSystems(SessionPorts ports, IReadOnlyList<IStepProcess> processes) =>
        throw new NotImplementedException();
}
