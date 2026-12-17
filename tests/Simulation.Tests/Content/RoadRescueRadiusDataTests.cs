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

/// <summary>The rescue radius of the roads (rule 8 and "Parameters" of the roads specification).</summary>
public sealed class RoadRescueRadiusDataTests
{
    private const string Key = "rescue_max_radius_m";

    [Fact]
    public void BaseData_RescueMaxRadius_HasTheApprovedValue()
    {
        Assert.Equal(20, BaseMovement().RescueMaxRadiusM);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("4")]
    [InlineData("101")]
    public void Load_RescueMaxRadiusMissingOrOutOfRange_IsRejectedNamingTheKey(string? value)
    {
        var failure = Record.Exception(() => LoadWith(value));

        var errors = Assert.IsType<ContentLoadException>(failure).Errors;
        Assert.Contains(errors, error => error.ToString()!.Contains(Key, System.StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("5")]
    [InlineData("100")]
    public void Load_RescueMaxRadiusAtTheEndsOfTheRange_IsAccepted(string value)
    {
        Assert.Null(Record.Exception(() => LoadWith(value)));
    }

    [Fact]
    public void WriteCanonical_TablesThatDifferOnlyInTheRescueMaxRadius_HaveDifferentHashes()
    {
        var movement = BaseMovement();

        Assert.NotEqual(
            HashOf(movement with { RescueMaxRadiusM = 20 }), HashOf(movement with { RescueMaxRadiusM = 21 }));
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
        var folder = Directory.CreateTempSubdirectory("thegrass-road-rescue-");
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
