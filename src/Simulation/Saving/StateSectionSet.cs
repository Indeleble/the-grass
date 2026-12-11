using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Saving;

/// <summary>What one system exported, and with which version of its state.</summary>
public sealed record StateSection(string SystemId, int StateVersion, ReadOnlyMemory<byte> State);

/// <summary>
/// The state of a world at a step boundary: one section per system, in ordinal order of their ids (ADR-0012 D4).
/// </summary>
public sealed class StateSectionSet(long step, IReadOnlyList<StateSection> sections)
{
    public long Step { get; } = step;

    public IReadOnlyList<StateSection> Sections { get; } = sections;
}
