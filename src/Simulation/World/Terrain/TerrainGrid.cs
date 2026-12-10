using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The only owner of the layers of the terrain (ADR-0008 D8).</summary>
public sealed class TerrainGrid : ITerrainReader
{
    public TerrainGrid(InitialTerrain terrain) => throw new NotImplementedException();

    public GridShape Shape => throw new NotImplementedException();

    public Elevation Surface(CellIndex cell) => throw new NotImplementedException();

    public CellOccupancy Occupancy(CellIndex cell) => throw new NotImplementedException();

    public void CopyChunk<T>(TerrainChunk chunk, DenseLayer<T> layer, Span<T> destination)
        where T : unmanaged => throw new NotImplementedException();
}
