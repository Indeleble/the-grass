using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Written data against the real schema of the water core parameters (rejilla-del-terreno 002).</summary>
public sealed class WaterCoreDataTests : IDisposable
{
    private const string ChunkSide = "chunk_side_cells";
    private const string SchemaPath = "water/core/core.schema.json";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-water-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_ChunkSide_IsSixteenCells()
    {
        var parameters = ParametersOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(new WaterCoreParameters(16), parameters);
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
        Assert.Equal(16, ParametersOf(Load($"\"{ChunkSide}\": {written}")).ChunkSideCells);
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
        AssertRejected($"\"{ChunkSide}\": {written}");
    }

    [Fact]
    public void Load_WithoutChunkSide_IsRejectedByName()
    {
        AssertRejected(parameters: null);
    }

    [Fact]
    public void ContentHash_AnotherChunkSide_Differs()
    {
        Assert.NotEqual(HashOf(16), HashOf(32));
    }

    private static string HashOf(int chunkSideCells)
    {
        var entry = new ContentEntry<WaterCoreParameters>(
            "water_core", new WaterCoreParameters(chunkSideCells), ContentLoader.BaseOrigin);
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

    private void AssertRejected(string? parameters)
    {
        var errors = Assert.Throws<ContentLoadException>(() => Load(parameters)).Errors;

        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Equal((WaterCoreBinding.DataPath, ChunkSide), (error.File, error.Key)));
    }

    private ContentSet Load(string? parameters)
    {
        var loader = new ContentLoader(_folder.FullName, [], [], parameters: [WaterCoreBinding.Parameters]);
        var data = Path.Combine(_folder.FullName, WaterCoreBinding.DataPath);
        Directory.CreateDirectory(Path.GetDirectoryName(data)!);
        File.Copy(
            Path.Combine(DataFolderTests.Find(), SchemaPath), Path.Combine(_folder.FullName, SchemaPath), overwrite: true);
        string[] lines = ["\"$schema\": \"core.schema.json\"", "\"schema_version\": 1"];
        File.WriteAllText(data, "{" + string.Join(",\n", parameters is null ? lines : [.. lines, parameters]) + "}");
        return loader.Load();
    }
}
