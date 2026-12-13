using System.Linq;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Where the river comes in and goes out, handed over with the terrain (hydrology rules 2 and 13).</summary>
public sealed class RiverCellsHandOffTests
{
    private static ValleyContent Valley => TerrainHandOffTests.Valley.Value;

    [Fact]
    public void RiverCells_AreThoseOfTheStaticWaterMapInTheSameOrder()
    {
        var terrain = TerrainHandOff.Of(Valley);

        Assert.Equal(Valley.Water.Entries, terrain.RiverInlets.Select(cell => cell.Value));
        Assert.Equal(Valley.Water.Exits, terrain.RiverOutlets.Select(cell => cell.Value));
    }

    [Fact]
    public void RiverCells_AreOnTheEdgeAndNoneIsBothInletAndOutlet()
    {
        var terrain = TerrainHandOff.Of(Valley);
        var cells = terrain.RiverInlets.Concat(terrain.RiverOutlets).ToList();
        var (width, height) = (terrain.Shape.WidthCells, terrain.Shape.HeightCells);

        Assert.NotEmpty(terrain.RiverInlets);
        Assert.NotEmpty(terrain.RiverOutlets);
        Assert.Equal(cells.Count, cells.Distinct().Count());
        Assert.All(cells, cell =>
        {
            var (x, z) = (cell.Value % width, cell.Value / width);
            Assert.True(x == 0 || z == 0 || x == width - 1 || z == height - 1, $"Cell {cell.Value} is inland.");
        });
    }

    [Fact]
    public void RiverCells_MakeARiverBoundary()
    {
        var terrain = TerrainHandOff.Of(Valley);

        var boundary = new RiverBoundary(terrain.RiverInlets, terrain.RiverOutlets);

        Assert.Equal(terrain.RiverOutlets, boundary.Outlets);
    }
}
