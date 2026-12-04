using System;
using System.Diagnostics;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class KeyedRandomStatisticsTests
{
    private const string Seed = "the-grass";
    private const string Purpose = "prueba.bateria";

    // Technical budget of the test itself, from the acceptance criteria of the story.
    private static readonly TimeSpan TimeBudget = TimeSpan.FromSeconds(30);

    [Theory]
    [InlineData(KeyAxis.Entity)]
    [InlineData(KeyAxis.Day)]
    [InlineData(KeyAxis.Index)]
    public void Uniformity_ConsecutiveKeys_IsWithinTolerance(KeyAxis axis)
    {
        var source = KeyedSource();

        var measurement = StatisticalBattery.Uniformity(source, axis);

        Assert.True(measurement.Passed, measurement.ToString());
    }

    [Theory]
    [InlineData(KeyAxis.Entity)]
    [InlineData(KeyAxis.Day)]
    [InlineData(KeyAxis.Index)]
    public void NeighborCorrelation_ConsecutiveKeys_IsWithinTolerance(KeyAxis axis)
    {
        var source = KeyedSource();

        var measurement = StatisticalBattery.NeighborCorrelation(source, axis);

        Assert.True(measurement.Passed, measurement.ToString());
    }

    [Fact]
    public void Run_SourceThatReturnsTheKey_FailsEveryCheck()
    {
        var measurements = StatisticalBattery.Run(KeyItself);

        Assert.All(measurements, measurement => Assert.False(measurement.Passed, measurement.ToString()));
        Assert.Equal(2 * Enum.GetValues<KeyAxis>().Length, measurements.Count);
    }

    [Fact]
    public void Uniformity_EveryRollInOneInterval_GivesTheLargestChiSquare()
    {
        var measurement = StatisticalBattery.Uniformity(_ => 0UL, KeyAxis.Entity);

        const double AllInOneInterval = (double)StatisticalBattery.SampleSize * (StatisticalBattery.IntervalCount - 1);
        Assert.Equal(AllInOneInterval, measurement.Statistic, tolerance: 1e-3);
    }

    [Fact]
    public void NeighborCorrelation_OppositeNeighbors_IsRejected()
    {
        var measurement = StatisticalBattery.NeighborCorrelation(
            key => key.Day % 2 == 0 ? 0UL : ulong.MaxValue,
            KeyAxis.Day);

        Assert.Equal(1.0, measurement.Statistic, tolerance: 1e-9);
        Assert.False(measurement.Passed);
    }

    [Fact]
    public void Run_SameSeedTwice_GivesTheSameResult()
    {
        var first = StatisticalBattery.Run(KeyedSource());

        var second = StatisticalBattery.Run(KeyedSource());

        Assert.Equal(first, second);
    }

    [Fact]
    public void Run_WholeBattery_FitsTheTimeBudget()
    {
        var watch = Stopwatch.StartNew();

        StatisticalBattery.Run(KeyedSource());

        watch.Stop();
        Assert.True(watch.Elapsed < TimeBudget, $"The battery took {watch.Elapsed}.");
    }

    // The defective source of the criteria: the roll is the key, with no mixing at all.
    private static ulong KeyItself(SampleKey key) => key.Entity + key.Day + key.Index;

    private static RollSource KeyedSource()
    {
        var random = new KeyedRandom(WorldSeed.FromText(Seed));
        var purpose = new RollPurpose(StableHash.OfText(Purpose));
        return key => random.Bits(new RollKey(purpose, key.Entity, key.Day), key.Index);
    }
}
