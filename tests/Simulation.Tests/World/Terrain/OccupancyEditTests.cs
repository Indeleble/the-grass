using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// Closing cells to walking and opening them again (ADR-0008 D8 and D9).
public class OccupancyEditTests
{
    private const int ChunkSide = 16;
    private const int Cells = ChunkSide * ChunkSide;
    private const int Surface = 100_000;

    private const int Free = 20;
    private const int Sown = 21;
    private const int Ditch = 22;
    private const int Untouched = 23;

    private const CellOccupancy OtherBits = CellOccupancy.NoSowing | CellOccupancy.NoBuilding;

    private static readonly GridShape Shape = new(ChunkSide, ChunkSide, ChunkSide);

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static TerrainGrid Grid()
    {
        var occupancy = Filled((byte)0);
        occupancy[Sown] = (byte)OtherBits;
        occupancy[Ditch] = (byte)CellOccupancy.ChannelCell;

        return new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["substrate.top"],
            Surface = Filled(Surface),
            ReferenceSurface = Filled(Surface),
            TopLayerSubstrate = Filled((byte)0),
            BottomSubstrate = Filled((byte)0),
            BottomTop = Filled(Surface - 1_000),
            Occupancy = occupancy,
        });
    }

    private static CellIndex[] At(params int[] cells) => cells.Select(cell => new CellIndex(cell)).ToArray();

    private static TerrainEdit Close(params int[] cells) => TerrainEdit.CloseToWalking(At(cells));

    private static TerrainEdit Open(params int[] cells) => TerrainEdit.OpenToWalking(At(cells));

    private static void Applied(TerrainGrid grid, TerrainEdit edit)
    {
        var editor = new TerrainEditor(grid);

        Assert.True(editor.CanApply(edit, out var reason));
        Assert.Equal(ReasonCode.None, reason);
        Assert.Empty(editor.Apply(edit));
    }

    private static CellOccupancy Of(TerrainGrid grid, int cell) => grid.Occupancy(new CellIndex(cell));

    private static TerrainChangeSet Publish(TerrainGrid grid, long step)
    {
        var context = default(StepContext) with { Step = step };
        grid.ChangeRecorder.Run(in context);

        return grid.ChangeRecorder.Changes;
    }

    private static long OccupancyVersion(TerrainGrid grid) =>
        grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Occupancy);

    [Fact]
    public void Apply_AClosure_AddsNoWalkingAndKeepsTheOtherBits()
    {
        var grid = Grid();

        Applied(grid, Close(Sown, Free, Ditch));

        Assert.Equal(CellOccupancy.NoWalking, Of(grid, Free));
        Assert.Equal(OtherBits | CellOccupancy.NoWalking, Of(grid, Sown));
        Assert.Equal(CellOccupancy.ChannelCell | CellOccupancy.NoWalking, Of(grid, Ditch));
        Assert.Equal(CellOccupancy.None, Of(grid, Untouched));
    }

    [Fact]
    public void Apply_AnOpening_RemovesOnlyNoWalking()
    {
        var grid = Grid();
        Applied(grid, Close(Free, Sown, Ditch, Untouched));

        Applied(grid, Open(Ditch, Free, Sown));

        Assert.Equal(CellOccupancy.None, Of(grid, Free));
        Assert.Equal(OtherBits, Of(grid, Sown));
        Assert.Equal(CellOccupancy.ChannelCell, Of(grid, Ditch));
        Assert.Equal(CellOccupancy.NoWalking, Of(grid, Untouched));
    }

    [Theory]
    [InlineData(Cells)]
    [InlineData(int.MaxValue)]
    public void CanApply_ACellOffTheMap_RefusesTheWholeEdit(int cell)
    {
        var grid = Grid();
        Applied(grid, Close(Free));
        var editor = new TerrainEditor(grid);

        Assert.False(editor.CanApply(Close(Sown, cell), out var closing));
        Assert.False(editor.CanApply(Open(Free, cell), out var opening));

        Assert.Equal(TerrainEditReasons.OffMap, closing);
        Assert.Equal(TerrainEditReasons.OffMap, opening);
        Assert.Equal(CellOccupancy.NoWalking, Of(grid, Free));
        Assert.Equal(OtherBits, Of(grid, Sown));
    }

    [Fact]
    public void CanApply_ARepeatedCell_RefusesTheWholeEdit()
    {
        var grid = Grid();
        var editor = new TerrainEditor(grid);

        Assert.False(editor.CanApply(Close(Sown, Free, Sown), out var closing));
        Assert.False(editor.CanApply(Open(Sown, Free, Sown), out var opening));

        Assert.Equal(TerrainEditReasons.RepeatedCell, closing);
        Assert.Equal(TerrainEditReasons.RepeatedCell, opening);
        Assert.Equal(CellOccupancy.None, Of(grid, Free));
    }

    [Fact]
    public void Apply_ClosingAndOpening_LeavesTheChannelBitAsTheChannelsPutIt()
    {
        var grid = Grid();

        Applied(grid, Close(Free, Ditch));
        Applied(grid, Open(Free, Ditch));

        Assert.False(Of(grid, Free).HasFlag(CellOccupancy.ChannelCell));
        Assert.True(Of(grid, Ditch).HasFlag(CellOccupancy.ChannelCell));
    }

    [Fact]
    public void Apply_AClosure_NotesOnlyTheOccupancyOfItsChunk()
    {
        var grid = Grid();

        Applied(grid, Close(Free));

        var changes = Publish(grid, 3);
        Assert.Empty(changes.ChangedCells.ToArray());
        Assert.Equal(3, OccupancyVersion(grid));
        Assert.Equal(0, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Relief));
        Assert.Equal(0, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Column));
    }

    [Fact]
    public void Apply_TheSameEditTwice_NotesNothingTheSecondTime()
    {
        var grid = Grid();
        Applied(grid, Close(Free));
        Publish(grid, 1);

        Applied(grid, Close(Free));
        Applied(grid, Open(Untouched));

        Assert.Empty(Publish(grid, 2).TouchedChunks.ToArray());
        Assert.Equal(1, OccupancyVersion(grid));
    }
}
