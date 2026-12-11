using System;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>The resources of the MVP in data/ (rule 12; recursos-y-materiales 003).</summary>
public sealed class MvpResourcesDataTests
{
    private static readonly string[] MvpIds =
        ["ash", "compost", "earth", "firewood", "food", "plant_residue", "sawdust", "stone", "wood"];

    private static readonly IContentTable<ResourceDefinition> Resources = Assert.IsAssignableFrom<
        IContentTable<ResourceDefinition>>(DataFolderTests.LoadBaseGame().Tables[ResourceCatalogBinding.Name]);

    [Fact]
    public void BaseData_Catalogue_HoldsTheResourcesOfTheMvp()
    {
        Assert.Equal(MvpIds, Enumerable.Range(0, Resources.Count).Select(Resources.TextIdOf).Order(StringComparer.Ordinal));
    }

    // CA-10 and CA-REC003-3: unit, mass and tags of each one.
    [Theory]
    [InlineData("earth", ResourceUnit.CubicMetre, 1_600_000, "fill")]
    [InlineData("stone", ResourceUnit.CubicMetre, 2_600_000, "construction")]
    [InlineData("wood", ResourceUnit.CubicMetre, 600_000, "construction")]
    [InlineData("firewood", ResourceUnit.CubicMetre, 600_000, "fuel")]
    [InlineData("plant_residue", ResourceUnit.CubicMetre, 800_000, "compostable")]
    [InlineData("food", ResourceUnit.Kilogram, 1_000, "food_item")]
    [InlineData("ash", ResourceUnit.CubicMetre, 600_000, "amendment")]
    [InlineData("sawdust", ResourceUnit.CubicMetre, 600_000, "compostable")]
    [InlineData("compost", ResourceUnit.CubicMetre, 800_000, "amendment")]
    public void BaseData_Resource_HasItsUnitMassAndTags(string id, ResourceUnit unit, long grams, string tags)
    {
        var resource = Of(id);

        Assert.Equal((unit, new Mass(grams)), (resource.Unit, resource.MassPerUnit));
        Assert.Equal(tags, string.Join(",", resource.Tags));
    }

    // CA-08d and CA-10: only earth has attributes.
    [Fact]
    public void BaseData_Earth_DeclaresItsSubstrateSoilOrganicMatterAndPh()
    {
        var attributes = Of("earth").Attributes;

        Assert.Equal(["organic_matter_pct", "ph", "soil", "substrate"], attributes.Select(attribute => attribute.Id));
        var organic = Assert.IsType<ContinuousAttributeDefinition>(attributes[0]);
        var ph = Assert.IsType<ContinuousAttributeDefinition>(attributes[1]);
        var soil = Assert.IsType<DiscreteAttributeDefinition>(attributes[2]);
        var substrate = Assert.IsType<DiscreteAttributeDefinition>(attributes[3]);
        Assert.Equal((0, 12), (organic.Minimum, organic.Maximum));
        Assert.Equal((3.5, 10), (ph.Minimum, ph.Maximum));
        Assert.Equal(["with", "without"], soil.Values);
        Assert.Equal(["clay", "gravel", "sand", "silt"], substrate.Values);
        Assert.All(MvpIds.Where(id => id != "earth"), id => Assert.Empty(Of(id).Attributes));
    }

    // CA-08d
    [Theory]
    [InlineData(10_000, true)]
    [InlineData(10_001, false)]
    public void BaseData_EarthWithAPhOutsideItsRange_IsRejected(long phThousandths, bool accepted)
    {
        var failure = Record.Exception(() => Lot.Create(
            Resources, "earth", 1, [("substrate", "silt"), ("soil", "with")], [("ph", phThousandths)]));

        Assert.Equal(accepted, failure is null);
    }

    [Fact]
    public void BaseData_Catalogue_HashesTheSameEveryTime()
    {
        Assert.Equal(DataFolderTests.LoadBaseGame().Hash, DataFolderTests.LoadBaseGame().Hash);
    }

    private static ResourceDefinition Of(string id) => Resources.Get(Resources.IdOf(id));
}
