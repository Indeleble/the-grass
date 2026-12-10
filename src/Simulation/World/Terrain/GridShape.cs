using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.World.Terrain;

public sealed record GridShape
{
    public GridShape(int widthCells, int heightCells, int chunkSideCells)
    {
    }

    public int WidthCells => throw new NotImplementedException();

    public int HeightCells => throw new NotImplementedException();

    public int ChunkSideCells => throw new NotImplementedException();

    public int CellCount => throw new NotImplementedException();

    public int FaceCount => throw new NotImplementedException();

    public int ChunksX => throw new NotImplementedException();

    public int ChunksZ => throw new NotImplementedException();

    public int ChunkCount => throw new NotImplementedException();

    public CellIndex IndexOf(GridCell cell) => throw new NotImplementedException();

    public GridCell CellAt(CellIndex cell) => throw new NotImplementedException();

    public CellIndex CellContaining(Mm2 position) => throw new NotImplementedException();

    public FaceIndex EastFace(CellIndex cell) => throw new NotImplementedException();

    public FaceIndex SouthFace(CellIndex cell) => throw new NotImplementedException();

    public TerrainChunk ChunkOf(CellIndex cell) => throw new NotImplementedException();
}
