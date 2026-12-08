using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Commands;

/// <summary>How many commands of one type, sent by one emitter, have been rejected.</summary>
public readonly record struct RejectionCount(string CommandTextId, CommandOrigin Origin, EmitterId Emitter, long Count);

/// <summary>
/// Diagnostic count of the rejected commands of systems and mods, by command type and emitter (ADR-0003 D5),
/// because a system that keeps being rejected is a defect. It is not state: it is neither saved nor hashed.
/// </summary>
public sealed class RejectionCounters
{
    private readonly Dictionary<(string TextId, CommandOrigin Origin, EmitterId Emitter), long> _counts = [];

    /// <summary>Only the entries with a rejection, ordered by type id, origin and emitter.</summary>
    public ImmutableArray<RejectionCount> Entries() =>
    [
        .. _counts
            .Select(pair => new RejectionCount(pair.Key.TextId, pair.Key.Origin, pair.Key.Emitter, pair.Value))
            .OrderBy(entry => entry.CommandTextId, StringComparer.Ordinal)
            .ThenBy(entry => entry.Origin)
            .ThenBy(entry => entry.Emitter.OrderIndex),
    ];

    // The player's rejections are not counted: they reach the player (ADR-0003 D5).
    internal void Record(string commandTextId, CommandTicket ticket)
    {
        if (ticket.Origin != CommandOrigin.Player)
        {
            CollectionsMarshal.GetValueRefOrAddDefault(
                _counts, (commandTextId, ticket.Origin, ticket.Emitter), out _)++;
        }
    }
}
