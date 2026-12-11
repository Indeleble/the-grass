using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// What the commands of a step changed in the terrain, each cell, face and chunk once and in canonical order
/// (ADR-0008 D7). Its spans are valid only during the step that published it.
/// </summary>
public sealed class TerrainChangeSet
{
    internal TerrainChangeSet()
    {
    }

    public long Step { get; internal set; }

    public ReadOnlySpan<CellIndex> ChangedCells => CollectionsMarshal.AsSpan(Cells);

    public ReadOnlySpan<FaceIndex> ChangedFaces => CollectionsMarshal.AsSpan(Faces);

    public ReadOnlySpan<TerrainChunk> TouchedChunks => CollectionsMarshal.AsSpan(Chunks);

    // Reused from step to step, so that publishing does not allocate.
    internal List<CellIndex> Cells { get; } = [];

    internal List<FaceIndex> Faces { get; } = [];

    internal List<TerrainChunk> Chunks { get; } = [];
}
