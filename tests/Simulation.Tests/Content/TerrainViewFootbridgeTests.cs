using System;
using System.IO;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

// Story caminos 037: how a footbridge is drawn is data of the drawn terrain.
public sealed class TerrainViewFootbridgeTests : TerrainViewFileTests
{
    public TerrainViewFootbridgeTests()
        : base("thegrass-footbridge-view-")
    {
    }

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
            File.ReadAllText(DataFile).Replace("\"schema_version\": 7", "\"schema_version\": 3", StringComparison.Ordinal));

        Assert.Equal(new FootbridgeView(150, 200, new TerrainColour(0x8b, 0x6b, 0x45)), View().Footbridge);
    }
}
