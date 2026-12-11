using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>One chunk made again, row by row, with the reference surface of F3.</summary>
internal sealed record RegeneratedChunk(int[] Heights, ValleyForm[] Forms, int[] Reference);

/// <summary>Makes any chunk again from the skeleton, its local phases and its rows of the log (ADR-0009 D8).</summary>
internal sealed class ChunkRegeneration(
    MapSkeleton skeleton, MapGenerationData data, IReliefNoise noise, IReadOnlyList<Correction> log)
{
    public RegeneratedChunk Compute(int chunk) =>
        throw new NotImplementedException($"{skeleton} {data.River.MapSizeM} {noise} {log.Count} {chunk}");
}
