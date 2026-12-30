using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// Saving the grid as the edited chunks plus its sparse layers (ADR-0008 D10, ADR-0012 D1 and D5).
public class TerrainSavingTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 3 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Surface = 100_000;
    private const byte IntakeMark = 2;

    // The last byte before the count of the versions.
    private static readonly Index MarksOfTheLastChannel = ^(sizeof(int) + 1);

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    // An outcrop of rock on cell 3, which digging can take away.
    private static InitialTerrain Valley(string[]? substrates = null)
    {
        substrates ??= ["substrate.earth", "substrate.rock"];
        var surface = Filled(Surface);
        surface[3] += 500;

        return new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = substrates,
            Surface = surface,
            ReferenceSurface = Filled(Surface),
            TopLayerSubstrate = Filled(Load(substrates, "substrate.earth")),
            BottomSubstrate = Filled(Load(substrates, "substrate.rock")),
            BottomTop = Filled(97_000),
            Occupancy = Filled((byte)0),
            FillStrata = [new(new CellIndex(3), Load(substrates, "substrate.rock"), 500, HasSoil: false)],
        };
    }

    private static byte Load(string[] substrates, string id) => (byte)Array.IndexOf(substrates, id);

    private static CellIndex Cell(int x, int z) => new((z * MapSide) + x);

    private static CellThickness[] On(int units, params CellIndex[] cells) =>
        cells.Select(cell => new CellThickness(cell, units)).ToArray();

    private static FaceChannelRow Channel(CellIndex cell) =>
        new(Shape.EastFace(cell), 30, 400, 2000, 1000, IsConduit: false);

    private static void Apply(TerrainGrid grid, TerrainEdit edit)
    {
        var editor = new TerrainEditor(grid);

        Assert.True(editor.CanApply(edit, out var reason), reason.ToString());
        editor.Apply(edit);
    }

    // Digs away the outcrop, fills in chunk 4, and puts a rise and a channel on chunks without digging.
    private static void Work(TerrainGrid grid)
    {
        Apply(grid, TerrainEdit.Excavation(On(700, new CellIndex(3))));
        Apply(grid, TerrainEdit.Fill(On(300, Cell(20, 20), Cell(21, 20)), grid.TopSubstrate(), hasSoil: true));
        Apply(grid, TerrainEdit.ObstacleRise(On(900, Cell(40, 2))));
        Apply(grid, TerrainEdit.ChannelPlacement(new[] { Channel(Cell(15, 40)) }));
    }

    private static TerrainGrid Worked(string[]? substrates = null)
    {
        var grid = new TerrainGrid(Valley(substrates));
        Work(grid);

        return grid;
    }

    private static byte[] Written(Action<ICanonicalWriter> write)
    {
        var writer = new CanonicalWriter();
        write(writer);

        return writer.WrittenBytes.ToArray();
    }

    private static byte[] StateOf(TerrainGrid grid) => Written(grid.WriteState);

    private static byte[] ExportOf(TerrainGrid grid) => Written(grid.ExportState);

    private static void Import(TerrainGrid grid, byte[] saved, int version = 3)
    {
        var context = new SaveContext(grid.SubstrateIds);
        grid.ImportState(new CanonicalReader(saved), version, context);
        grid.RebuildDerived(context);
    }

    private static TerrainGrid Loaded(byte[] saved, string[]? substrates = null, int version = 3)
    {
        var grid = new TerrainGrid(Valley(substrates));
        Import(grid, saved, version);

        return grid;
    }

    // The saved form by hand: chunks, substrate list, fills, rises and channels.
    private static byte[] Saved(
        int[]? chunks = null, string[]? substrates = null, (int Cell, byte Substrate, int Thickness)[]? fills = null,
        (int Cell, int Rise)[]? rises = null, int[]? faces = null,
        (byte Group, int Chunk, long Version)[]? versions = null, int version = 3) => Written(writer =>
        {
            SavedChunks(writer, chunks ?? []);
            ContentIdList.Write(writer, substrates ?? ["substrate.earth", "substrate.rock"]);
            SavedFills(writer, fills ?? []);
            SavedRises(writer, rises ?? []);
            SavedChannels(writer, faces ?? []);
            if (version >= 2)
            {
                SavedVersions(writer, versions ?? []);
            }
        });

    private static void SavedVersions(ICanonicalWriter writer, (byte Group, int Chunk, long Version)[] versions)
    {
        writer.WriteCount(versions.Length);
        foreach (var (group, chunk, version) in versions)
        {
            writer.Write(group);
            writer.Write(chunk);
            writer.Write(version);
        }
    }

    // Closes phase 1 of a step, which is what gives the touched chunks their version.
    private static void Close(TerrainGrid grid, long step) =>
        grid.ChangeRecorder.Run(default(StepContext) with { Step = step });

    private static long[] VersionsOf(TerrainGrid grid) =>
        [.. Enum.GetValues<TerrainLayerGroup>().SelectMany(group => Enumerable.Range(0, Shape.ChunkCount)
            .Select(chunk => grid.ChunkVersion(new TerrainChunk(chunk), group)))];

    // Relief, column, faces and occupancy, in different steps and chunks; the channel digs and fills nothing.
    private static TerrainGrid WorkedOverSteps()
    {
        var grid = new TerrainGrid(Valley());
        Apply(grid, TerrainEdit.Excavation(On(700, new CellIndex(3))));
        Close(grid, 3);
        Apply(grid, TerrainEdit.ObstacleRise(On(900, Cell(40, 2))));
        Close(grid, 7);
        Apply(grid, TerrainEdit.ChannelPlacement(new[] { Channel(Cell(15, 40)) }));
        Close(grid, 11);

        return grid;
    }

    private static void SavedChunks(ICanonicalWriter writer, int[] chunks)
    {
        writer.WriteCount(chunks.Length);
        foreach (var chunk in chunks)
        {
            writer.Write(chunk);
            for (var cell = 0; cell < ChunkSide * ChunkSide; cell++)
            {
                writer.Write(Surface);
            }
        }
    }

    private static void SavedFills(ICanonicalWriter writer, (int Cell, byte Substrate, int Thickness)[] fills)
    {
        writer.WriteCount(fills.Length);
        foreach (var (cell, substrate, thickness) in fills)
        {
            writer.Write(cell);
            writer.Write(substrate);
            writer.Write(thickness);
            writer.Write(false);
        }
    }

    private static void SavedRises(ICanonicalWriter writer, (int Cell, int Rise)[] rises)
    {
        writer.WriteCount(rises.Length);
        foreach (var (cell, rise) in rises)
        {
            writer.Write(cell);
            writer.Write(rise);
        }
    }

    private static void SavedChannels(ICanonicalWriter writer, int[] faces)
    {
        writer.WriteCount(faces.Length);
        foreach (var face in faces)
        {
            writer.Write(face);
            writer.Write(30);
            writer.Write(400);
            writer.Write(2000);
            writer.Write(1000);
            writer.Write(false);
        }
    }

    [Fact]
    public void ExportThenImport_OnTheSameInitialTerrain_GivesTheSameHash()
    {
        var grid = Worked();

        var loaded = Loaded(ExportOf(grid));

        Assert.Equal(StateOf(grid), StateOf(loaded));
        Assert.Equal(new StateHasher([grid]).Compute().Total, new StateHasher([loaded]).Compute().Total);
        Assert.Equal(ExportOf(grid), ExportOf(loaded));
    }

    [Fact]
    public void Import_ThenRebuild_GivesTheDerivedOccupancyWithoutNotingChanges()
    {
        var grid = Worked();

        var loaded = Loaded(ExportOf(grid));

        Assert.All(Enumerable.Range(0, Cells).Select(cell => new CellIndex(cell)),
            cell => Assert.Equal(grid.Occupancy(cell), loaded.Occupancy(cell)));
        loaded.ChangeRecorder.Run(default);
        Assert.Empty(loaded.ChangeRecorder.Changes.TouchedChunks.ToArray());
    }

    // CA-H013-3: a cell closed to walking on a load is neither saved nor hashed by the grid, nor noted as a change.
    [Fact]
    public void ACellClosedOnALoad_LeavesTheFormatTheHashAndTheChangesAsTheyWere()
    {
        var grid = Worked();
        Close(grid, 1);
        var (exported, state) = (ExportOf(grid), StateOf(grid));

        ((ILoadedWalkingClosures)grid).CloseToWalkingOnLoad([new CellIndex(5), new CellIndex(6)]);

        Assert.True(grid.Occupancy(new CellIndex(5)).HasFlag(CellOccupancy.NoWalking));
        Assert.Equal(3, grid.StateVersion);
        Assert.Equal(exported, ExportOf(grid));
        Assert.Equal(state, StateOf(grid));
        Close(grid, 2);
        Assert.Empty(grid.ChangeRecorder.Changes.TouchedChunks.ToArray());
    }

    // Revision of CA-H013-1: a damaged save is rejected as such, so that the load names its section.
    [Fact]
    public void ACellOffTheMapClosedOnALoad_IsRejectedAsDamaged()
    {
        var grid = new TerrainGrid(Valley());

        Assert.Throws<InvalidDataException>(
            () => ((ILoadedWalkingClosures)grid).CloseToWalkingOnLoad([new CellIndex(Cells)]));
    }

    [Fact]
    public void Export_OfUneditedTerrain_HasNoChunks()
    {
        var reader = new CanonicalReader(ExportOf(new TerrainGrid(Valley())));

        Assert.Equal(0, reader.ReadCount());
    }

    [Fact]
    public void Export_OfOneEditedChunk_HoldsOnlyItsElevations()
    {
        var grid = new TerrainGrid(Valley());
        var untouched = ExportOf(grid);

        Apply(grid, TerrainEdit.Excavation(On(50, Cell(20, 1))));
        var exported = ExportOf(grid);

        var reader = new CanonicalReader(exported);
        Assert.Equal(1, reader.ReadCount());
        Assert.Equal(1, reader.ReadInt32());
        Assert.Equal(untouched.Length + (sizeof(int) * ((ChunkSide * ChunkSide) + 1)), exported.Length);
    }

    [Fact]
    public void Export_OfRisesAndChannels_MarksNoChunk()
    {
        var grid = new TerrainGrid(Valley());
        Apply(grid, TerrainEdit.ObstacleRise(On(900, Cell(40, 2))));
        Apply(grid, TerrainEdit.ChannelPlacement(new[] { Channel(Cell(15, 40)) }));

        Assert.Equal(0, new CanonicalReader(ExportOf(grid)).ReadCount());
    }

    [Fact]
    public void Import_ALoadedGame_StillSavesItsEditedChunks()
    {
        var loaded = Loaded(ExportOf(Worked()));

        Assert.Equal(2, new CanonicalReader(ExportOf(loaded)).ReadCount());
    }

    [Fact]
    public void Import_WithTheSubstratesInAnotherOrder_GivesTheSameTerrain()
    {
        var grid = Worked();

        var loaded = Loaded(ExportOf(grid), ["substrate.rock", "substrate.earth"]);

        Assert.Equal(StateOf(grid), StateOf(loaded));
    }

    [Fact]
    public void Import_AnIdThatIsMissing_IsRejected()
    {
        var saved = Saved(substrates: ["substrate.clay", "substrate.earth"]);

        Assert.Throws<InvalidDataException>(() => Loaded(saved));
    }

    public static TheoryData<string> CorruptSaves => [
        "chunk off the map", "chunk negative", "chunks repeated", "chunks unordered", "fills unordered",
        "fill off the map", "fill without thickness", "fill of an unknown substrate", "rises unordered",
        "rise of nothing", "channels unordered", "channel off the map", "truncated",
    ];

    [Theory]
    [MemberData(nameof(CorruptSaves))]
    public void Import_CorruptData_IsRejected(string corruption)
    {
        var saved = corruption switch
        {
            "chunk off the map" => Saved(chunks: [Shape.ChunkCount]),
            "chunk negative" => Saved(chunks: [-1]),
            "chunks repeated" => Saved(chunks: [2, 2]),
            "chunks unordered" => Saved(chunks: [2, 1]),
            "fills unordered" => Saved(fills: [(5, 0, 1), (4, 0, 1)]),
            "fill off the map" => Saved(fills: [(Cells, 0, 1)]),
            "fill without thickness" => Saved(fills: [(4, 0, 0)]),
            "fill of an unknown substrate" => Saved(fills: [(4, 2, 1)]),
            "rises unordered" => Saved(rises: [(5, 1), (5, 2)]),
            "rise of nothing" => Saved(rises: [(5, 0)]),
            "channels unordered" => Saved(faces: [10, 10]),
            "channel off the map" => Saved(faces: [Shape.FaceCount]),
            _ => Saved(fills: [(4, 0, 1)])[..^3],
        };

        Assert.Throws<InvalidDataException>(() => Loaded(saved));
    }

    // The row of the only channel is last but for the count of the versions: face, width, bed, length, opening and
    // the byte of its marks.
    [Theory]
    [InlineData(21, 0)]
    [InlineData(21, 70_000)]
    [InlineData(13, 0)]
    [InlineData(21, 201)]
    [InlineData(17, 4_194_304)]
    [InlineData(13, 5_115)]
    [InlineData(9, 1_001)]
    public void Import_AMalformedChannel_IsRejected(int fromTheEnd, int value)
    {
        var saved = Saved(faces: [10]);
        BinaryPrimitives.WriteInt32LittleEndian(saved.AsSpan(saved.Length - fromTheEnd), value);

        Assert.Throws<InvalidDataException>(() => Loaded(saved));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExportThenImport_KeepsTheIntakeMark(bool isConduit)
    {
        var grid = Worked();
        var intake = Channel(Cell(10, 5)) with { IsConduit = isConduit, IsIntake = true };
        Apply(grid, TerrainEdit.Excavation(On(1, Cell(10, 5))));
        Apply(grid, TerrainEdit.ChannelPlacement(new[] { intake }));

        var loaded = Loaded(ExportOf(grid));

        Assert.True(loaded.TryGetChannel(intake.Face, out var read));
        Assert.Equal(intake, read);
        Assert.Equal(StateOf(grid), StateOf(loaded));
        Assert.True(loaded.Occupancy(Cell(11, 5)).HasFlag(CellOccupancy.ChannelCell));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Import_ASaveFromBeforeTheIntakeMark_ReadsItAsUnset(int version)
    {
        var loaded = Loaded(Saved(faces: [10, 12], version: version), version: version);

        Assert.True(loaded.TryGetChannel(new FaceIndex(12), out var read));
        Assert.False(read.IsIntake);
    }

    [Fact]
    public void Import_AnIntakeBetweenCellsAtTheSameElevation_IsRejected()
    {
        var saved = Saved(faces: [10]);
        saved[MarksOfTheLastChannel] = IntakeMark;

        Assert.Throws<InvalidDataException>(() => Loaded(saved));
    }

    // On the step beside the outcrop, where an intake may be, so that only the marks are wrong.
    [Theory]
    [InlineData(3, 4)]
    [InlineData(2, IntakeMark)]
    public void Import_MarksThatItsVersionDoesNotHave_AreRejected(int version, byte marks)
    {
        var saved = Saved(faces: [Shape.EastFace(new CellIndex(3)).Value], version: version);
        saved[MarksOfTheLastChannel] = marks;

        var error = Assert.Throws<InvalidDataException>(() => Loaded(saved, version: version));

        Assert.DoesNotContain("on this map", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Import_AVersionItDoesNotKnow_IsRejected()
    {
        var saved = ExportOf(Worked());

        Assert.Throws<InvalidDataException>(() => Import(new TerrainGrid(Valley()), saved, version: 4));
    }

    [Fact]
    public void Import_IntoAnEditedGrid_Throws()
    {
        var saved = ExportOf(Worked());

        Assert.Throws<InvalidOperationException>(() => Import(Worked(), saved));
    }

    [Fact]
    public void CaptureForSave_ThenAChange_WritesTheStateOfBefore()
    {
        var grid = Worked();
        var state = StateOf(grid);
        var export = ExportOf(grid);

        var copy = grid.CaptureForSave(new Arena());
        Apply(grid, TerrainEdit.Excavation(On(80, Cell(1, 30), Cell(20, 20))));
        Apply(grid, TerrainEdit.ObstacleRise(On(0, Cell(40, 2))));
        Apply(grid, TerrainEdit.ChannelRemoval(new[] { Channel(Cell(15, 40)).Face }));

        Assert.Equal(state, Written(copy.WriteState));
        Assert.Equal(export, Written(copy.ExportState));
    }

    // CA-REJ012-2.
    [Fact]
    public void ExportThenImport_GivesTheSameVersionOfEveryChunkAndGroup()
    {
        var grid = WorkedOverSteps();

        var loaded = Loaded(ExportOf(grid));
        Close(loaded, 12);

        Assert.Equal([0L, 3, 7, 11], VersionsOf(loaded).Distinct().Order());
        Assert.Equal(VersionsOf(grid), VersionsOf(loaded));
        Assert.Empty(loaded.ChangeRecorder.Changes.TouchedChunks.ToArray());
    }

    // CA-REJ012-3.
    [Fact]
    public void Versions_AreSavedButDoNotEnterTheHash()
    {
        var grid = Worked();
        var (state, export) = (StateOf(grid), ExportOf(grid));

        Close(grid, 5);

        Assert.NotEqual(export, ExportOf(grid));
        Assert.Equal(state, StateOf(grid));
    }

    // CA-REJ012-4.
    [Fact]
    public void CaptureForSave_ThenAChangeOfVersions_WritesThoseOfBefore()
    {
        var grid = WorkedOverSteps();
        var before = VersionsOf(grid);

        var copy = grid.CaptureForSave(new Arena());
        Apply(grid, TerrainEdit.ObstacleRise(On(0, Cell(40, 2))));
        Close(grid, 20);

        Assert.Equal(before, VersionsOf(Loaded(Written(copy.ExportState))));
    }

    // CA-REJ012-5.
    public static TheoryData<int, int, long, int, int, long> MalformedVersions => new()
    {
        { 4, 0, 1, 4, 1, 1 },
        { 0, -1, 1, 0, 1, 1 },
        { 0, 0, 1, 0, 9, 1 },
        { 0, 2, 1, 0, 1, 1 },
        { 1, 0, 1, 0, 1, 1 },
        { 0, 1, 1, 0, 1, 1 },
        { 0, 0, 0, 0, 1, 1 },
        { 0, 0, 1, 0, 1, -1 },
    };

    [Theory]
    [MemberData(nameof(MalformedVersions))]
    public void Import_AMalformedListOfVersions_IsRejected(
        int firstGroup, int firstChunk, long first, int secondGroup, int secondChunk, long second)
    {
        var saved = Saved(
            versions: [((byte)firstGroup, firstChunk, first), ((byte)secondGroup, secondChunk, second)]);

        Assert.Throws<InvalidDataException>(() => Loaded(saved));
    }

    /// <summary>Cost of the copy and of the export with 5 % of the chunks edited at 4 km. It times the machine,
    /// so it is explicit; run it like <see cref="TerrainEditPerformanceTests"/>.</summary>
    [Fact(Explicit = true)]
    public void CaptureAndExport_FivePercentOfTheChunks()
    {
        const int side = 2_000;
        var shape = new GridShape(side, side, ChunkSide);
        var levels = Enumerable.Repeat(Surface, side * side).ToArray();
        var grid = new TerrainGrid(new InitialTerrain
        {
            Shape = shape,
            SubstrateIds = ["substrate.earth"],
            Surface = levels,
            ReferenceSurface = levels,
            TopLayerSubstrate = new byte[side * side],
            BottomSubstrate = new byte[side * side],
            BottomTop = levels,
            Occupancy = new byte[side * side],
        });
        var oneCellPerChunk = Enumerable.Range(0, shape.ChunkCount / 20)
            .Select(chunk => new CellIndex(
                (chunk / shape.ChunksX * ChunkSide * side) + (chunk % shape.ChunksX * ChunkSide)))
            .ToArray();
        Apply(grid, TerrainEdit.Excavation(On(10, oneCellPerChunk)));
        var arena = new Arena();
        var writer = new CanonicalWriter();

        double Median(Action measured)
        {
            // The first rounds warm the code up and grow the buffers.
            var times = Enumerable.Range(0, 12).Select(_ =>
            {
                writer.Reset();
                var watch = Stopwatch.StartNew();
                measured();

                return watch.Elapsed.TotalMilliseconds;
            }).Skip(3).Order().ToArray();

            return times[times.Length / 2];
        }

        var output = TestContext.Current.TestOutputHelper!;
        output.WriteLine($"copy: median {Median(() => grid.CaptureForSave(arena)):F2} ms");
        output.WriteLine($"export: median {Median(() => grid.ExportState(writer)):F2} ms");
        output.WriteLine($"export size: {writer.WrittenBytes.Length} bytes");
    }

    private sealed class Arena : ISnapshotArena
    {
        public ReadOnlyMemory<T> Copy<T>(ReadOnlySpan<T> source)
            where T : unmanaged => source.ToArray();
    }

    private sealed class SaveContext(IReadOnlyList<string> substrates) : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("The grid does not read the header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds)
        {
            Assert.Equal("substrates", table);

            return savedTextIds.Select(id => substrates.ToList().IndexOf(id)).ToArray();
        }
    }
}

internal static class TerrainSavingTestExtensions
{
    public static byte TopSubstrate(this TerrainGrid grid) => grid.Column(new CellIndex(0)).TopLayerSubstrate;
}
