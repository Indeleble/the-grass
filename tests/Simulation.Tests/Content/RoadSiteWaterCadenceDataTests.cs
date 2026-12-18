using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The reading cadence of the water sheet of the roads (rule 8 and "Parameters" of the roads specification).</summary>
public sealed class RoadSiteWaterCadenceDataTests
{
    private const string Key = "site_water_cadence_steps";

    [Fact]
    public void BaseData_SiteWaterCadence_HasTheProvisionalValue()
    {
        Assert.Equal(15, BaseMovement().SiteWaterCadenceSteps);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("4")]
    [InlineData("61")]
    public void Load_SiteWaterCadenceMissingOrOutOfRange_IsRejectedNamingTheKey(string? value)
    {
        var failure = Record.Exception(() => LoadWith(value));

        var errors = Assert.IsType<ContentLoadException>(failure).Errors;
        Assert.Contains(errors, error => error.ToString()!.Contains(Key, System.StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("5")]
    [InlineData("60")]
    public void Load_SiteWaterCadenceAtTheEndsOfTheRange_IsAccepted(string value)
    {
        Assert.Null(Record.Exception(() => LoadWith(value)));
    }

    [Fact]
    public void WriteCanonical_TablesThatDifferOnlyInTheSiteWaterCadence_HaveDifferentHashes()
    {
        var movement = BaseMovement();

        Assert.NotEqual(
            HashOf(movement with { SiteWaterCadenceSteps = 15 }), HashOf(movement with { SiteWaterCadenceSteps = 16 }));
    }

    private static string HashOf(RoadMovementParameters movement)
    {
        var entry = new ContentEntry<RoadMovementParameters>(
            RoadMovementBinding.Name, movement, ContentLoader.BaseOrigin);
        return ContentSet.Create(new System.Collections.Generic.Dictionary<string, object>
        {
            [RoadMovementBinding.Name] = new ContentTable<RoadMovementParameters>([entry]),
        }).Hash;
    }

    private static RoadMovementParameters BaseMovement()
    {
        var table = SessionBase.TableOf<RoadMovementParameters>(DataFolderTests.LoadBaseGame());
        return table.Get(table.IdOf(RoadMovementBinding.Name));
    }

    // null removes the key; any other text replaces its value.
    private static void LoadWith(string? value)
    {
        var folder = Directory.CreateTempSubdirectory("thegrass-road-cadence-");
        try
        {
            var root = BaseRoot(RoadMovementBinding.DataPath);
            if (value is null)
            {
                root.Remove(Key);
            }
            else
            {
                root[Key] = JsonNode.Parse(value);
            }

            Write(folder, RoadMovementBinding.DataPath, root);
            Write(folder, SubstrateBinding.DataPath, BaseRoot(SubstrateBinding.DataPath));
            new ContentLoader(
                folder.FullName, [SubstrateBinding.Table], [], parameters: [RoadMovementBinding.Parameters]).Load();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static void Write(DirectoryInfo folder, string relative, JsonObject root)
    {
        var target = Path.Combine(folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(relative, ".schema.json");
        File.Copy(Path.Combine(DataFolderTests.Find(), schema), Path.Combine(folder.FullName, schema));
        File.WriteAllText(target, root.ToJsonString());
    }

    private static JsonObject BaseRoot(string relative)
    {
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        return JsonNode.Parse(text, null, options)!.AsObject();
    }
}
