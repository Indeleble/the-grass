using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The cells of a chunk of the grid, row by row.</summary>
internal static class ChunkCells
{
    public static int FirstCellOf(this GridShape shape, int chunk)
    {
        var side = shape.ChunkSideCells;

        return (chunk / shape.ChunksX * side * shape.WidthCells) + (chunk % shape.ChunksX * side);
    }

    public static void ForEachCellOf(this GridShape shape, int chunk, Action<int> visit)
    {
        var side = shape.ChunkSideCells;
        var width = shape.WidthCells;
        var first = shape.FirstCellOf(chunk);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                visit(first + (row * width) + column);
            }
        }
    }
}
