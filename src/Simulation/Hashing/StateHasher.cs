using System;
using System.Collections.Generic;
using System.Linq;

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
    private readonly (string Id, IHashableState State)[] _systems;
    private readonly CanonicalWriter _writer = new();

    /// <summary>Takes the systems in any order; their ids must be non-empty and unique.</summary>
    public StateHasher(IEnumerable<IHashableState> systems) => _systems = SortById(systems);

    public StateHash Compute()
    {
        var hashes = new SystemHash[_systems.Length];
        for (var i = 0; i < _systems.Length; i++)
        {
            _writer.Reset();
            _systems[i].State.WriteState(_writer);
            hashes[i] = new SystemHash(_systems[i].Id, _writer.ComputeHash());
        }

        return new StateHash(Combine(hashes), Array.AsReadOnly(hashes));
    }

    private static (string Id, IHashableState State)[] SortById(IEnumerable<IHashableState> systems)
    {
        var sorted = systems.Select(system => (Id: system.SystemId, State: system)).ToArray();
        foreach (var (id, _) in sorted)
        {
            ArgumentException.ThrowIfNullOrEmpty(id, nameof(systems));
        }

        Array.Sort(sorted, (left, right) => string.CompareOrdinal(left.Id, right.Id));
        for (var i = 1; i < sorted.Length; i++)
        {
            if (string.Equals(sorted[i - 1].Id, sorted[i].Id, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Repeated system id '{sorted[i].Id}'.");
            }
        }

        return sorted;
    }

    private ulong Combine(SystemHash[] hashes)
    {
        _writer.Reset();
        _writer.WriteCount(hashes.Length);
        foreach (var (id, hash) in hashes)
        {
            _writer.Write(id);
            _writer.Write(unchecked((long)hash));
        }

        return _writer.ComputeHash();
    }
}
