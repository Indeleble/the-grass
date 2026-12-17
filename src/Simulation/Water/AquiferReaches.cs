#pragma warning disable CA1822 // Signatures only, for the failing tests.
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

public sealed class AquiferReaches
{
    public AquiferReaches(
        GridShape shape, IReadOnlyList<Mm2> centreLine, IReadOnlyList<CellIndex> channelCells, double zoneLengthM)
    {
    }

    public int Count => 0;

    public int ReachOf(CellIndex cell) => -1;

    public int CellCountOf(int reach) => 0;

    public IReadOnlyList<CellIndex> ChannelCellsOf(int reach) => [];
}
