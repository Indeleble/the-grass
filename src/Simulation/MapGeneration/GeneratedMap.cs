using System.Collections.Generic;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>Everything the generation exposes (ADR-0009 D11). Nobody changes it once handed over.</summary>
/// <param name="Skeleton">The axis, the channel, the wadis, the outcrops and the start point.</param>
/// <param name="Relief">Heights, forms of the valley and the correction log.</param>
/// <param name="SpeciesIds">The text IDs the species of the plants point into.</param>
internal sealed record ValleyContent(
    MapSkeleton Skeleton,
    MapRelief Relief,
    ColumnBase Column,
    StaticWaterMap Water,
    IReadOnlyList<GeneratedPlant> Plants,
    IReadOnlyList<string> SpeciesIds);

/// <summary>The immutable result of a generation. The settled water is not part of it.</summary>
public sealed class GeneratedMap
{
    /// <summary>
    /// Goes up with any change that alters the output with the same data (ADR-0009 D8): a save holds the seed and
    /// this number, never the valley.
    /// </summary>
    public const int GeneratorVersion = 3;

    internal GeneratedMap(WorldSeed seed, ValleyContent? content)
    {
        Seed = seed;
        Content = content;
        ValleyHash = content is null ? 0 : MapGeneration.ValleyHash.Of(content);
    }

    public WorldSeed Seed { get; }

    /// <summary>The hash of the valley (CA-01); 0 for a generator without all its phases, which tests build.</summary>
    public ulong ValleyHash { get; }

    internal ValleyContent? Content { get; }
}
