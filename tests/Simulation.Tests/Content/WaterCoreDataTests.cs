using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>
/// Written data against the real schema of the water core parameters (rejilla-del-terreno 002, hidrologia 001).
/// </summary>
public sealed class WaterCoreDataTests : IDisposable
{
    private const string ChunkSide = "chunk_side_cells";
    private const string SchemaPath = "water/core/core.schema.json";

    private static readonly IReadOnlyDictionary<string, string> BaseValues = new Dictionary<string, string>
    {
        [ChunkSide] = "16",
        ["read_delay_steps"] = "8",
        ["cfl_alpha"] = "0.85",
        ["cfl_surface_factor"] = "0.7",
        ["diffusion_theta"] = "0.9",
        ["activation_period_substeps"] = "8",
        ["min_substeps"] = "2",
        ["gpu_budget_ms_per_frame"] = "4",
        ["storm_gpu_budget_ms_per_frame"] = "10",
    };

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-water-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_Parameters_AreThoseOfTheWaterCoreDocument()
    {
        var parameters = ParametersOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(
            new WaterCoreParameters(
                ChunkSideCells: 16,
                ReadDelaySteps: 8,
                CflAlpha: new Ratio(85, 100),
                CflSurfaceFactor: new Ratio(7, 10),
                DiffusionTheta: new Ratio(9, 10),
                ActivationPeriodSubsteps: 8,
                MinSubsteps: 2,
                GpuBudgetMsPerFrame: new Ratio(4, 1),
                StormGpuBudgetMsPerFrame: new Ratio(10, 1)),
            parameters);
    }

    [Fact]
    public void Binding_Names_AreTheEnglishOnes()
    {
        Assert.Equal("water_core", WaterCoreBinding.Name);
        Assert.Equal("water/core/core.jsonc", WaterCoreBinding.DataPath);
    }

    // A whole number may be written with a decimal point.
    [Theory]
    [InlineData("16")]
    [InlineData("16.0")]
    public void Load_ChunkSideOfSixteen_IsAccepted(string written)
    {
        Assert.Equal(16, ParametersOf(Load(ChunkSide, written)).ChunkSideCells);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-16")]
    [InlineData("15")]
    [InlineData("17")]
    [InlineData("32")]
    [InlineData("16.5")]
    [InlineData("\"16\"")]
    [InlineData("null")]
    public void Load_ChunkSideOtherThanSixteen_IsRejectedByName(string written)
    {
        AssertRejected(ChunkSide, written);
    }

    [Theory]
    [MemberData(nameof(Ranges))]
    public void Load_ParameterAtTheEdgeOfItsRange_IsAccepted(string key, string lowest, string highest)
    {
        Assert.NotNull(Load(key, lowest));
        Assert.NotNull(Load(key, highest));
    }

    [Theory]
    [MemberData(nameof(JustOutsideRanges))]
    public void Load_ParameterOutOfItsRange_IsRejectedByName(string key, string written)
    {
        AssertRejected(key, written);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void Load_WithoutAParameter_IsRejectedByName(string key)
    {
        AssertRejected(key, written: null);
    }

    [Fact]
    public void Load_AParameterOfAnotherType_IsRejectedByName()
    {
        AssertRejected("cfl_alpha", "\"0.85\"");
    }

    [Fact]
    public void ContentHash_AnotherChunkSide_Differs()
    {
        Assert.NotEqual(HashOf(Parameters()), HashOf(Parameters() with { ChunkSideCells = 32 }));
    }

    [Theory]
    [MemberData(nameof(Variations))]
    public void ContentHash_AnySolverParameterChanged_Differs(WaterCoreParameters changed)
    {
        Assert.NotEqual(HashOf(Parameters()), HashOf(changed));
    }

    public static TheoryData<string, string, string> Ranges() => new()
    {
        { "read_delay_steps", "1", "64" },
        { "cfl_alpha", "0.1", "1" },
        { "cfl_surface_factor", "0.1", "1" },
        { "diffusion_theta", "0.5", "1" },
        { "activation_period_substeps", "1", "64" },
        { "min_substeps", "1", "16" },
        { "gpu_budget_ms_per_frame", "0.5", "16" },
        { "storm_gpu_budget_ms_per_frame", "1", "33" },
    };

    public static TheoryData<string, string> JustOutsideRanges() => new()
    {
        { "read_delay_steps", "0" },
        { "read_delay_steps", "65" },
        { "read_delay_steps", "8.5" },
        { "cfl_alpha", "0.09" },
        { "cfl_alpha", "1.01" },
        { "cfl_surface_factor", "0.09" },
        { "cfl_surface_factor", "1.01" },
        { "diffusion_theta", "0.49" },
        { "diffusion_theta", "1.01" },
        { "activation_period_substeps", "0" },
        { "activation_period_substeps", "65" },
        { "min_substeps", "0" },
        { "min_substeps", "17" },
        { "gpu_budget_ms_per_frame", "0.4" },
        { "gpu_budget_ms_per_frame", "17" },
        { "storm_gpu_budget_ms_per_frame", "0.9" },
        { "storm_gpu_budget_ms_per_frame", "34" },
    };

    public static TheoryData<string> Keys() => [.. BaseValues.Keys];

    public static TheoryData<WaterCoreParameters> Variations()
    {
        var baseline = Parameters();
        return
        [
            baseline with { ReadDelaySteps = 9 },
            baseline with { CflAlpha = new Ratio(8, 10) },
            baseline with { CflSurfaceFactor = new Ratio(8, 10) },
            baseline with { DiffusionTheta = new Ratio(8, 10) },
            baseline with { ActivationPeriodSubsteps = 4 },
            baseline with { MinSubsteps = 4 },
            baseline with { GpuBudgetMsPerFrame = new Ratio(5, 1) },
            baseline with { StormGpuBudgetMsPerFrame = new Ratio(11, 1) },
        ];
    }

    private static WaterCoreParameters Parameters() => new(
        16, 8, new Ratio(85, 100), new Ratio(7, 10), new Ratio(9, 10), 8, 2, new Ratio(4, 1), new Ratio(10, 1));

    private static string HashOf(WaterCoreParameters parameters)
    {
        var entry = new ContentEntry<WaterCoreParameters>("water_core", parameters, ContentLoader.BaseOrigin);
        return ContentSet.Create(new Dictionary<string, object>
        {
            ["water_core"] = new ContentTable<WaterCoreParameters>([entry]),
        }).Hash;
    }

    private static WaterCoreParameters ParametersOf(ContentSet content)
    {
        var table = Assert.IsAssignableFrom<IContentTable<WaterCoreParameters>>(content.Tables[WaterCoreBinding.Name]);
        return table.Get(table.IdOf(WaterCoreBinding.Name));
    }

    private void AssertRejected(string key, string? written)
    {
        var errors = Assert.Throws<ContentLoadException>(() => Load(key, written)).Errors;

        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Equal((WaterCoreBinding.DataPath, key), (error.File, error.Key)));
    }

    // Every parameter is written; the one under test takes the given text, or is left out when it is null.
    private ContentSet Load(string key, string? written)
    {
        var loader = new ContentLoader(_folder.FullName, [], [], parameters: [WaterCoreBinding.Parameters]);
        var data = Path.Combine(_folder.FullName, WaterCoreBinding.DataPath);
        Directory.CreateDirectory(Path.GetDirectoryName(data)!);
        File.Copy(
            Path.Combine(DataFolderTests.Find(), SchemaPath), Path.Combine(_folder.FullName, SchemaPath), overwrite: true);
        var parameters = BaseValues
            .Where(pair => pair.Key != key)
            .Select(pair => $"\"{pair.Key}\": {pair.Value}")
            .Concat(written is null ? [] : [$"\"{key}\": {written}"]);
        string[] header = ["\"$schema\": \"core.schema.json\"", "\"schema_version\": 1"];
        File.WriteAllText(data, "{" + string.Join(",\n", header.Concat(parameters)) + "}");
        return loader.Load();
    }
}
