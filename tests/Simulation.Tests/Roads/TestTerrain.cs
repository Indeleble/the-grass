using System;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>A 256 m square of terrain given by the height of each cell centre, in tenths of a millimetre.</summary>
internal static class TestTerrain
{
    private const int Side = 128;
    private const int ChunkSide = 32;
    private const int CellMm = 2_000;
    private const int Depth = 100_000;

    public static ITerrainReader Flat { get; } = Of((_, _) => 0);

    /// <param name="heightAt">The height at a cell centre, from its position in millimetres.</param>
    public static ITerrainReader Of(Func<int, int, int> heightAt)
    {
        var shape = new GridShape(Side, Side, ChunkSide);
        var surface = Enumerable.Range(0, shape.CellCount)
            .Select(cell => heightAt((cell % Side * CellMm) + (CellMm / 2), (cell / Side * CellMm) + (CellMm / 2)))
            .ToArray();

        return new TerrainGrid(new InitialTerrain
        {
            Shape = shape,
            SubstrateIds = ["substrate.earth"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[shape.CellCount],
            BottomSubstrate = new byte[shape.CellCount],
            BottomTop = surface.Select(height => height - Depth).ToArray(),
            Occupancy = new byte[shape.CellCount],
        });
    }
}
