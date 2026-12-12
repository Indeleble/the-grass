using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>
/// The guarantees of pruebas.md over the fixed seeds (generacion-del-mapa 019; CA-03 to CA-12, CA-04b and CA-27).
/// </summary>
public sealed class ValleyGuaranteeTests(ITestOutputHelper output)
{
    [Fact]
    public void Guarantees_HoldOnTheSeedsOfTheSuite() => AssertHold(ValleySeeds.Short, MapTestData.Base);

    public static TheoryData<string> HardSeeds => [.. ValleySeeds.Hard];

    [Theory]
    [MemberData(nameof(HardSeeds))]
    public void Guarantees_HoldOnTheHardSeeds(string seed) => AssertHold([seed], MapTestData.Base);

    // CA-04b: the extreme gradients of the channel.
    [Theory]
    [InlineData(0.0002)]
    [InlineData(0.005)]
    public void Guarantees_HoldAtTheExtremeGradients(double gradient) =>
        AssertHold(ValleySeeds.Fixed.Take(4), WithGradient(gradient));

    // CA-27: a channel deeper than what can be waded.
    [Fact(Skip = "Pending, CA-27: a 1 m deep channel steps 0.5 over one cell (steep earth, CA-12f) and its banks meet the "
        + "pond connection, which CA-07b keeps at the bed. Needs a decision on the cross-section of the channel.")]
    public void Guarantees_HoldWithADeepNarrowChannel() => AssertHold(ValleySeeds.Short.Take(1), DeepChannel());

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
