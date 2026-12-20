using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The column-fill cap and the tool-region margin of data/ (herramientas 030; TR-trazado-010).</summary>
public sealed class ToolRegionDataTests : IDisposable
{
    private const string ColumnFills = "column_fills_depth_max";
    private const string RegionMargin = "tool_region_margin_chunks";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-toolregion-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_ColumnFillsDepthMax_HasTheProvisionalValue() =>
        Assert.Equal(8, ParametersOf(DataFolderTests.LoadBaseGame()).ColumnFillsDepthMax);

    [Fact]
    public void BaseData_ToolRegionMarginChunks_HasTheProvisionalValue() =>
        Assert.Equal(1, ParametersOf(DataFolderTests.LoadBaseGame()).ToolRegionMarginChunks);

    // Story 018b-1b: the replica of the tool in the game reads the same two values the publisher reads.
    [Fact]
    public void ToolRegion_OfTheBaseGame_GivesTheMarginAndTheFillDepthsOfTheTerraformingData()
    {
        var parameters = ParametersOf(DataFolderTests.LoadBaseGame());

        var region = BaseGameContent.ToolRegion(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(
            new ToolRegionData(parameters.ToolRegionMarginChunks, parameters.ColumnFillsDepthMax), region);
    }

    [Theory]
    [InlineData(nameof(TerraformingParameters.ColumnFillsDepthMax))]
    [InlineData(nameof(TerraformingParameters.ToolRegionMarginChunks))]
    public void RegionKeys_AreRequiredMembers(string property) =>
        Assert.NotNull(Attribute.GetCustomAttribute(
            typeof(TerraformingParameters).GetProperty(property)!,
            typeof(System.Runtime.CompilerServices.RequiredMemberAttribute)));

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(ColumnFills)]
    [InlineData(RegionMargin)]
    public void Load_AMissingKey_FailsNamingIt(string key)
    {
        var errors = ErrorsAfter(root => Assert.True(root.Remove(key)));

        Assert.Contains(errors, error => error.ToString()!.Contains(key, StringComparison.Ordinal));
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(ColumnFills, 0)]
    [InlineData(ColumnFills, 65)]
    [InlineData(RegionMargin, 0)]
    [InlineData(RegionMargin, 9)]
    public void Load_AValueOutOfRange_FailsNamingTheKey(string key, int value)
    {
        var errors = ErrorsAfter(root => root[key] = value);

        Assert.Contains(errors, error => error.ToString()!.Contains(key, StringComparison.Ordinal));
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(ColumnFills, 1)]
    [InlineData(ColumnFills, 64)]
    [InlineData(RegionMargin, 1)]
    [InlineData(RegionMargin, 8)]
    public void Load_AValueOnTheBoundary_IsAccepted(string key, int value) =>
        Assert.Empty(ErrorsAfter(root => root[key] = value));

    [Fact]
    public void WriteCanonical_EachValueChangesTheHash()
    {
        var baseline = HashOf(ParametersOf(DataFolderTests.LoadBaseGame()));
        var deeper = ParametersOf(DataFolderTests.LoadBaseGame()) with { ColumnFillsDepthMax = 9 };
        var wider = ParametersOf(DataFolderTests.LoadBaseGame()) with { ToolRegionMarginChunks = 2 };

        Assert.NotEqual(baseline, HashOf(deeper));
        Assert.NotEqual(baseline, HashOf(wider));
        Assert.NotEqual(HashOf(deeper), HashOf(wider));
    }

    private static string HashOf(TerraformingParameters parameters)
    {
        var table = new ContentTable<TerraformingParameters>(
            [new ContentEntry<TerraformingParameters>(TerraformingBinding.Name, parameters, "test")]);
        return ContentSet.Create(new Dictionary<string, object> { [TerraformingBinding.Name] = table }).Hash;
    }

    private static TerraformingParameters ParametersOf(ContentSet content)
    {
        var table = (IContentTable<TerraformingParameters>)content.Tables[TerraformingBinding.Name];
        return table.Get(table.IdOf(TerraformingBinding.Name));
    }

    private List<ContentError> ErrorsAfter(Action<JsonObject> edit)
    {
        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        var path = Path.Combine(DataFolderTests.Find(), TerraformingBinding.DataPath);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(path), null, options)!.AsObject();
        edit(root);
        File.WriteAllText(Path.Combine(_folder.FullName, TerraformingBinding.DataPath), root.ToJsonString());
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
