using System;
using System.Threading;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The cells of one chunk, row by row. Heights in units of 0.1 mm (ADR-0008 D2).</summary>
internal sealed record ReliefCells(int[] Heights, ValleyForm[] Forms, byte[] Levels);

/// <summary>The relief of the whole map.</summary>
internal sealed record MapRelief(int SideCells, int[] Heights, ValleyForm[] Forms, byte[] Levels);

/// <summary>The relief of a chunk as a pure function of the skeleton and the data (ADR-0009 D1, D6).</summary>
internal sealed class ChunkRelief(MapSkeleton skeleton, MapGenerationData data)
{
    public const int ChunkSideCells = 16;

    public static int ChunkOf(int column, int row, int sideCells) => throw new NotImplementedException();

    public static int IndexInChunk(int column, int row) => throw new NotImplementedException();

    public static int CellOf(int chunk, int index, int sideCells) => throw new NotImplementedException();

    public ReliefCells Compute(int chunk) => throw new NotImplementedException($"{skeleton} {data}");
}

internal sealed class ReliefStep : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.Relief;

    public void Run(MapDraft draft, CancellationToken cancellation) => throw new NotImplementedException();
}
