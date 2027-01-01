using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Story tools 088d3a: the material of a new free wall, as the tool takes it.</summary>
public sealed class WallMaterialDataTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-wallmaterial-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-H088d3a-material: stone comes before wood in the ordinal order of the terraforming.
    [Fact]
    public void ToolWall_OfTheBaseGame_IsStoneWithItsTallestWall() =>
        Assert.Equal(
            new ToolWallData(0, 3), BaseGameContent.ToolWall(BaseGameContent.LoadWithPresentation(DataFolderTests.Find())));

    // CA-H088d3a-material
    [Fact]
    public void ToolWall_WithAnotherDefaultMaterial_IsThatOne()
    {
        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        var path = Path.Combine(_folder.FullName, DrawingToolBinding.DataPath);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(path), null, options)!.AsObject();
        root["drawing"]!.AsArray()[0]!["default_wall_material"] = "wood";
        File.WriteAllText(path, root.ToJsonString());

        var wall = BaseGameContent.ToolWall(BaseGameContent.LoadWithPresentation(_folder.FullName));

        Assert.Equal(new ToolWallData(1, 1.5), wall);
    }
}
