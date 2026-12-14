using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

// The layers the soil core reads, derived from the columns of strata (hydrology story 017).
public sealed class SoilLayersTests : IDisposable
{
    private const int ChunkSide = 16;
    private const int Width = 2 * ChunkSide;
    private const int Cells = Width * ChunkSide;
    private const int Reference = 100_000;
    private const double ThicknessM = 1;
    private const int Metre = Elevation.UnitsPerMetre;

    // 1 mm over a cell of 2 m is 4 L: 40 units of 0.1 L, of 65,536 units f each.
    private const long Millimetre = 40L * 65_536;

    private const byte Gravel = 0;
    private const byte Sand = 1;
    private const byte Silt = 2;
    private const byte Clay = 3;
    private const byte Rock = 4;

    private static readonly GridShape Shape = new(Width, ChunkSide, ChunkSide);

    private static readonly Substrate[] Catalogue =
    [
        Soil(infiltration: 500, retention: 40, percolation: 20, lateral: 10, fieldPct: 40),
        Soil(infiltration: 300, retention: 60, percolation: 15, lateral: 10, fieldPct: 50),
        Soil(infiltration: 50, retention: 180, percolation: 5, lateral: 10, fieldPct: 60),
        Soil(infiltration: 10, retention: 200, percolation: 1, lateral: 5, fieldPct: 50),
        Soil(infiltration: 1, retention: 5, percolation: 1, lateral: 0, fieldPct: 50),
    ];

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-soil-");

    public void Dispose() => _folder.Delete(recursive: true);

    private static Substrate Soil(int infiltration, int retention, int percolation, int lateral, int fieldPct) => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(infiltration, 1),
        RetentionMmPerM = new Ratio(retention, 1),
        PercolationMmPerDay = new Ratio(percolation, 1),
        LateralMmPerDay = new Ratio(lateral, 1),
        FieldCapacityPct = new Ratio(fieldPct, 1),
        MaxBatterAngleDeg = 30,
    };

    // A flat map of one top layer of 1 m over a bottom without floor.
    private static TerrainGrid Flat(byte top, byte bottom = Rock, int surface = Reference)
    {
        static T[] Filled<T>(T value) => [.. Enumerable.Repeat(value, Cells)];

        return new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["gravel", "sand", "silt", "clay", "rock"],
            Surface = Filled(surface),
            ReferenceSurface = Filled(Reference),
            TopLayerSubstrate = Filled(top),
            BottomSubstrate = Filled(bottom),
            BottomTop = Filled(Reference - Metre),
            Occupancy = Filled((byte)0),
        });
    }

    private static void Lay(TerrainGrid grid, int cell, byte substrate, int units) =>
        new TerrainEditor(grid).Apply(
            TerrainEdit.Fill(new CellThickness[] { new(new CellIndex(cell), units) }, substrate, hasSoil: false));

    private static void CloseStep(TerrainGrid grid, long step)
    {
        var context = default(StepContext) with { Step = step };
        grid.ChangeRecorder.Run(in context);
    }

    private static SoilCellLayers LayersOfCellZero(TerrainGrid grid) =>
        new SoilLayers(grid, Catalogue, ThicknessM).At(new CellIndex(0));

    [Fact]
    public void Layers_OfOneSubstrate_AreItsPropertiesOverTheThickness()
    {
        var layers = LayersOfCellZero(Flat(Silt));

        Assert.Equal(
            new SoilCellLayers(
                MaxWater: (uint)(180 * Millimetre),
                FieldWater: (uint)(108 * Millimetre),
                InfiltrationPerDay: (uint)(50 * Millimetre),
                PercolationPerDay: (uint)(1 * Millimetre),
                LateralPerDay: (uint)(10 * Millimetre)),
            layers);
    }

    // CA-09e.
    [Fact]
    public void Layers_OfGravelOverClay_HaveTheHarmonicCapacityAndTheSummedRetention()
    {
        var grid = Flat(Clay);
        Lay(grid, 0, Gravel, Metre / 2);

        var layers = LayersOfCellZero(grid);

        // k = 1 / (0.5 / 500 + 0.5 / 10) = 5000 / 255 mm a day.
        Assert.Equal((uint)(5000 * Millimetre / 255), layers.InfiltrationPerDay);
        Assert.Equal((uint)(120 * Millimetre), layers.MaxWater);
    }

    // CA-10g.
    [Fact]
    public void Layers_OfGravelOverSilt_WeighFieldCapacityByRetention()
    {
        var grid = Flat(Silt);
        Lay(grid, 0, Gravel, Metre / 2);

        var layers = LayersOfCellZero(grid);

        Assert.Equal((uint)(62 * Millimetre), layers.FieldWater);
        Assert.Equal((uint)(110 * Millimetre), layers.MaxWater);
        Assert.Equal(62 * 65_536 / 110, layers.FieldMoistureQ16);
    }

    // Water moves sideways along the strata, so each counts for its thickness.
    [Fact]
    public void Layers_OfTwoStrata_WeighLateralCapacityByThickness()
    {
        var grid = Flat(Clay);
        Lay(grid, 0, Gravel, Metre / 2);

        Assert.Equal((uint)(15 * Millimetre / 2), LayersOfCellZero(grid).LateralPerDay);
    }

    [Fact]
    public void Percolation_IsThatOfTheStratumJustBelowTheActiveLayer()
    {
        var grid = Flat(Silt);
        Lay(grid, 0, Sand, Metre);

        var layers = LayersOfCellZero(grid);

        Assert.Equal((uint)(60 * Millimetre), layers.MaxWater);
        Assert.Equal((uint)(5 * Millimetre), layers.PercolationPerDay);
    }

    [Fact]
    public void Layers_OfACellDugIntoItsTopLayer_ReachIntoTheBottom()
    {
        var layers = LayersOfCellZero(Flat(Silt, Rock, surface: Reference - (Metre / 2)));

        Assert.Equal((uint)(185 * Millimetre / 2), layers.MaxWater);
        Assert.Equal((uint)(1 * Millimetre), layers.PercolationPerDay);
    }

    [Fact]
    public void Layers_OfACellDugIntoRock_AreThoseOfTheRock()
    {
        var layers = LayersOfCellZero(Flat(Silt, Rock, surface: Reference - (2 * Metre)));

        Assert.Equal((uint)(5 * Millimetre), layers.MaxWater);
        Assert.Equal((uint)(1 * Millimetre), layers.InfiltrationPerDay);
    }

    [Fact]
    public void Refresh_AfterAChangedColumn_DerivesOnlyItsChunk()
    {
        var grid = Flat(Silt);
        var layers = new SoilLayers(grid, Catalogue, ThicknessM);
        var untouched = new CellIndex(0);
        var edited = new CellIndex(ChunkSide);
        var before = layers.At(edited);

        Lay(grid, edited.Value, Gravel, Metre);
        CloseStep(grid, step: 1);
        var derived = layers.Refresh();

        Assert.Equal([new TerrainChunk(1)], derived);
        Assert.NotEqual(before, layers.At(edited));
        Assert.Equal(before, layers.At(untouched));
        Assert.Empty(layers.Refresh());
    }

    [Fact]
    public void Refresh_WithoutChanges_DerivesNothing()
    {
        Assert.Empty(new SoilLayers(Flat(Silt), Catalogue, ThicknessM).Refresh());
    }

    [Theory]
    [InlineData("infiltration_k_mm_per_day")]
    [InlineData("retention_mm_per_m")]
    [InlineData("percolation_k_mm_per_day")]
    [InlineData("lateral_k_mm_per_day")]
    [InlineData("field_capacity_pct")]
    public void Load_ASubstrateWithoutAHydraulicProperty_FailsNamingIt(string key)
    {
        var errors = ErrorsAfter(SubstrateBinding.DataPath, root => Assert.True(EntryOf(root, "silt").Remove(key)));

        Assert.Contains(errors, error => Names(error, key));
    }

    // W_max never falls below 5 mm (hydrology, F3).
    [Fact]
    public void Load_ARetentionUnderFiveMillimetres_FailsNamingTheSubstrate()
    {
        var errors = ErrorsAfter(
            TerraformingBinding.DataPath, root => root["top_layer_thickness_m"] = 0.5);

        var error = Assert.Single(errors);
        Assert.Equal(SubstrateBinding.DataPath, error.File);
        Assert.True(Names(error, "rock"));
        Assert.True(Names(error, "retention_mm_per_m"));
    }

    [Fact]
    public void Load_ARetentionOfFiveMillimetres_IsAccepted()
    {
        var errors = ErrorsAfter(SubstrateBinding.DataPath, root =>
        {
            EntryOf(root, "rock")["retention_mm_per_m"] = 5;
        });

        Assert.Empty(errors);
    }

    private static bool Names(ContentError error, string name) =>
        error.ToString()!.Contains(name, StringComparison.Ordinal);

    private static JsonObject EntryOf(JsonObject root, string substrate) =>
        root[SubstrateBinding.Name]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == substrate)!
            .AsObject();

    /// <returns>The errors of the base game with one of its files edited.</returns>
    private List<ContentError> ErrorsAfter(string file, Action<JsonObject> edit)
    {
        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        var path = Path.Combine(_folder.FullName, file);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(path), null, options)!.AsObject();
        edit(root);
        File.WriteAllText(path, root.ToJsonString());
        try
        {
            BaseGameContent.Load(_folder.FullName);
            return [];
        }
        catch (ContentLoadException failure)
        {
            return [.. failure.Errors];
        }
    }
}
