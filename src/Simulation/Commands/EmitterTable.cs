using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// The emitters of a game: each system and each mod is numbered by the ordinal order of its text id, never by
/// the order in which it was loaded (ADR-0003 D4). Systems and mods are numbered apart, so that a mod never
/// moves a system. The player is a single emitter and is not listed.
/// </summary>
public sealed class EmitterTable
{
    private readonly ImmutableArray<string> _systemIds;
    private readonly ImmutableArray<string> _modIds;

    /// <summary>
    /// Throws <see cref="ArgumentException"/> on an empty id and <see cref="InvalidOperationException"/> on an
    /// id repeated among the systems or among the mods.
    /// </summary>
    public EmitterTable(IEnumerable<string> systemIds, IEnumerable<string> modIds)
    {
        _systemIds = InOrdinalOrder(systemIds, "System");
        _modIds = InOrdinalOrder(modIds, "Mod");
    }

    public EmitterId OfSystem(string textId) => Find(_systemIds, textId, "System");

    public EmitterId OfMod(string textId) => Find(_modIds, textId, "Mod");

    private static ImmutableArray<string> InOrdinalOrder(IEnumerable<string> textIds, string kind)
    {
        var sorted = textIds.ToImmutableArray().Sort(StringComparer.Ordinal);
        for (var index = 0; index < sorted.Length; index++)
        {
            if (string.IsNullOrEmpty(sorted[index]))
            {
                throw new ArgumentException($"{kind} emitter id is empty.", nameof(textIds));
            }

            if (index > 0 && string.Equals(sorted[index - 1], sorted[index], StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"{kind} emitter '{sorted[index]}' is listed twice.");
            }
        }

        return sorted;
    }

    private static EmitterId Find(ImmutableArray<string> sorted, string textId, string kind)
    {
        var index = sorted.BinarySearch(textId, StringComparer.Ordinal);
        return index >= 0
            ? new EmitterId(index)
            : throw new KeyNotFoundException($"{kind} emitter '{textId}' is not listed.");
    }
}
