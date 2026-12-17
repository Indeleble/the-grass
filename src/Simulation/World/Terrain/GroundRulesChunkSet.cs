using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The occupancy and the channel lock of the chunks of the tool's region, laid out for publication (ADR-0016 D8). The
/// lock is published already derived, so the view needs no table of channels.
/// </summary>
internal sealed class GroundRulesChunkSet
{
    private const long NotSent = -1;

    private readonly ITerrainReader _terrain;
    private readonly byte[] _values = new byte[ChunkDeltaSet.ValuesPerChunk];

    // The version last sent of each layer for each chunk, or NotSent. The two change on their own.
    private readonly long[] _occupancySent;
    private readonly long[] _lockSent;

    public GroundRulesChunkSet(ITerrainReader terrain)
    {
        _terrain = terrain;
        _occupancySent = new long[terrain.Shape.ChunkCount];
        _lockSent = new long[terrain.Shape.ChunkCount];
        Array.Fill(_occupancySent, NotSent);
        Array.Fill(_lockSent, NotSent);
    }

    public void Forget(TerrainChunk chunk)
    {
        _occupancySent[chunk.Value] = NotSent;
        _lockSent[chunk.Value] = NotSent;
    }

    public void WriteWhatChanged(TerrainChunk chunk, PublicationWriter writer)
    {
        var occupancyVersion = _terrain.ChunkVersion(chunk, TerrainLayerGroup.Occupancy);
        if (occupancyVersion != _occupancySent[chunk.Value])
        {
            _terrain.CopyChunk(chunk, TerrainLayers.Occupancy, _values);
            writer.AddRegionChunk<byte>(TerrainViewLayers.Occupancy, chunk.Value, occupancyVersion, _values);
            _occupancySent[chunk.Value] = occupancyVersion;
        }

        var lockVersion = LockVersionOf(chunk);
        if (lockVersion != _lockSent[chunk.Value])
        {
            ReadLocks(chunk);
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnLock, chunk.Value, lockVersion, _values);
            _lockSent[chunk.Value] = lockVersion;
        }
    }

    // A change of channel marks only the chunk of the cell that owns the face, and the cells of a chunk are also
    // locked by the east faces of its western neighbour and the south faces of its northern one.
    private long LockVersionOf(TerrainChunk chunk)
    {
        var chunksPerRow = _terrain.Shape.WidthCells / _terrain.Shape.ChunkSideCells;
        var version = FacesVersionOf(chunk.Value);
        if (chunk.Value % chunksPerRow > 0)
        {
            version = Math.Max(version, FacesVersionOf(chunk.Value - 1));
        }

        if (chunk.Value >= chunksPerRow)
        {
            version = Math.Max(version, FacesVersionOf(chunk.Value - chunksPerRow));
        }

        return version;
    }

    private long FacesVersionOf(int chunk) => _terrain.ChunkVersion(new TerrainChunk(chunk), TerrainLayerGroup.Faces);

    private void ReadLocks(TerrainChunk chunk)
    {
        var side = _terrain.Shape.ChunkSideCells;
        var firstCell = ChunkCells.FirstOf(_terrain.Shape, chunk);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                var cell = new CellIndex(firstCell + (row * _terrain.Shape.WidthCells) + column);
                _values[(row * side) + column] = _terrain.IsColumnLocked(cell) ? (byte)1 : (byte)0;
            }
        }
    }
}
