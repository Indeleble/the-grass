using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

// Firmas para el rojo de la historia 007.
#pragma warning disable CS9113, CA1822

/// <summary>The ditch of a cell (ADR-0020 D1): derived from its faces with channel, never state.</summary>
/// <param name="Floor">The lowest bed of its faces, as an absolute elevation in water units of depth.</param>
/// <param name="AreaCm2">Its surface in plan.</param>
internal readonly record struct DitchCell(long Floor, long AreaCm2);

/// <summary>The ditches of the map and the chunks that have one near.</summary>
/// <param name="bed">The effective bed of every cell, in water units of depth; its owner may edit it.</param>
/// <param name="channels">The channel of every face that has one; its owner edits it.</param>
internal sealed class DitchCells(GridShape shape, long[] bed, IReadOnlyDictionary<int, ChannelFace> channels)
{
    public bool TryGet(CellIndex cell, out DitchCell ditch)
    {
        ditch = default;

        return false;
    }

    public bool IsMarked(int chunk) => false;
}
