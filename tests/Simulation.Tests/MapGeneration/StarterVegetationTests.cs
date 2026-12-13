using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The starter plants (rule 8; CA-11a, CA-11b, CA-11c, CA-11j and CA-11l).</summary>
public sealed class StarterVegetationTests
{
    private const double CellM = 2;

    private static readonly string[] Substrates = ["clay", "gravel", "rock", "sand", "silt"];

    // "factor_calendario" with the base data.
    private static readonly Ratio Factor = new(487, 80);

    private static readonly Lazy<VegetationCatalogue> BaseCatalogue = new(LoadCatalogue);

    private static readonly Dictionary<string, Sown> Kept = [];

    [Fact]
    public void EveryPlant_IsOfASpeciesViableWhereItStands()
    {
        var sown = Sow("valle-1");
        var species = BaseCatalogue.Value.Species;
        var wet = sown.Water.Channel.Concat(sown.Water.Pond).Select(cell => CentreOf(cell, sown.Side)).ToList();

        Assert.NotEmpty(sown.Plants);
        Assert.All(sown.Plants, plant =>
        {
            var kind = species[plant.Species];
            var at = CentreOf(plant.Cell, sown.Side);
            var toWater = wet.Min(at.DistanceTo);

            Assert.Contains(sown.Column.SubstrateIds[sown.Column.TopLayer[plant.Cell]], kind.Substrates);
            Assert.InRange(toWater, kind.MinWaterDistanceM, kind.MaxWaterDistanceM);
            Assert.DoesNotContain(plant.Cell, sown.Water.Channel.Concat(sown.Water.Pond));
            Assert.False(sown.Skeleton.Bench.Covers(at));
        });
        Assert.Equal(sown.Plants.Count, sown.Plants.Select(plant => plant.Cell).Distinct().Count());
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void EveryPlant_IsInTheDiscOfTheStartOrInThatOfThePond()
    {
        var sown = Sow("valle-1");
        var start = sown.Skeleton.Start.Centre;
        var pond = Enumerable.Range(0, sown.Forms.Length)
            .Where(cell => sown.Forms[cell] == ValleyForm.Pond)
            .Select(cell => CentreOf(cell, sown.Side))
            .MinBy(start.DistanceTo);
        var radius = MapTestData.Base.Vegetation.StartVegetationRadiusM;

        Assert.All(sown.Plants, plant =>
        {
            var at = CentreOf(plant.Cell, sown.Side);
            Assert.True(at.DistanceTo(start) <= radius || at.DistanceTo(pond) <= radius);
        });
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void Plants_AreOfTheSpeciesOfMostTimberUntilTimberAndFirewoodAreReached()
    {
        foreach (var seed in new[] { "valle-1", "valle-2", "valle-3" })
        {
            var plants = Sow(seed).Plants;
            var catalogue = BaseCatalogue.Value;
            var poplar = catalogue.Species[plants[0].Species];
            var values = MapTestData.Base.Vegetation;
            var timber = values.MinStartTimber.CubicCentimetres;
            var firewood = values.MinStartFirewood.CubicCentimetres * Factor.Numerator;

            Assert.All(plants, plant => Assert.Equal("poplar", catalogue.SpeciesIds[plant.Species]));
            Assert.All(plants, plant => Assert.Equal(PlantSet.Starter, plant.Set));
            Assert.InRange(plants.Count, 1, values.MaxStartPlants);
            Assert.True(plants.Count * poplar.Timber.CubicCentimetres >= timber);
            Assert.True(plants.Count * poplar.Firewood.CubicCentimetres * Factor.Denominator >= firewood);

            // Not one more than needed.
            var fewer = plants.Count - 1;
            Assert.True(
                fewer * poplar.Timber.CubicCentimetres < timber
                    || fewer * poplar.Firewood.CubicCentimetres * Factor.Denominator < firewood);
        }
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(1_000_000, 10)]
    [InlineData(0, 4)]
    public void WithOneSpecies_ThePlantsAreThoseTheLastAmountAsksFor(long minFirewoodCm3, int expected)
    {
        var data = MapTestData.Base with
        {
            Vegetation = MapTestData.Base.Vegetation with
            {
                MinStartTimber = new Volume(2_000_000),
                MinStartFirewood = new Volume(minFirewoodCm3),
            },
        };
        var poplar = BaseCatalogue.Value.Species[IndexOf("poplar")] with
        {
            Timber = new Volume(500_000),
            Firewood = new Volume(100_000),
        };
        var catalogue = new VegetationCatalogue(["poplar"], [poplar], new Ratio(1, 1));

        Assert.Equal(expected, Place(FinishedMaps.Of("valle-1"), data, catalogue).Plants.Count);
    }

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("plants")]
    [InlineData("density")]
    public void Caps_AreNeverPassed(string cap)
    {
        var values = MapTestData.Base.Vegetation;
        values = cap == "plants"
            ? values with { MaxStartPlants = 5 }
            : values with { MaxStartPlantDensityPerHa = 0.2 };
        var data = MapTestData.Base with { Vegetation = values };

        var count = Place(FinishedMaps.Of("valle-1"), data, BaseCatalogue.Value).Plants.Count;

        // Two discs of 300 m hold at most 56.6 hectares.
        Assert.InRange(count, 1, cap == "plants" ? 5 : 11);
    }

    [Fact]
    public void EveryPlant_IsAnAdultOfItsPlacementAges()
    {
        var plants = Sow("valle-1").Plants;

        Assert.All(plants, plant =>
        {
            var species = BaseCatalogue.Value.Species[plant.Species];
            Assert.InRange(plant.AgeYears, species.MinPlacementAgeYears, species.MaxPlacementAgeYears);
        });
        Assert.True(plants.Select(plant => plant.AgeYears).Distinct().Count() > 1);
    }

    [Fact]
    public void WithoutAViableSpecies_NothingIsForced()
    {
        var poplar = BaseCatalogue.Value.Species[IndexOf("poplar")] with { Substrates = [] };
        var catalogue = new VegetationCatalogue(["poplar"], [poplar], new Ratio(1, 1));

        Assert.Empty(Place(FinishedMaps.Of("valle-1"), MapTestData.Base, catalogue).Plants);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void SameSeed_GivesTheSamePlants()
    {
        var again = Place(FinishedMaps.Finish("valle-1", null), MapTestData.Base, BaseCatalogue.Value);

        Assert.Equal(Sow("valle-1").Plants, again.Plants);
    }

    private static int IndexOf(string id) => BaseCatalogue.Value.SpeciesIds.ToList().IndexOf(id);

    private static MapPoint CentreOf(int cell, int side) =>
        new(((cell % side) + 0.5) * CellM, ((cell / side) + 0.5) * CellM);

    internal static VegetationCatalogue LoadCatalogue()
    {
        var table = (IContentTable<PlantSpecies>)DataFolderTests.LoadBaseGame().Tables["species"];
        var ids = Enumerable.Range(0, table.Count).Select(table.TextIdOf).ToList();
        return new VegetationCatalogue(ids, [.. Enumerable.Range(0, table.Count).Select(table.Get)], Factor);
    }

    private static Sown Sow(string seed) =>
        Kept.TryGetValue(seed, out var sown)
            ? sown
            : Kept[seed] = Place(FinishedMaps.Of(seed), MapTestData.Base, BaseCatalogue.Value);

    private static Sown Place(FinishedMap map, MapGenerationData data, VegetationCatalogue catalogue)
    {
        var skeleton = map.Draft.Skeleton!;
        var column = new StrataAssignment(new StrataParameters(Substrates, 1))
            .Assign(data, skeleton, map.After, CancellationToken.None);
        var water = StaticWaterMap.Of(skeleton, map.After);
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        var plants = StarterVegetation.Place(
            data,
            skeleton,
            new PlantViability(map.After, column, water, catalogue),
            catalogue,
            new Rolls(new KeyedRandom(map.Draft.Seed), purposes.ForStarterPlants));
        return new Sown(skeleton, map.After.Forms, map.After.SideCells, column, water, plants);
    }

    private sealed record Sown(
        MapSkeleton Skeleton,
        ValleyForm[] Forms,
        int Side,
        ColumnBase Column,
        StaticWaterMap Water,
        IReadOnlyList<GeneratedPlant> Plants);
}
