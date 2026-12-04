using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Hashing;

public readonly record struct SystemHash(string SystemId, ulong Hash);

/// <summary>Total hash and the hash of each system, in ordinal order of their ids.</summary>
public sealed class StateHash(ulong total, IReadOnlyList<SystemHash> systems)
{
    public ulong Total { get; } = total;

    public IReadOnlyList<SystemHash> Systems { get; } = systems;
}

/// <summary>Hashes each system apart and combines them into the total (ADR-0002 D11).</summary>
public sealed class StateHasher
{
    public StateHasher(IEnumerable<IHashableState> systems) => throw new NotImplementedException();

    public StateHash Compute() => throw new NotImplementedException();
}
