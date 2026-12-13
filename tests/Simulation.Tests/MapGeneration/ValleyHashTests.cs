using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The delivered map, its hash and a chunk made again (CA-01, CA-02, CA-17a and CA-17b).</summary>
public sealed class ValleyHashTests(ITestOutputHelper output)
{
    private static readonly string[] Substrates = ["clay", "gravel", "rock", "sand", "silt"];

    private static readonly Lazy<VegetationCatalogue> Catalogue = new(StarterVegetationTests.LoadCatalogue);

    private static readonly Lazy<GeneratedMap> Base = new(() => Generate("valle-1", MapTestData.Base));

    [Trait("Category", "Slow")]
    [Fact]
    public void SameSeedAndData_GiveTheSameHash()
    {
        Assert.NotEqual(0UL, Base.Value.ValleyHash);
        Assert.Equal(Base.Value.ValleyHash, Generate("valle-1", MapTestData.Base).ValleyHash);
    }

    // A change here is a change of the output with the same data: raise GeneratorVersion with it.
    [Trait("Category", "Slow")]
    [Fact]
    public void GoldenHashes_OnlyChangeWithTheGeneratorVersion()
    {
        var second = Generate("valle-2", MapTestData.Base);

        Assert.Equal(
            (5, "CB6CFE5519777441", "0A9AE32426D68831"),
            (GeneratedMap.GeneratorVersion, $"{Base.Value.ValleyHash:X16}", $"{second.ValleyHash:X16}"));
    }

    [Fact(Explicit = true)]
    public void HundredSeeds_GiveHundredHashes()
    {
        var hashes = new HashSet<ulong>();
        foreach (var seed in MapTestData.Seeds)
        {
            var hash = Generate(seed, MapTestData.Base).ValleyHash;
            output.WriteLine($"{seed} {hash:X16}");
            hashes.Add(hash);
        }

        Assert.Equal(MapTestData.Seeds.Count, hashes.Count);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void AParameterChangedByAMod_IsApplied()
    {
        var data = MapTestData.Base with { Landforms = MapTestData.Base.Landforms with { SideWadis = 7 } };

        var map = Generate("valle-1", data);

        Assert.Equal(7, map.Content!.Skeleton.Wadis.Streams.Count);
        Assert.Equal(map.ValleyHash, Generate("valle-1", data).ValleyHash);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void ALaterPhaseChanged_LeavesTheEarlierOnesAsTheyWere()
    {
        var data = MapTestData.Base with
        {
            Vegetation = MapTestData.Base.Vegetation with { ScatteredXerophytesPerHa = 1 },
        };

        var changed = Generate("valle-1", data).Content!;
        var original = Base.Value.Content!;

        Assert.Equal(original.Relief.Heights, changed.Relief.Heights);
        Assert.Equal(original.Column.TopLayer, changed.Column.TopLayer);
        Assert.Equal(original.Column.Bottom, changed.Column.Bottom);
        Assert.Equal(original.Column.BottomTop, changed.Column.BottomTop);
        Assert.Equal(original.Water.Channel, changed.Water.Channel);
        Assert.Equal(original.Water.Wadis, changed.Water.Wadis);
        Assert.Equal(original.Water.Meanders, changed.Water.Meanders);
        Assert.Equal(original.Water.Pond, changed.Water.Pond);
        Assert.NotEqual(original.Plants.Count, changed.Plants.Count);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void EveryChunkMadeAgain_IsThatOfTheWholeGeneration()
    {
        var content = Base.Value.Content!;
        var data = MapTestData.Base;
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        var noise = new GradientNoise(
            new Rolls(new KeyedRandom(Base.Value.Seed), purposes.ForNoise), data.River.MapSizeM, data.TechnicalShape);
        var regeneration = new ChunkRegeneration(content.Skeleton, data, noise, content.Relief.Corrections);
        var side = content.Relief.SideCells;
        var across = side / ChunkRelief.ChunkSideCells;
        var different = new List<int>();

        for (var chunk = 0; chunk < across * across; chunk++)
        {
            var again = regeneration.Compute(chunk);
            for (var i = 0; i < again.Heights.Length; i++)
            {
                var cell = ChunkRelief.CellOf(chunk, i, side);
                if (again.Heights[i] != content.Relief.Heights[cell] || again.Forms[i] != content.Relief.Forms[cell]
                    || again.Reference[i] != content.Column.Reference[cell])
                {
                    different.Add(cell);
                }
            }
        }

        Assert.Empty(different.Take(5));
    }

    private static GeneratedMap Generate(string seed, MapGenerationData data)
    {
        var generator = MapGenerator.Create(
            RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds),
            MapTestData.BankFlatWidthM,
            new StrataParameters(Substrates, 1),
            Catalogue.Value);
        return generator.Generate(
            new MapGenerationRequest(seed, data.River.MapSizeM, data), null, CancellationToken.None);
    }
}
