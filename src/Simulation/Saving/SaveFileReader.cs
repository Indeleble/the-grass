using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>Something the load goes on without.</summary>
public enum SaveWarning
{
    CommandLogLost,
    PresentationLost,
}

/// <summary>What was read from a save file.</summary>
public sealed record SaveFile
{
    public required SaveHeader Header { get; init; }

    public required ReadOnlyMemory<byte> Metadata { get; init; }

    public required IReadOnlyList<StateSection> StateSections { get; init; }

    public required StateHash Hash { get; init; }

    public StateSection? CommandLog { get; init; }

    public StateSection? Presentation { get; init; }

    public required IReadOnlyList<SaveWarning> Warnings { get; init; }
}

public static class SaveFileReader
{
    /// <summary>
    /// Reads a seekable stream that holds a save from its current position to its end. Throws
    /// <see cref="InvalidDataException"/> on a damaged or truncated file.
    /// </summary>
    public static SaveFile Read(Stream source) => throw new NotImplementedException();
}
