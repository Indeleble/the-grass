using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The road type that lays footbridges (roads rule 9, story caminos-029d-1).</summary>
public sealed class RoadTypeFootbridgeTests : IDisposable
{
    private const string DirtRoad = "dirt_road";
    private const string Footbridge = "footbridge";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-road-footbridge-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_DirtRoad_IsStillTheFirstTypeAndNotAFootbridge()
    {
        var table = TypesOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(0, table.IdOf(DirtRoad));
        Assert.False(table.Get(table.IdOf(DirtRoad)).IsFootbridge);
    }

    [Fact]
    public void BaseData_Footbridge_IsTheSecondTypeAndMarked()
    {
        var table = TypesOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(1, table.IdOf(Footbridge));
        Assert.True(table.Get(1).IsFootbridge);
    }

    // The specification counts the deck as a dirt road in slope and surface factor.
    [Fact]
    public void BaseData_Footbridge_CopiesTheValuesOfTheDirtRoad()
    {
        var table = TypesOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(table.Get(0) with { IsFootbridge = true }, table.Get(table.IdOf(Footbridge)));
    }

    [Fact]
    public void ContentHash_TheFootbridgeMark_ChangesIt()
    {
        var marked = HashOfTypes(list => { });
        var unmarked = HashOfTypes(list => list[1]!.AsObject().Remove("footbridge"));

        Assert.NotEqual(marked, unmarked);
    }

    [Fact]
    public void Load_NoTypeMarked_Passes()
    {
        var errors = ErrorsOf(list => list[1]!.AsObject().Remove("footbridge"));

        Assert.Empty(errors);
    }

    [Fact]
    public void Load_OneTypeMarked_Passes()
    {
        var errors = ErrorsOf(list => { });

        Assert.Empty(errors);
    }

    [Fact]
    public void Load_TwoTypesMarked_IsRejectedNamingTheSecondOne()
    {
        var error = Assert.Single(ErrorsOf(list => list[0]!["footbridge"] = true));

        Assert.Equal(RoadTypeBinding.DataPath, error.File);
        Assert.Contains($"'{Footbridge}'", error.Reason, StringComparison.Ordinal);
        Assert.Contains($"'{DirtRoad}'", error.Reason, StringComparison.Ordinal);
    }

    private static IContentTable<RoadType> TypesOf(ContentSet content) =>
        (IContentTable<RoadType>)content.Tables[RoadTypeBinding.Name];

    private string HashOfTypes(Action<JsonArray> edit) => Loader(edit).Load().Hash.ToString();

    private List<ContentError> ErrorsOf(Action<JsonArray> edit)
    {
        try
        {
            Loader(edit).Load();
            return [];
        }
        catch (ContentLoadException failure)
        {
            return failure.Errors.ToList();
        }
    }

    private ContentLoader Loader(Action<JsonArray> editTypes)
    {
        Write(RoadTypeBinding.DataPath, root => editTypes(root[RoadTypeBinding.Name]!.AsArray()));
        Write(RoadLimitsBinding.DataPath, root => { });
        return new ContentLoader(
            _folder.FullName, [RoadTypeBinding.Table], [new RoadTypeValidator()],
            parameters: [RoadLimitsBinding.Parameters]);
    }

    private void Write(string relative, Action<JsonObject> edit)
    {
        var source = DataFolderTests.Find();
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(source, relative)), null, options)!.AsObject();
        edit(root);

        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(relative, ".schema.json");
        File.Copy(Path.Combine(source, schema), Path.Combine(_folder.FullName, schema), overwrite: true);
        File.WriteAllText(target, root.ToJsonString());
    }
}
