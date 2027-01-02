using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>What a trace of a ditch takes of the terrain (ADR-0016 D5 and ADR-0020 D2).</summary>
internal static class ChannelResolve
{
    /// <summary>The cell the chain of a polyline starts from. A vertex on a grid line belongs to the cell the line
    /// leaves by, as in <see cref="ChannelWalker"/>.</summary>
    /// <param name="polyline">Inside the map and with a length.</param>
    internal static CellIndex StartCellOf(List<Mm2> polyline, int cellsX)
    {
        var from = polyline[0];
        var to = polyline.Find(vertex => vertex != from);

        return new CellIndex((LeadingCell(from.Z, to.Z) * cellsX) + LeadingCell(from.X, to.X));
    }

    private static int LeadingCell(int from, int to) => (to < from ? from - 1 : from) / GridResolve.CellSizeMm;
}
