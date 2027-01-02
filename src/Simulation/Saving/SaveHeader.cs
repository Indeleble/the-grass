using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TheGrass.Simulation.Saving;

/// <summary>A mod the game was played with. Its load order is its position in <see cref="SaveHeader.Mods"/>.</summary>
public sealed partial record SavedMod(string Id, string Version, ReadOnlyMemory<byte> Fingerprint)
{
    /// <summary>What is wrong with the id or the version of a mod (ADR-0021 D4), or null.</summary>
    internal static string? FormError(string id, string version)
    {
        if (!IdForm().IsMatch(id))
        {
            return $"The mod id '{id}' is not made of lower case ASCII letters, digits and '_'.";
        }

        return VersionForm().IsMatch(version)
            ? null
            : $"The version '{version}' of mod '{id}' is not MAJOR.MINOR.PATCH.";
    }

    [GeneratedRegex(@"\A[a-z0-9_]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdForm();

    // No leading zeros, so that two majors are the same only if their texts are.
    [GeneratedRegex(@"\A(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\z", RegexOptions.CultureInvariant)]
    private static partial Regex VersionForm();
}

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

    /// <summary>Whether the river of the game brings water.</summary>
    public required bool River { get; init; }

    /// <summary>The systems a neutral stood for; written in ordinal order.</summary>
    public required IReadOnlyList<string> AbsentSystems { get; init; }

    /// <summary>This header with the step and the mark of a finished game of a state that has been taken.</summary>
    public SaveHeader StampedWith(StateSectionSet state) => this with { Step = state.Step, Finished = state.Finished };
}
