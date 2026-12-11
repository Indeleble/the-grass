using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Saving;

/// <summary>A mod the game was played with. Its load order is its position in <see cref="SaveHeader.Mods"/>.</summary>
public sealed record SavedMod(string Id, string Version, ReadOnlyMemory<byte> Fingerprint);

/// <summary>The version of one schema of <c>data/</c>.</summary>
public sealed record SavedSchemaVersion(string Schema, int Version);

/// <summary>
/// What can be read of a save without touching the rest of it (ADR-0012 D3). It holds nothing that differs between
/// two saves of the same state: no date and nothing about the machine.
/// </summary>
public sealed record SaveHeader
{
    public required string GameVersion { get; init; }

    /// <summary>The normalised text of the seed.</summary>
    public required string SeedText { get; init; }

    public required int GeneratorVersion { get; init; }

    public required ulong ValleyHash { get; init; }

    public required int MapSideCells { get; init; }

    public required int ChunkSideCells { get; init; }

    public required int RandomVersion { get; init; }

    /// <summary>The roll purposes in use, each with its version.</summary>
    public required IReadOnlyList<string> RollPurposes { get; init; }

    public required int DetMathVersion { get; init; }

    public required string DataHash { get; init; }

    public required IReadOnlyList<SavedSchemaVersion> SchemaVersions { get; init; }

    public required IReadOnlyList<SavedMod> Mods { get; init; }

    /// <summary>The saved value rules over <c>data/</c>.</summary>
    public required int WorldStepSeconds { get; init; }

    /// <summary>The saved value rules over <c>data/</c>.</summary>
    public required int SubstepsPerNaturalDay { get; init; }

    /// <summary>R, the delay of the water. The saved value rules over <c>data/</c>.</summary>
    public required int WaterDelaySteps { get; init; }

    public required long Step { get; init; }

    public required bool Finished { get; init; }
}
