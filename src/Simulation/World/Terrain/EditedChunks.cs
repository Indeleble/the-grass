using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The chunks whose surface is no longer the one generation left, which a save has to hold
/// (ADR-0008 D10). It is saved, but it is not hashed.</summary>
internal sealed class EditedChunks(int chunkCount)
{
    private readonly bool[] _edited = new bool[chunkCount];
    private int _count;

    public bool Any => _count > 0;

    public void Mark(TerrainChunk chunk)
    {
        if (!_edited[chunk.Value])
        {
            _edited[chunk.Value] = true;
            _count++;
        }
    }

    /// <summary>The marked chunks, ascending.</summary>
    public int[] ToArray()
    {
        var chunks = new int[_count];
        var next = 0;
        for (var chunk = 0; next < chunks.Length; chunk++)
        {
            if (_edited[chunk])
            {
                chunks[next++] = chunk;
            }
        }

        return chunks;
    }
}
