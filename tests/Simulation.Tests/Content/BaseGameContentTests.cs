using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The single list of the base game that the entry points load (montaje story 004).</summary>
public sealed class BaseGameContentTests
{
    // CA-MON004-1: that the hash is the one SimCli printed with its own list is in the story's evidence.
    [Fact]
    public void Load_RealData_LeavesThePresentationTablesOutOfTheContentSet()
    {
        var content = BaseGameContent.Load(DataFolderTests.Find());

        Assert.NotEmpty(content.Tables);
        Assert.False(content.Tables.ContainsKey(DayBandsBinding.Name));
    }

    // Story obras-hidraulicas 016a: the tool traces the earth ditch, of 0.2 to 1 m and 0.5 x 0.5 m to start with.
    [Fact]
    public void ToolDitch_RealData_IsTheEarthDitchWithItsSizes()
    {
        var ditch = BaseGameContent.ToolDitch(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        var type = ditch.Types.Get(ditch.TypeId);

        Assert.Equal("earth", ditch.Types.TextIdOf(ditch.TypeId));
        Assert.Equal((20, 100, 50, 5_000), (type.MinWidthCm, type.MaxWidthCm, type.WidthCm, type.DepthUnits));
    }

    // CA-MON004-2
    [Fact]
    public void SimCli_Source_HasNoListOfItsOwn()
    {
        var root = Directory.GetParent(DataFolderTests.Find())!.FullName;

        var source = File.ReadAllText(Path.Combine(root, "tools", "SimCli", "Program.cs"));

        Assert.Contains("BaseGameContent.Load(", source, StringComparison.Ordinal);
        // The names of the loaded tables are still its to read: what it may not do is list what is loaded.
        Assert.All(
            ["ContentLoader(", "Binding.Table", "Binding.Parameters", "TableBinding", "ParameterBinding", "Validator"],
            own => Assert.DoesNotContain(own, source, StringComparison.Ordinal));
    }

    // CA-MON004-3: a data file that the list did not bind could go without anything saying so, and a
    // binding without its file already fails the load of the real folder.
    [Trait("Category", "Slow")]
    [Fact]
    public void Load_WithoutAnyOneDataFile_NamesIt()
    {
        var files = Directory
            .EnumerateFiles(DataFolderTests.Find(), "*.jsonc", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(DataFolderTests.Find(), path).Replace(Path.DirectorySeparatorChar, '/'))
            .ToList();
        Assert.Contains(DayBandsBinding.DataPath, files);
        var folder = Directory.CreateTempSubdirectory("thegrass-base-");
        try
        {
            DataCopy.Of(DataFolderTests.Find(), folder.FullName);
            foreach (var file in files)
            {
                var path = Path.Combine(folder.FullName, file);
                var text = File.ReadAllBytes(path);
                File.Delete(path);

                var failure = Assert.Throws<ContentLoadException>(() => BaseGameContent.Load(folder.FullName));

                Assert.Contains(failure.Errors, error => error.File == file);
                File.WriteAllBytes(path, text);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
