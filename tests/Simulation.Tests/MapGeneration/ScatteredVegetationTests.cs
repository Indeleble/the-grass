using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The stand, the riverside and the scattered plants (rule 8; CA-11d to CA-11g, CA-11o and CA-11p).</summary>
public sealed class ScatteredVegetationTests
{
    private const double CellM = 2;
    private const double HectareM2 = 10_000;

    private static readonly string[] Substrates = ["clay", "gravel", "rock", "sand", "silt"];

    private static readonly Lazy<VegetationCatalogue> Catalogue = new(StarterVegetationTests.LoadCatalogue);

    private static readonly Lazy<Sown> Base = new(() => Sow("valle-1", MapTestData.Base));

    [Fact]
    public void Plants_ComeBySetAndNeverShareACell()
    {
        var plants = Base.Value.Plants;

        Assert.Equal(plants.Select(plant => plant.Set).Order(), plants.Select(plant => plant.Set));
        Assert.Equal(plants.Count, plants.Select(plant => plant.Cell).Distinct().Count());
        Assert.All(Enum.GetValues<PlantSet>(), set => Assert.Contains(plants, plant => plant.Set == set));
        Assert.All(plants, plant =>
        {
            var species = Catalogue.Value.Species[plant.Species];
            Assert.InRange(plant.AgeYears, species.MinPlacementAgeYears, species.MaxPlacementAgeYears);
            Assert.True(Base.Value.Viability.IsViable(plant.Cell, plant.Species));
        });
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void Stand_HasItsPlantsNearTheStartOutsideTheFlatAndNeverCrowded()
    {
        foreach (var seed in new[] { "valle-1", "valle-2", "valle-3" })
        {
            var sown = seed == "valle-1" ? Base.Value : Sow(seed, MapTestData.Base);
            var values = MapTestData.Base.Vegetation;
            var start = sown.Skeleton.Start.Centre;
            var cleared = MapTestData.Base.Start.StartFlatRadiusM + MapTestData.Base.Start.FinishingBlendWidthM;
            var stand = sown.Of(PlantSet.PricklyPearStand);
            var places = stand.Select(plant => sown.CentreOf(plant.Cell)).ToList();

            Assert.Equal(values.MinNopalPatchPlants, stand.Count);
            Assert.InRange(stand.Count, 0, values.MaxNopalPatchPlants);
            Assert.All(stand, plant => Assert.Equal("prickly_pear", Catalogue.Value.SpeciesIds[plant.Species]));
            Assert.All(places, at => Assert.InRange(at.DistanceTo(start), cleared, values.NopalPatchRadiusM));

            // The hectare about each plant.
            var radius = Math.Sqrt(HectareM2 / Math.PI);
            Assert.All(places, at => Assert.True(
                places.Count(other => other.DistanceTo(at) <= radius) <= values.MaxNopalPatchDensityPerHa));
        }
    }

    [Fact]
    public void Scattered_AreAboutTheirDensityOverTheViableGroundOutsideTheStartZone()
    {
        var sown = Base.Value;
        var data = MapTestData.Base;
        var start = sown.Skeleton.Start.Centre;
        var pond = Enumerable.Range(0, sown.Forms.Length)
            .Where(cell => sown.Forms[cell] == ValleyForm.Pond)
            .Select(sown.CentreOf)
            .MinBy(start.DistanceTo);
        var radius = data.Vegetation.StartVegetationRadiusM;
        bool Outside(int cell) =>
            sown.CentreOf(cell).DistanceTo(start) > radius && sown.CentreOf(cell).DistanceTo(pond) > radius;
        var kinds = Enumerable.Range(0, Catalogue.Value.Species.Count)
            .Where(kind => Catalogue.Value.Species[kind].IsXerophyte && !Catalogue.Value.Species[kind].FormsStartPatch)
            .ToList();
        var viable = Enumerable.Range(0, sown.Forms.Length)
            .Count(cell => kinds.Exists(kind => sown.Viability.IsViable(cell, kind)) && Outside(cell));
        var expected = Math.Round(data.Vegetation.ScatteredXerophytesPerHa * viable * CellM * CellM / HectareM2);
        var scattered = sown.Of(PlantSet.Scattered);

        Assert.True(expected >= 100);
        Assert.InRange(scattered.Count, 0.8 * expected, 1.2 * expected);
        Assert.All(scattered, plant => Assert.Contains(plant.Species, kinds));
        Assert.All(scattered, plant => Assert.True(Outside(plant.Cell)));
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void WithoutDensity_ThereAreNoScatteredPlants()
    {
        var data = MapTestData.Base with
        {
            Vegetation = MapTestData.Base.Vegetation with { ScatteredXerophytesPerHa = 0 },
        };

        Assert.Empty(Sow("valle-1", data).Of(PlantSet.Scattered));
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void GroundNoSpeciesAdmits_HasNoPlants()
    {
        var sown = Base.Value;

        Assert.DoesNotContain(Catalogue.Value.Species, species => species.Substrates.Contains("rock"));
        Assert.All(
            sown.Plants, plant => Assert.NotEqual("rock", sown.Column.SubstrateIds[sown.Column.TopLayer[plant.Cell]]));
    }

    [Fact]
    public void Riparian_GrowBesideTheChannelOrThePondAtTheirDensity()
    {
        var sown = Base.Value;
        var values = MapTestData.Base.Vegetation;
        var wet = sown.Water.Channel.Concat(sown.Water.Pond).Select(sown.CentreOf).ToList();
        var riparian = sown.Of(PlantSet.Riparian);

        Assert.NotEmpty(riparian);
        Assert.All(riparian, plant =>
        {
            Assert.False(Catalogue.Value.Species[plant.Species].IsXerophyte);
            Assert.True(wet.Min(sown.CentreOf(plant.Cell).DistanceTo) <= values.RiparianWidthM);
        });
        if (riparian.Count >= 100)
        {
            // The strip is about its width on each side of 4 km of channel.
            var hectares = 2 * values.RiparianWidthM * MapTestData.Base.River.MapSizeM / HectareM2;
            Assert.InRange(riparian.Count / hectares, 0.8 * values.RiparianDensityPerHa, 1.2 * values.RiparianDensityPerHa);
        }
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void SameSeed_GivesTheSameSets() =>
        Assert.Equal(Base.Value.Plants, Sow("valle-1", MapTestData.Base).Plants);

    private static Sown Sow(string seed, MapGenerationData data)
    {
        // A fresh map: the steps leave their results on the draft.
        var map = FinishedMaps.Finish(seed, null);
        var skeleton = map.Draft.Skeleton!;
        var column = new StrataAssignment(new StrataParameters(Substrates, 1))
            .Assign(data, skeleton, map.After, CancellationToken.None);
        var water = StaticWaterMap.Of(skeleton, map.After);
        var draft = new MapDraft(new MapGenerationRequest(seed, data.River.MapSizeM, data))
        {
            Skeleton = skeleton,
            Relief = map.After,
            Column = column,
            Water = water,
        };
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        new VegetationStep(purposes, Catalogue.Value).Run(draft, CancellationToken.None);
        return new Sown(
            skeleton, map.After, column, water, new PlantViability(map.After, column, water, Catalogue.Value),
            draft.Plants);
    }

    private sealed record Sown(
        MapSkeleton Skeleton,
        MapRelief Relief,
        ColumnBase Column,
        StaticWaterMap Water,
        PlantViability Viability,
        IReadOnlyList<GeneratedPlant> Plants)
    {
        public ValleyForm[] Forms => Relief.Forms;

        public MapPoint CentreOf(int cell) =>
            new(((cell % Relief.SideCells) + 0.5) * CellM, ((cell / Relief.SideCells) + 0.5) * CellM);

        public IReadOnlyList<GeneratedPlant> Of(PlantSet set) => [.. Plants.Where(plant => plant.Set == set)];
    }
}
