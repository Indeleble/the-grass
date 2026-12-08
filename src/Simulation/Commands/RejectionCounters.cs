using System;
using System.Collections.Immutable;

namespace TheGrass.Simulation.Commands;

/// <summary>How many commands of one type, sent by one emitter, have been rejected.</summary>
public readonly record struct RejectionCount(string CommandTextId, CommandOrigin Origin, EmitterId Emitter, long Count);

/// <summary>
/// Diagnostic count of the rejected commands of systems and mods, by command type and emitter (ADR-0003 D5).
/// It is not state: it is neither saved nor hashed.
/// </summary>
public sealed class RejectionCounters
{
    /// <summary>Only the entries with a rejection, ordered by type id, origin and emitter.</summary>
    public ImmutableArray<RejectionCount> Entries() => throw new NotImplementedException();
}
