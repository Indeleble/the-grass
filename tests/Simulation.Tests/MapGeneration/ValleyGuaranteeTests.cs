using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>
/// The guarantees of pruebas.md over the fixed seeds (generacion-del-mapa 019; CA-03 to CA-12, CA-04b and CA-27).
/// </summary>
public sealed class ValleyGuaranteeTests(ITestOutputHelper output)
{
    [Trait("Category", "Slow")]
    [Fact]
    public void Guarantees_HoldOnTheSeedsOfTheSuite() => AssertHold(ValleySeeds.Short, MapTestData.Base);

    public static TheoryData<string> HardSeeds => [.. ValleySeeds.Hard];

    [Trait("Category", "Slow")]
    [Theory]
    [MemberData(nameof(HardSeeds))]
    public void Guarantees_HoldOnTheHardSeeds(string seed) => AssertHold([seed], MapTestData.Base);

    // CA-04b: the extreme gradients of the channel.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(0.0002)]
    [InlineData(0.005)]
    public void Guarantees_HoldAtTheExtremeGradients(double gradient) =>
        AssertHold(ValleySeeds.Fixed.Take(4), WithGradient(gradient));

    // CA-05d with the steepest channel: a scarp cell beside a wadi (historia-028).
    [Trait("Category", "Slow")]
    [Fact]
    public void Guarantees_HoldOnTheSteepestChannelBesideAWadi() => AssertHold(["valle-65"], WithGradient(0.005));

    // CA-27: a channel deeper than what can be waded.
    [Trait("Category", "Slow")]
    [Fact]
    public void Guarantees_HoldWithADeepNarrowChannel() => AssertHold(ValleySeeds.Short.Take(1), DeepChannel());

    // CA-27 and CA-12d (1): the bank beside the mouth of a wadi.
    [Trait("Category", "Slow")]
    [Fact]
    public void Guarantees_HoldWithADeepChannelBesideTheMouthsOfTheWadis() =>
        AssertHold(["valle-3", "valle-6", "valle-23"], DeepChannel());

    [Fact(Explicit = true)]
    public void HundredSeeds_MeetTheGuarantees() => AssertHold(ValleySeeds.Fixed, MapTestData.Base);

    [Theory(Explicit = true)]
    [InlineData(0.0002)]
    [InlineData(0.005)]
    public void HundredSeeds_MeetTheGuaranteesAtTheExtremeGradients(double gradient) =>
        AssertHold(ValleySeeds.Fixed, WithGradient(gradient));

    [Fact(Explicit = true)]
    public void HundredSeeds_MeetTheGuaranteesWithADeepNarrowChannel() => AssertHold(ValleySeeds.Fixed, DeepChannel());

    private static TheGrass.Simulation.MapGeneration.MapGenerationData WithGradient(double gradient) =>
        MapTestData.Base with { River = MapTestData.Base.River with { MinChannelGradient = gradient } };

    private static TheGrass.Simulation.MapGeneration.MapGenerationData DeepChannel() =>
        MapTestData.Base with { River = MapTestData.Base.River with { ChannelDepthM = 1, ChannelWidthM = 6 } };

    private void AssertHold(IEnumerable<string> seeds, TheGrass.Simulation.MapGeneration.MapGenerationData data)
    {
        var failures = new List<string>();
        foreach (var seed in seeds)
        {
            var found = ValleyGuarantees.Violations(ValleySeeds.Generate(seed, data), data);
            failures.AddRange(found.Select(violation => $"{seed}: {violation}"));
        }

        failures.ForEach(output.WriteLine);
        Assert.Empty(failures);
    }
}
