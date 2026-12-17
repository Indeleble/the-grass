using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The work to remove a plant ("Parameters" of the terraforming specification).</summary>
public sealed class PlantRemovalDataTests : IDisposable
{
    private const string Key = "plant_removal_h";
    private const long HourMs = 3_600_000;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-plant-removal-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_PlantRemoval_HasTheApprovedValue()
    {
        Assert.Equal(new Duration(HourMs), BaseParameters().PlantRemoval);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("9")]
    public void Load_PlantRemovalMissingOrOutOfRange_IsRejectedNamingTheKey(string? value)
    {
        var errors = ErrorsWith(value);

        Assert.Contains(errors, error => error.ToString()!.Contains(Key, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("0.1")]
    [InlineData("8")]
    public void Load_PlantRemovalAtTheEndsOfTheRange_IsAccepted(string value)
    {
        Assert.Empty(ErrorsWith(value));
    }

    [Fact]
    public void WriteCanonical_TablesThatDifferOnlyInThePlantRemoval_HaveDifferentHashes()
    {
        var parameters = BaseParameters();

        Assert.NotEqual(
            HashOf(parameters with { PlantRemoval = new Duration(HourMs) }),
            HashOf(parameters with { PlantRemoval = new Duration(2 * HourMs) }));
    }

    private static string HashOf(TerraformingParameters parameters)
    {
        var entry = new ContentEntry<TerraformingParameters>(
            TerraformingBinding.Name, parameters, ContentLoader.BaseOrigin);
        return ContentSet.Create(new Dictionary<string, object>
        {
            [TerraformingBinding.Name] = new ContentTable<TerraformingParameters>([entry]),
        }).Hash;
    }

    private static TerraformingParameters BaseParameters()
    {
        var table = SessionBase.TableOf<TerraformingParameters>(DataFolderTests.LoadBaseGame());
        return table.Get(table.IdOf(TerraformingBinding.Name));
    }

    // null removes the key; any other text replaces its value.
    private List<ContentError> ErrorsWith(string? value)
    {
        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        var path = Path.Combine(_folder.FullName, TerraformingBinding.DataPath);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(path), null, options)!.AsObject();
        if (value is null)
        {
            root.Remove(Key);
        }
        else
        {
            root[Key] = JsonNode.Parse(value);
        }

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
