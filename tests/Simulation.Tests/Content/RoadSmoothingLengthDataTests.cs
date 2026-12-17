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

/// <summary>The smoothing length of the road elevation ("Parameters" of the roads specification).</summary>
public sealed class RoadSmoothingLengthDataTests
{
    private const string Key = "smoothing_length_m";

    [Fact]
    public void BaseData_SmoothingLength_HasTheApprovedValue()
    {
        Assert.Equal(8, BaseMovement().SmoothingLengthM);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1")]
    [InlineData("31")]
    public void Load_SmoothingLengthMissingOrOutOfRange_IsRejectedNamingTheKey(string? value)
    {
        var failure = Record.Exception(() => LoadWith(value));

        var errors = Assert.IsType<ContentLoadException>(failure).Errors;
        Assert.Contains(errors, error => error.ToString()!.Contains(Key, System.StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("2")]
    [InlineData("30")]
    public void Load_SmoothingLengthAtTheEndsOfTheRange_IsAccepted(string value)
    {
        Assert.Null(Record.Exception(() => LoadWith(value)));
    }

    [Fact]
    public void WriteCanonical_TablesThatDifferOnlyInTheSmoothingLength_HaveDifferentHashes()
    {
        var movement = BaseMovement();

        Assert.NotEqual(
            HashOf(movement with { SmoothingLengthM = 8 }), HashOf(movement with { SmoothingLengthM = 9 }));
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
        var folder = Directory.CreateTempSubdirectory("thegrass-road-smoothing-");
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
