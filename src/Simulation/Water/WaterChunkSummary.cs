using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

public readonly record struct ChunkWater(
    int MaxDepthTenthsOfMillimetre, long VolumeUnits, int WetCells, Elevation MaxSurface);

public sealed class WaterChunkSummary
{
    public WaterChunkSummary(long step, IReadOnlyList<ChunkWater> chunks)
    {
    }

    public long Step => throw new NotImplementedException();

    public int ChunkCount => throw new NotImplementedException();

    public ChunkWater At(TerrainChunk chunk) => throw new NotImplementedException();
}
