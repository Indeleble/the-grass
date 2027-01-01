using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// What of the grid enters the hash, and in which canonical form (ADR-0008 D3, D11).
public class TerrainHashTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Surface = 100_000;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static InitialTerrain Flat(
        string[]? substrates = null, byte material = 0, int surface = Surface,
        IReadOnlyList<FillStratumRow>? strata = null) => new()
        {
            Shape = Shape,
            SubstrateIds = substrates ?? ["substrate.clay", "substrate.earth"],
            Surface = Filled(surface),
            ReferenceSurface = Filled(Surface),
            TopLayerSubstrate = Filled(material),
            BottomSubstrate = Filled(material),
            BottomTop = Filled(97_000),
            Occupancy = Filled((byte)0),
            FillStrata = strata ?? [],
        };

    private static byte[] BytesOf(TerrainGrid grid)
    {
        var writer = new CanonicalWriter();
        grid.WriteState(writer);

        return writer.WrittenBytes.ToArray();
    }

    private static ulong HashOf(TerrainGrid grid) => new StateHasher([grid]).Compute().Total;

    private static void Apply(TerrainGrid grid, TerrainEdit edit)
    {
        var editor = new TerrainEditor(grid);

        Assert.True(editor.CanApply(edit, out var reason), reason.ToString());
        editor.Apply(edit);
    }

    private static CellThickness[] On(int units, params int[] cells) =>
        cells.Select(cell => new CellThickness(new CellIndex(cell), units)).ToArray();

    private static TerrainEdit Fill(int units, byte substrate, params int[] cells) =>
        TerrainEdit.Fill(On(units, cells), substrate, hasSoil: true);

    private static FaceChannelRow Channel(int cell, int bed = 400) =>
        new(Shape.EastFace(new CellIndex(cell)), 30, bed, 2000, 1000, IsConduit: false);

    private static FillStratumRow Stratum(int cell, byte substrate, int thickness) =>
        new(new CellIndex(cell), substrate, thickness, HasSoil: true);

    [Fact]
    public void Write_TheSamePileReachedByOtherPaths_GivesTheSameBytes()
    {
        var atOnce = new TerrainGrid(Flat());
        Apply(atOnce, Fill(1_000, 0, 5, 40));

        var inPieces = new TerrainGrid(Flat());
        Apply(inPieces, Fill(600, 0, 40));
        Apply(inPieces, Fill(1_500, 0, 5));
        Apply(inPieces, TerrainEdit.Excavation(On(500, 5)));
        Apply(inPieces, Fill(400, 0, 40));

        Assert.Equal(BytesOf(atOnce), BytesOf(inPieces));
        Assert.Equal(HashOf(atOnce), HashOf(inPieces));
    }

    [Fact]
    public void Write_RisesAndChannelsMadeAndUndoneInAnyOrder_GiveTheSameBytes()
    {
        var direct = new TerrainGrid(Flat());
        Apply(direct, TerrainEdit.ObstacleRise(On(300, 8, 2)));
        Apply(direct, TerrainEdit.ChannelPlacement(new[] { Channel(100), Channel(200) }));

        var roundabout = new TerrainGrid(Flat());
        Apply(roundabout, TerrainEdit.ChannelPlacement(new[] { Channel(200), Channel(300) }));
        Apply(roundabout, TerrainEdit.ObstacleRise(On(900, 2, 3)));
        Apply(roundabout, TerrainEdit.ChannelPlacement(new[] { Channel(100) }));
        Apply(roundabout, TerrainEdit.ChannelRemoval(new[] { Channel(300).Face }));
        Apply(roundabout, TerrainEdit.ObstacleRise(On(0, 3)));
        Apply(roundabout, TerrainEdit.ObstacleRise(On(300, 8, 2)));

        Assert.Equal(BytesOf(direct), BytesOf(roundabout));
    }

    [Fact]
    public void Write_InitialStrataThatAreEqualAndTouch_AreOneRow()
    {
        var split = new TerrainGrid(Flat(
            surface: Surface + 1_000, strata: [Stratum(7, 1, 400), Stratum(7, 1, 600)]));
        var whole = new TerrainGrid(Flat(surface: Surface + 1_000, strata: [Stratum(7, 1, 1_000)]));

        Assert.Equal(BytesOf(whole), BytesOf(split));
    }

    [Fact]
    public void Write_SubstratesLoadedInAnotherOrder_GivesTheSameBytes()
    {
        var one = new TerrainGrid(Flat(["substrate.clay", "substrate.earth"], strata: [Stratum(3, 1, 200)],
            surface: Surface + 200));
        Apply(one, Fill(500, 0, 9));

        var other = new TerrainGrid(Flat(["substrate.earth", "substrate.clay"], material: 1,
            strata: [Stratum(3, 0, 200)], surface: Surface + 200));
        Apply(other, Fill(500, 1, 9));

        Assert.Equal(BytesOf(one), BytesOf(other));
        Assert.Equal(HashOf(one), HashOf(other));
    }

    public static TheoryData<string> SingleChanges => ["surface", "pile", "substrate", "rise", "channel", "bed"];

    [Theory]
    [MemberData(nameof(SingleChanges))]
    public void Hash_OneChange_Differs(string change)
    {
        var grid = new TerrainGrid(Flat());
        Apply(grid, Fill(500, 0, 9));
        Apply(grid, TerrainEdit.ChannelPlacement(new[] { Channel(100) }));
        var before = HashOf(grid);

        Apply(grid, change switch
        {
            "surface" => TerrainEdit.Excavation(On(1, 50)),
            "pile" => Fill(1, 0, 9),
            // The same thickness on the same cell, of another material.
            "substrate" => Fill(1, 1, 9),
            "rise" => TerrainEdit.ObstacleRise(On(1, 50)),
            "channel" => TerrainEdit.ChannelPlacement(new[] { Channel(200) }),
            _ => TerrainEdit.ChannelPlacement(new[] { Channel(100, bed: 401) }),
        });

        Assert.NotEqual(before, HashOf(grid));
    }

    [Fact]
    public void Hash_TwoGridsThatOnlyDifferInTheIntakeMark_Differs()
    {
        // A step between the two cells of the face, which an intake needs.
        static TerrainGrid With(bool isIntake)
        {
            var grid = new TerrainGrid(Flat());
            Apply(grid, TerrainEdit.Excavation(On(1, 100)));
            Apply(grid, TerrainEdit.ChannelPlacement(new[] { Channel(100) with { IsIntake = isIntake } }));

            return grid;
        }

        Assert.NotEqual(HashOf(With(false)), HashOf(With(true)));
    }

    [Fact]
    public void Write_WhatIsDerivedOrRegenerated_DoesNotEnter()
    {
        var plain = new TerrainGrid(Flat());
        var other = new TerrainGrid(Flat(material: 1) with
        {
            ReferenceSurface = Filled(5),
            BottomTop = Filled(6),
        });
        other.Footprints.Add(new FootprintOwner(1, 1), GridFootprint.OfCells([new CellIndex(0)]));

        Assert.Equal(BytesOf(plain), BytesOf(other));
    }

    [Fact]
    public void SubstrateIds_AreKeptAsGiven()
    {
        var grid = new TerrainGrid(Flat(["substrate.earth", "substrate.clay"]));

        Assert.Equal(["substrate.earth", "substrate.clay"], grid.SubstrateIds);
    }

    /// <summary>Cost of writing 4 M cells (ADR-0008 D11: at most 10 ms at 4 km). It times the machine, so it
    /// is explicit; run it like <see cref="TerrainEditPerformanceTests"/>.</summary>
    [Fact(Explicit = true)]
    public void Write_FourMillionCells()
    {
        const int side = 2_000;
        var levels = Enumerable.Repeat(Surface, side * side).ToArray();
        var grid = new TerrainGrid(new InitialTerrain
        {
            Shape = new GridShape(side, side, ChunkSide),
            SubstrateIds = ["substrate.earth"],
            Surface = levels,
            ReferenceSurface = levels,
            TopLayerSubstrate = new byte[side * side],
            BottomSubstrate = new byte[side * side],
            BottomTop = levels,
            Occupancy = new byte[side * side],
        });
        var hasher = new StateHasher([grid]);

        // The first rounds warm the code up and grow the buffer.
        var milliseconds = Enumerable.Range(0, 12).Select(_ =>
        {
            var watch = Stopwatch.StartNew();
            hasher.Compute();

            return watch.Elapsed.TotalMilliseconds;
        }).Skip(3).Order().ToArray();

        TestContext.Current.TestOutputHelper!.WriteLine(
            $"hash of 4 M cells: median {milliseconds[milliseconds.Length / 2]:F2} ms, min {milliseconds[0]:F2} ms, "
            + $"max {milliseconds[^1]:F2} ms");
    }
}
