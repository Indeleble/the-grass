using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// The effective elevation, surface plus the rise of an obstacle (ADR-0008 D6 and D7).
public class ObstacleRiseTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Surface = 100_000;
    private const int Rise = 30_000;

    private const byte Earth = 0;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static InitialTerrain Flat() => new()
    {
        Shape = Shape,
        SubstrateIds = ["substrate.earth"],
        Surface = Filled(Surface),
        ReferenceSurface = Filled(Surface),
        TopLayerSubstrate = Filled(Earth),
        BottomSubstrate = Filled(Earth),
        BottomTop = Filled(97_000),
        Occupancy = Filled((byte)0),
    };

    private static CellThickness On(int cell, int units) => new(new CellIndex(cell), units);

    private static TerrainEdit Raise(params CellThickness[] cells) => TerrainEdit.ObstacleRise(cells);

    private static void Applied(TerrainGrid grid, TerrainEdit edit)
    {
        var editor = new TerrainEditor(grid);

        Assert.True(editor.CanApply(edit, out var reason));
        Assert.Equal(ReasonCode.None, reason);
        Assert.Empty(editor.Apply(edit));
    }

    private static CellIndex[] Published(TerrainGrid grid, long step)
    {
        var context = default(StepContext) with { Step = step };
        grid.ChangeRecorder.Run(in context);

        return grid.ChangeRecorder.Changes.ChangedCells.ToArray();
    }

    private static List<ObstacleRiseRow> RowsOf(TerrainGrid grid, int chunk)
    {
        var rows = new List<ObstacleRiseRow>();
        foreach (var row in grid.ObstacleRises(new TerrainChunk(chunk)))
        {
            rows.Add(row);
        }

        return rows;
    }

    private static ObstacleRiseRow Row(int cell, int rise) => new(new CellIndex(cell), rise);

    [Fact]
    public void Effective_ACellWithoutARise_IsItsSurface()
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Raise(On(6, Rise)));

        Assert.Equal(grid.Surface(new CellIndex(5)), grid.Effective(new CellIndex(5)));
        Assert.Equal(grid.Surface(new CellIndex(7)), grid.Effective(new CellIndex(7)));
    }

    [Fact]
    public void Apply_ARise_LiftsTheEffectiveElevationAndNotTheSurface()
    {
        var grid = new TerrainGrid(Flat());

        Applied(grid, Raise(On(6, Rise)));

        var cell = new CellIndex(6);
        Assert.Equal(new Elevation(Surface + Rise), grid.Effective(cell));
        Assert.Equal(new Elevation(Surface), grid.Surface(cell));
        Assert.Equal(0, grid.Column(cell).FillCount);
        Assert.Equal([Row(6, Rise)], RowsOf(grid, 0));
        Assert.Equal([cell], Published(grid, 3));
        Assert.Equal(3, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Relief));
        Assert.Equal(0, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Column));
    }

    [Fact]
    public void Apply_ARiseOfZero_RemovesTheRowAndPublishesTheCell()
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Raise(On(6, Rise)));
        Published(grid, 1);

        Applied(grid, Raise(On(6, 0)));

        Assert.Equal(new Elevation(Surface), grid.Effective(new CellIndex(6)));
        Assert.Empty(RowsOf(grid, 0));
        Assert.Equal([new CellIndex(6)], Published(grid, 2));
    }

    [Fact]
    public void Apply_AnotherRise_ReplacesTheOneThere()
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Raise(On(6, Rise)));

        Applied(grid, Raise(On(6, 5)));

        Assert.Equal(new Elevation(Surface + 5), grid.Effective(new CellIndex(6)));
        Assert.Equal([Row(6, 5)], RowsOf(grid, 0));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(Rise, Rise)]
    public void Apply_ARiseThatChangesNothing_PublishesNothing(int before, int after)
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Raise(On(6, before)));
        Published(grid, 1);

        Applied(grid, Raise(On(6, after)));

        Assert.Empty(Published(grid, 2));
    }

    [Fact]
    public void ObstacleRises_AfterRisesInAnyOrder_ListsThoseOfTheChunkByCell()
    {
        var grid = new TerrainGrid(Flat());

        Applied(grid, Raise(On(40, 4), On(16, 2), On(1, 1)));
        Applied(grid, Raise(On(0, 7), On(33, 3)));

        Assert.Equal([Row(0, 7), Row(1, 1), Row(33, 3), Row(40, 4)], RowsOf(grid, 0));
        Assert.Equal([Row(16, 2)], RowsOf(grid, 1));
        Assert.Empty(RowsOf(grid, 3));
    }

    [Fact]
    public void Apply_ADigUnderARise_LowersTheEffectiveElevationWithIt()
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Raise(On(6, Rise)));

        new TerrainEditor(grid).Apply(TerrainEdit.Excavation(new[] { On(6, 400) }));

        Assert.Equal(new Elevation(Surface - 400 + Rise), grid.Effective(new CellIndex(6)));
    }

    [Fact]
    public void CanApply_ANegativeRise_IsRefused()
    {
        var editor = new TerrainEditor(new TerrainGrid(Flat()));

        Assert.False(editor.CanApply(Raise(On(6, -1)), out var reason));
        Assert.Equal(TerrainEditReasons.RiseNegative, reason);
    }

    [Fact]
    public void CanApply_ARiseOffTheMap_IsRefused()
    {
        var editor = new TerrainEditor(new TerrainGrid(Flat()));

        Assert.False(editor.CanApply(Raise(On(Cells, 1)), out var reason));
        Assert.Equal(TerrainEditReasons.OffMap, reason);
    }

    [Theory]
    [InlineData(int.MaxValue - Surface, true)]
    [InlineData(int.MaxValue - Surface + 1, false)]
    public void CanApply_ARiseAtTheLimitOfTheElevations_RefusesOnlyWhatDoesNotFit(int rise, bool fits)
    {
        var editor = new TerrainEditor(new TerrainGrid(Flat()));

        Assert.Equal(fits, editor.CanApply(Raise(On(6, rise)), out var reason));
        Assert.Equal(fits ? ReasonCode.None : TerrainEditReasons.ElevationOutOfRange, reason);
    }

    // The effective elevation has to fit as well as the surface.
    [Theory]
    [InlineData(int.MaxValue - Surface - Rise, true)]
    [InlineData(int.MaxValue - Surface - Rise + 1, false)]
    public void CanApply_AFillUnderARise_CountsTheRise(int units, bool fits)
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Raise(On(6, Rise)));

        var fill = TerrainEdit.Fill(new[] { On(6, units) }, Earth, false);

        Assert.Equal(fits, new TerrainEditor(grid).CanApply(fill, out _));
    }
}
