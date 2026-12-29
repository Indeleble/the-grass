using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

// Story caminos 037: how a footbridge is drawn is data of the drawn terrain.
public sealed class TerrainViewFootbridgeTests : IDisposable
{
    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-footbridge-view-");

    public TerrainViewFootbridgeTests()
    {
        foreach (var file in Directory.EnumerateFiles(DataFolderTests.Find(), "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(_copy.FullName, Path.GetRelativePath(DataFolderTests.Find(), file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public void Dispose() => _copy.Delete(recursive: true);

    private string DataFile => Path.Combine(_copy.FullName, TerrainViewBinding.DataPath);

    [Fact]
    public void BaseData_TerrainView_HasTheLookOfTheFootbridge() => Assert.Equal(
        new FootbridgeView(150, 200, new TerrainColour(0x8b, 0x6b, 0x45)), View().Footbridge);

    [Theory]
    [InlineData("footbridge_deck_thickness_mm")]
    [InlineData("footbridge_pier_side_mm")]
    [InlineData("footbridge_colour")]
    public void Load_FootbridgeValueThatIsMissing_IsRejectedNamingIt(string name)
    {
        Rewrite(name, string.Empty);

        AssertRejected(name);
    }

    [Theory]
    [InlineData("footbridge_deck_thickness_mm", "0")]
    [InlineData("footbridge_pier_side_mm", "0")]
    [InlineData("footbridge_colour", "\"brown\"")]
    public void Load_FootbridgeValueOutOfShape_IsRejectedNamingIt(string name, string value)
    {
        Rewrite(name, $"\"{name}\": {value},");

        AssertRejected(name);
    }

    // A file of version 3, as the base game shipped it before 037, gets the footbridge 037 shipped with.
    [Fact]
    public void Load_VersionThree_IsMigratedWithTheFootbridgeOfTheBaseGame()
    {
        foreach (var name in new[] { "footbridge_deck_thickness_mm", "footbridge_pier_side_mm", "footbridge_colour" })
        {
            Rewrite(name, string.Empty);
        }

        File.WriteAllText(
            DataFile,
            File.ReadAllText(DataFile).Replace("\"schema_version\": 6", "\"schema_version\": 3", StringComparison.Ordinal));

        Assert.Equal(new FootbridgeView(150, 200, new TerrainColour(0x8b, 0x6b, 0x45)), View().Footbridge);
    }

    private TerrainView View() => BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(_copy.FullName));

    // The line of a value of the file, which is one per line.
    private void Rewrite(string name, string line) => File.WriteAllLines(
        DataFile,
        File.ReadAllLines(DataFile).Select(
            old => old.TrimStart().StartsWith($"\"{name}\":", StringComparison.Ordinal) ? line : old).ToArray());

    private void AssertRejected(string name)
    {
        var error = Assert.Single(Assert.Throws<ContentLoadException>(() => View()).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }
}
