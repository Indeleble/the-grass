using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The relief, occupancy and column lock of the cells of one chunk, row by row.</summary>
public sealed record ChunkGroundLayers(int[] Relief, byte[] Occupancy, byte[] ColumnLock);

/// <summary>The column of the cells of one chunk, laid out as it is published: one array per part of the column.
/// </summary>
public sealed record ChunkColumnLayers(
    byte[] TopSubstrate,
    int[] TopThickness,
    byte[] BottomSubstrate,
    int[] BottomTop,
    ushort[] FillCount,
    IReadOnlyList<ColumnFill[]> FillsByDepth);

/// <summary>A copy of the layers of one chunk of the tool's region.</summary>
public sealed class CapturedChunk
{
    public CapturedChunk(TerrainChunk chunk, ChunkGroundLayers ground, ChunkColumnLayers column)
    {
        Chunk = chunk;
    }

    public TerrainChunk Chunk { get; }
}

/// <summary>The immutable objects of the publication a capture refers to.</summary>
public sealed record CapturedObjects(PublishedRoadNetwork Roads, PublishedEarthworks Earthworks);

/// <summary>The world as one step published it, for a plan to be evaluated against (ADR-0016 D7).</summary>
public sealed class WorldCapture
{
    public WorldCapture(long step, GridShape shape, IEnumerable<CapturedChunk> chunks, CapturedObjects published)
    {
        (Step, Shape, Roads, Earthworks) = (step, shape, published.Roads, published.Earthworks);
    }

    public long Step { get; }

    public GridShape Shape { get; }

    public PublishedRoadNetwork Roads { get; }

    public PublishedEarthworks Earthworks { get; }

    public IReadOnlyList<CapturedChunk> Chunks => throw new NotImplementedException();

    public CapturedChunk Chunk(TerrainChunk chunk) => throw new NotImplementedException();
}
