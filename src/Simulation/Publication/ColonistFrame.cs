using System;
using System.Diagnostics.CodeAnalysis;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Publication;

[Flags]
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "ADR-0010 names it in its interfaces.")]
public enum ColonistFrameFlags
{
    None = 0,

    /// <summary>Placed or entering a building: the view must not interpolate it.</summary>
    Jump = 1,
}

/// <summary>A living settler in a publication.</summary>
/// <param name="PathStart">First of its vertices in the path vertices of the publication.</param>
/// <param name="PathCount">How many they are.</param>
public readonly record struct ColonistFrame(SettlerId Id, int PathStart, byte PathCount, ColonistFrameFlags Flags);
