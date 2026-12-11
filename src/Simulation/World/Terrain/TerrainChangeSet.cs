using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>What the commands of a step changed in the terrain (ADR-0008 D7).</summary>
public sealed class TerrainChangeSet
{
    internal TerrainChangeSet()
    {
    }

    public long Step => throw new NotImplementedException();

    public ReadOnlySpan<CellIndex> ChangedCells => throw new NotImplementedException();

    public ReadOnlySpan<FaceIndex> ChangedFaces => throw new NotImplementedException();

    public ReadOnlySpan<TerrainChunk> TouchedChunks => throw new NotImplementedException();
}
