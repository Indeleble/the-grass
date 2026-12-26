using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// Tells whether the skirt of the map, which copies the edge cells, has to be built again (ADR-0017 D6): when a relief
/// or substrate chunk that touches the edge of the map comes into the replica.
/// </summary>
public sealed class SkirtStaleness(TerrainHeightLayout layout)
{
    private readonly int _columns = layout.WidthCells / layout.ChunkSideCells;
    private readonly int _rows = layout.HeightCells / layout.ChunkSideCells;
    private bool _stale;

    /// <summary>Takes a chunk the replica received; it matches <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void Mark(LayerId layer, int chunkIndex)
    {
        if ((layer == ValleyTerrainFeed.ReliefLayer || layer == ValleyTerrainFeed.SubstrateLayer)
            && TouchesTheEdge(chunkIndex))
        {
            _stale = true;
        }
    }

    /// <returns>True when an edge chunk came in since the last call, which this one forgets.</returns>
    public bool TakeStale()
    {
        var stale = _stale;
        _stale = false;
        return stale;
    }

    private bool TouchesTheEdge(int chunkIndex)
    {
        var (row, column) = (chunkIndex / _columns, chunkIndex % _columns);
        return column == 0 || column == _columns - 1 || row == 0 || row == _rows - 1;
    }
}
