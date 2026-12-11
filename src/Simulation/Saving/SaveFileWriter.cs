using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>What goes into a save file.</summary>
public sealed record SaveFileContent
{
    public required SaveHeader Header { get; init; }

    /// <summary>The framed <c>metadata</c> block, which this layer does not interpret.</summary>
    public required ReadOnlyMemory<byte> Metadata { get; init; }

    public required IReadOnlyList<StateSection> StateSections { get; init; }

    /// <summary>The hash of the state at the boundary where the sections were taken.</summary>
    public required StateHash Hash { get; init; }

    public StateSection? CommandLog { get; init; }

    /// <summary>Bytes of the host, which the simulation does not interpret.</summary>
    public StateSection? Presentation { get; init; }
}

/// <summary>Writes a save in one pass, without seeking (ADR-0012 D4).</summary>
public static class SaveFileWriter
{
    public static void Write(Stream destination, SaveFileContent content) => throw new NotImplementedException();
}
