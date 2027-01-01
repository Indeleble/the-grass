using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// Channels by face, the cell each one takes up and the locked columns (ADR-0008 D4, ADR-0020 D1).
public class FaceChannelTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Surface = 100_000;

    private const byte Earth = 0;

    // A cell away from every edge and from every chunk border, and its four neighbours.
    private const int Middle = (5 * MapSide) + 5;
    private const int East = Middle + 1;
    private const int West = Middle - 1;
    private const int South = Middle + MapSide;
    private const int North = Middle - MapSide;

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

    private static FaceIndex EastOf(int cell) => Shape.EastFace(new CellIndex(cell));

    private static FaceIndex SouthOf(int cell) => Shape.SouthFace(new CellIndex(cell));

    private static FaceChannelRow Channel(FaceIndex face, ushort opening = 1000) =>
        new(face, WidthCm: 40, BedUnits: 3_000, LengthMm: 2_000, opening, IsConduit: false);

    private static FaceChannelRow Intake(FaceIndex face) => Channel(face) with { IsIntake = true };

    private static TerrainEdit Put(params FaceChannelRow[] channels) => TerrainEdit.ChannelPlacement(channels);

    private static TerrainEdit Remove(params FaceIndex[] faces) => TerrainEdit.ChannelRemoval(faces);

    private static void Applied(TerrainGrid grid, TerrainEdit edit)
    {
        var editor = new TerrainEditor(grid);

        Assert.True(editor.CanApply(edit, out var reason));
        Assert.Equal(ReasonCode.None, reason);
        Assert.Empty(editor.Apply(edit));
    }

    private static TerrainChangeSet Publish(TerrainGrid grid, long step)
    {
        var context = default(StepContext) with { Step = step };
        grid.ChangeRecorder.Run(in context);

        return grid.ChangeRecorder.Changes;
    }

    private static bool IsOccupied(TerrainGrid grid, int cell) =>
        grid.Occupancy(new CellIndex(cell)).HasFlag(CellOccupancy.ChannelCell);

    private static int[] OccupiedCells(TerrainGrid grid) =>
        Enumerable.Range(0, Cells).Where(cell => IsOccupied(grid, cell)).ToArray();

    private static int[] LockedCells(TerrainGrid grid) =>
        Enumerable.Range(0, Cells).Where(cell => grid.IsColumnLocked(new CellIndex(cell))).ToArray();

    private static List<FaceChannelRow> RowsOf(TerrainGrid grid, int chunk)
    {
        var rows = new List<FaceChannelRow>();
        foreach (var row in grid.Channels(new TerrainChunk(chunk)))
        {
            rows.Add(row);
        }

        return rows;
    }

    [Fact]
    public void Apply_AChannel_IsReadWithItsFieldsAndPublishesItsFace()
    {
        var grid = new TerrainGrid(Flat());
        var channel = new FaceChannelRow(EastOf(Middle), 60, -1_500, 2_100, 250, IsConduit: true);

        Applied(grid, Put(channel));

        Assert.True(grid.TryGetChannel(EastOf(Middle), out var read));
        Assert.Equal(channel, read);
        var changes = Publish(grid, 4);
        Assert.Equal([EastOf(Middle)], changes.ChangedFaces.ToArray());
        Assert.Empty(changes.ChangedCells.ToArray());
        Assert.Equal(4, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Faces));
        Assert.Equal(4, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Occupancy));
        Assert.Equal(0, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Relief));
        Assert.Equal(0, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Column));
    }

    [Fact]
    public void Apply_ARemoval_PublishesTheFaceWithoutAChannel()
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Put(Channel(EastOf(Middle))));
        Publish(grid, 1);

        Applied(grid, Remove(EastOf(Middle)));

        Assert.False(grid.TryGetChannel(EastOf(Middle), out _));
        Assert.Empty(RowsOf(grid, 0));
        Assert.Equal([EastOf(Middle)], Publish(grid, 2).ChangedFaces.ToArray());
        Assert.Empty(OccupiedCells(grid));
        Assert.Empty(LockedCells(grid));
    }

    [Theory]
    [InlineData(true, -1, East)]
    [InlineData(true, 0, Middle)]
    [InlineData(true, 1, Middle)]
    [InlineData(false, -1, South)]
    [InlineData(false, 0, Middle)]
    [InlineData(false, 1, Middle)]
    public void Apply_AChannel_TakesUpTheLowerCellAndOnATieThatOfTheLowerIndex(
        bool eastFace, int neighbourOffset, int occupied)
    {
        var surfaces = Filled(Surface);
        surfaces[eastFace ? East : South] = Surface + neighbourOffset;
        var grid = new TerrainGrid(Flat() with { Surface = surfaces });

        Applied(grid, Put(Channel(eastFace ? EastOf(Middle) : SouthOf(Middle))));

        Assert.Equal([occupied], OccupiedCells(grid));
    }

    // The lower cell of an intake is the hollow it takes water from, so the ditch takes up the one on land.
    [Theory]
    [InlineData(true, true, 950, 1_000, East)]
    [InlineData(true, true, 1_000, 950, Middle)]
    [InlineData(true, true, 999, 1_000, East)]
    [InlineData(true, false, 950, 1_000, South)]
    [InlineData(true, false, 1_000, 950, Middle)]
    [InlineData(false, true, 950, 1_000, Middle)]
    [InlineData(false, true, 1_000, 950, East)]
    public void Apply_AnIntake_TakesUpTheHigherCellAndLocksBoth(
        bool isIntake, bool eastFace, int first, int second, int occupied)
    {
        var other = eastFace ? East : South;
        var surfaces = Filled(Surface);
        surfaces[Middle] = Surface + first;
        surfaces[other] = Surface + second;
        var grid = new TerrainGrid(Flat() with { Surface = surfaces });
        var face = eastFace ? EastOf(Middle) : SouthOf(Middle);

        Applied(grid, Put(isIntake ? Intake(face) : Channel(face)));

        Assert.Equal([occupied], OccupiedCells(grid));
        Assert.Equal([Middle, other], LockedCells(grid));
    }

    [Fact]
    public void CanApply_AnIntakeBetweenCellsAtTheSameElevation_IsRefused()
    {
        AssertRefused(Put(Intake(EastOf(Middle))), TerrainEditReasons.InvalidChannel);
    }

    [Fact]
    public void Apply_RemovingAnIntake_FreesTheCellItTookUp()
    {
        var surfaces = Filled(Surface);
        surfaces[East] = Surface + 1;
        var grid = new TerrainGrid(Flat() with { Surface = surfaces });
        Applied(grid, Put(Intake(EastOf(Middle))));
        Assert.Equal([East], OccupiedCells(grid));

        Applied(grid, Remove(EastOf(Middle)));

        Assert.Empty(OccupiedCells(grid));
        Assert.Empty(LockedCells(grid));
    }

    // The mark alone moves the cell taken up, so it has to be noted as a change of occupancy.
    [Fact]
    public void Apply_MarkingAChannelAsAnIntake_MovesTheCellTakenUp()
    {
        var surfaces = Filled(Surface);
        surfaces[East] = Surface + 1;
        var grid = new TerrainGrid(Flat() with { Surface = surfaces });
        Applied(grid, Put(Channel(EastOf(Middle))));
        Publish(grid, 1);

        Applied(grid, Put(Intake(EastOf(Middle))));

        Assert.Equal([East], OccupiedCells(grid));
        Assert.Equal([EastOf(Middle)], Publish(grid, 2).ChangedFaces.ToArray());
        Assert.Equal(2, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Occupancy));
    }

    [Theory]
    [InlineData(East)]
    [InlineData(West)]
    [InlineData(South)]
    [InlineData(North)]
    public void IsColumnLocked_AChannelOnAnyOfItsFacesEvenShut_IsTrueAndRefusesDigAndFill(int neighbour)
    {
        var grid = new TerrainGrid(Flat());
        var owner = Math.Min(Middle, neighbour);
        var face = Math.Abs(Middle - neighbour) == 1 ? EastOf(owner) : SouthOf(owner);

        Applied(grid, Put(Channel(face, opening: 0)));

        Assert.Equal(new[] { Middle, neighbour }.Order(), LockedCells(grid));
        var editor = new TerrainEditor(grid);
        CellThickness[] cells = [new(new CellIndex(Middle), 100)];
        Assert.False(editor.CanApply(TerrainEdit.Excavation(cells), out var dig));
        Assert.False(editor.CanApply(TerrainEdit.Fill(cells, Earth, false), out var fill));
        Assert.Equal(TerrainEditReasons.CellBlocked, dig);
        Assert.Equal(TerrainEditReasons.CellBlocked, fill);
    }

    [Fact]
    public void Apply_RemovingOneOfTwoChannelsOfACell_KeepsItTakenUpAndLocked()
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Put(Channel(EastOf(Middle)), Channel(SouthOf(Middle))));

        Applied(grid, Remove(SouthOf(Middle)));

        Assert.Equal([Middle], OccupiedCells(grid));
        Assert.Equal([Middle, East], LockedCells(grid));
    }

    // Whatever the order of additions and removals, the derived state is that of the channels that are left.
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(23)]
    public void OccupancyAndLock_AfterAdditionsAndRemovalsInAnyOrder_MatchTheRebuiltOnes(int stride)
    {
        var surfaces = Enumerable.Range(0, Cells).Select(cell => Surface + (cell % 3)).ToArray();
        FaceIndex[] faces =
        [
            EastOf(Middle), SouthOf(Middle), EastOf(West), SouthOf(North), EastOf(East), SouthOf(East),
            EastOf(South), SouthOf(South), EastOf(North), SouthOf(West),
        ];
        var kept = faces.Where((_, index) => index % 2 == 0).ToArray();
        var incremental = new TerrainGrid(Flat() with { Surface = surfaces });
        var rebuilt = new TerrainGrid(Flat() with { Surface = surfaces });

        // The stride has no factor in common with the number of faces, so each is visited once.
        foreach (var index in Enumerable.Range(0, faces.Length))
        {
            Applied(incremental, Put(Channel(faces[index * stride % faces.Length])));
        }

        foreach (var index in Enumerable.Range(0, faces.Length))
        {
            var face = faces[index * stride % faces.Length];
            if (!kept.Contains(face))
            {
                Applied(incremental, Remove(face));
            }
        }

        Applied(rebuilt, Put(kept.Select(face => Channel(face)).ToArray()));

        Assert.NotEmpty(OccupiedCells(rebuilt));
        Assert.Equal(OccupiedCells(rebuilt), OccupiedCells(incremental));
        Assert.Equal(LockedCells(rebuilt), LockedCells(incremental));
    }

    [Fact]
    public void Channels_ListsThoseOwnedByTheCellsOfTheChunkByFace()
    {
        var grid = new TerrainGrid(Flat());

        Applied(grid, Put(Channel(SouthOf(40)), Channel(EastOf(16)), Channel(SouthOf(0)), Channel(EastOf(0))));

        Assert.Equal([EastOf(0), SouthOf(0), SouthOf(40)], RowsOf(grid, 0).Select(row => row.Face));
        Assert.Equal([EastOf(16)], RowsOf(grid, 1).Select(row => row.Face));
    }

    [Fact]
    public void Apply_TheSameChannelOrRemovingNone_PublishesNothing()
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Put(Channel(EastOf(Middle))));
        Publish(grid, 1);

        Applied(grid, Put(Channel(EastOf(Middle))));
        Applied(grid, Remove(SouthOf(Middle)));

        var changes = Publish(grid, 2);
        Assert.Empty(changes.ChangedFaces.ToArray());
        Assert.Empty(changes.TouchedChunks.ToArray());
    }

    [Fact]
    public void Apply_ANewOpening_PublishesTheFaceAndNotTheOccupancy()
    {
        var grid = new TerrainGrid(Flat());
        Applied(grid, Put(Channel(EastOf(Middle))));
        Publish(grid, 1);

        Applied(grid, Put(Channel(EastOf(Middle), opening: 0)));

        Assert.Equal([EastOf(Middle)], Publish(grid, 2).ChangedFaces.ToArray());
        Assert.Equal(1, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Occupancy));
        Assert.Equal(2, grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Faces));
    }

    private static void AssertRefused(TerrainEdit edit, ReasonCode expected)
    {
        var grid = new TerrainGrid(Flat());

        Assert.False(new TerrainEditor(grid).CanApply(edit, out var reason));
        Assert.Equal(expected, reason);
    }

    // The faces of the east and south edges of the map have a cell on one side only.
    [Theory]
    [InlineData((MapSide - 1) * 2)]
    [InlineData(((Cells - 1) * 2) + 1)]
    [InlineData(Cells * 2)]
    public void CanApply_AFaceWithoutTwoCells_IsRefused(int face)
    {
        AssertRefused(Put(Channel(new FaceIndex(face))), TerrainEditReasons.OffMap);
        AssertRefused(Remove(new FaceIndex(face)), TerrainEditReasons.OffMap);
    }

    [Fact]
    public void CanApply_ARepeatedFace_IsRefused()
    {
        AssertRefused(Put(Channel(EastOf(0)), Channel(EastOf(0), opening: 0)), TerrainEditReasons.RepeatedFace);
        AssertRefused(Remove(EastOf(0), EastOf(0)), TerrainEditReasons.RepeatedFace);
    }

    [Theory]
    [InlineData(0, 2_000, 1_000)]
    [InlineData(40, 0, 1_000)]
    [InlineData(40, 4, 1_000)]
    [InlineData(40, 2_000, 1_001)]
    public void CanApply_AChannelWithoutWidthOrLengthOrOpenBeyondFull_IsRefused(
        ushort width, ushort length, ushort opening)
    {
        var channel = new FaceChannelRow(EastOf(0), width, 0, length, opening, IsConduit: false);

        AssertRefused(Put(channel), TerrainEditReasons.InvalidChannel);
    }

    // What the record of the GPU holds (ADR-0020 D3): 200 cm, 511 cm once rounded, and 22 bits of depth.
    [Theory]
    [InlineData(200, 2_000, 3_000)]
    [InlineData(40, 5_114, 3_000)]
    [InlineData(40, 2_000, -8_388_608)]
    [InlineData(40, 2_000, 4_194_303)]
    public void CanApply_AChannelAtTheEdgesOfTheGpuRecord_IsAccepted(ushort width, ushort length, int bed) =>
        Applied(new TerrainGrid(Flat()), Put(new FaceChannelRow(EastOf(Middle), width, bed, length, 1_000, false)));

    [Theory]
    [InlineData(201, 2_000, 3_000)]
    [InlineData(40, 5_115, 3_000)]
    [InlineData(40, 2_000, -8_388_609)]
    [InlineData(40, 2_000, 4_194_304)]
    [InlineData(40, 2_000, 8_388_608)]
    [InlineData(40, 2_000, int.MaxValue)]
    public void CanApply_AChannelBeyondTheGpuRecord_IsRefused(ushort width, ushort length, int bed) => AssertRefused(
        Put(new FaceChannelRow(EastOf(Middle), width, bed, length, 1_000, false)), TerrainEditReasons.InvalidChannel);

    // The ditch of the higher cell is as deep as its bed lies below that cell, with the rise on it.
    [Theory]
    [InlineData(1_000, 0, 4_193_303, true)]
    [InlineData(1_000, 0, 4_193_304, false)]
    [InlineData(0, 1_000, 4_193_303, true)]
    [InlineData(0, 1_000, 4_193_304, false)]
    public void CanApply_AChannelBesideAHigherCell_CountsItsDepthFromThere(
        int higherBy, int rise, int bed, bool isAccepted)
    {
        var surfaces = Filled(Surface);
        surfaces[East] += higherBy;
        var grid = new TerrainGrid(Flat() with { Surface = surfaces });
        Applied(grid, TerrainEdit.ObstacleRise(new CellThickness[] { new(new CellIndex(East), rise) }));

        var canApply = new TerrainEditor(grid).CanApply(
            Put(Channel(EastOf(Middle)) with { BedUnits = bed }), out var reason);

        Assert.Equal(isAccepted, canApply);
        Assert.Equal(isAccepted ? ReasonCode.None : TerrainEditReasons.InvalidChannel, reason);
    }
}
