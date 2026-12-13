using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

/// <summary>
/// One run of the whole battery over the keyed source, timed, shared by every test that reads it: the run takes
/// seconds and always gives the same result.
/// </summary>
public sealed class KeyedBatteryRun
{
    private const string Seed = "the-grass";
    private const string Purpose = "test.battery";

    public KeyedBatteryRun()
    {
        var watch = Stopwatch.StartNew();
        Measurements = StatisticalBattery.Run(KeyedSource());
        Elapsed = watch.Elapsed;
    }

    public IReadOnlyList<Measurement> Measurements { get; }

    public TimeSpan Elapsed { get; }

    public static RollSource KeyedSource()
    {
        var random = new KeyedRandom(WorldSeed.FromText(Seed));
        var purpose = new RollPurpose(StableHash.OfText(Purpose));
        return key => random.Bits(new RollKey(purpose, key.Entity, key.Day, key.ThirdWord), key.Index);
    }
}

public class KeyedRandomStatisticsTests(KeyedBatteryRun keyedRun) : IClassFixture<KeyedBatteryRun>
{
    // Technical budget of the test itself, from the acceptance criteria of the story.
    private static readonly TimeSpan TimeBudget = TimeSpan.FromSeconds(30);

    [Theory]
    [InlineData(KeyAxes.Entity)]
    [InlineData(KeyAxes.Day)]
    [InlineData(KeyAxes.Index)]
    [InlineData(KeyAxes.ThirdWord)]
    public void Uniformity_ConsecutiveKeys_IsWithinTolerance(KeyAxes axis)
    {
        var measurement = SharedMeasurement(StatisticalBattery.HighBits, axis);

        Assert.True(measurement.Passed, measurement.ToString());
    }

    [Theory]
    [InlineData(KeyAxes.Entity)]
    [InlineData(KeyAxes.Day)]
    [InlineData(KeyAxes.Index)]
    [InlineData(KeyAxes.ThirdWord)]
    public void LowBitsUniformity_ConsecutiveKeys_IsWithinTolerance(KeyAxes axis)
    {
        var measurement = SharedMeasurement(StatisticalBattery.LowBits, axis);

        Assert.True(measurement.Passed, measurement.ToString());
    }

    [Theory]
    [InlineData(KeyAxes.Entity)]
    [InlineData(KeyAxes.Day)]
    [InlineData(KeyAxes.Index)]
    [InlineData(KeyAxes.ThirdWord)]
    [InlineData(KeyAxes.Entity | KeyAxes.Day)]
    [InlineData(KeyAxes.Entity | KeyAxes.Index)]
    [InlineData(KeyAxes.Entity | KeyAxes.ThirdWord)]
    [InlineData(KeyAxes.Day | KeyAxes.Index)]
    [InlineData(KeyAxes.Day | KeyAxes.ThirdWord)]
    [InlineData(KeyAxes.Index | KeyAxes.ThirdWord)]
    public void NeighborCorrelation_ConsecutiveKeys_IsWithinTolerance(KeyAxes axes)
    {
        var measurement = SharedMeasurement(StatisticalBattery.Correlation, axes);

        Assert.True(measurement.Passed, measurement.ToString());
    }

    [Fact]
    public void Run_WholeBattery_ChecksBothEndsOfTheBitsAndEveryAxisAndDiagonal()
    {
        var measurements = keyedRun.Measurements;

        var axes = Enum.GetValues<KeyAxes>();
        var diagonals = axes.SelectMany(first => axes.Where(second => second > first).Select(second => first | second));
        var expected = axes.Select(axis => (StatisticalBattery.HighBits, axis))
            .Concat(axes.Select(axis => (StatisticalBattery.LowBits, axis)))
            .Concat(axes.Concat(diagonals).Select(each => (StatisticalBattery.Correlation, each)));
        Assert.Equal(expected, measurements.Select(measurement => (measurement.Check, measurement.Axes)));
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void Run_SourceThatReturnsTheKey_FailsEveryCheck()
    {
        var measurements = StatisticalBattery.Run(KeyItself);

        Assert.All(measurements, measurement => Assert.False(measurement.Passed, measurement.ToString()));
    }

    [Fact]
    public void Uniformity_EveryRollInOneInterval_GivesTheLargestChiSquare()
    {
        var measurement = StatisticalBattery.Uniformity(_ => 0UL, KeyAxes.Entity);

        const double AllInOneInterval = (double)StatisticalBattery.SampleSize * (StatisticalBattery.IntervalCount - 1);
        Assert.Equal(AllInOneInterval, measurement.Statistic, tolerance: 1e-3);
    }

    // A source that visits the intervals in turn fills them more evenly than chance ever does.
    [Fact]
    public void Uniformity_SourceMoreRegularThanChance_IsRejected()
    {
        var measurement = StatisticalBattery.Uniformity(key => key.Entity << 56, KeyAxes.Entity);

        Assert.InRange(measurement.Statistic, 0.0, 1.0);
        Assert.False(measurement.Passed, measurement.ToString());
    }

    [Fact]
    public void LowBitsUniformity_SourceMoreRegularThanChance_IsRejected()
    {
        var measurement = StatisticalBattery.LowBitsUniformity(key => key.Entity, KeyAxes.Entity);

        Assert.InRange(measurement.Statistic, 0.0, 1.0);
        Assert.False(measurement.Passed, measurement.ToString());
    }

    [Fact]
    public void LowBitsUniformity_SourceWithConstantLowBits_IsRejectedThoughTheHighBitsPass()
    {
        var keyed = KeyedBatteryRun.KeyedSource();
        RollSource source = key => keyed(key) & ~0xFFUL;

        var high = StatisticalBattery.Uniformity(source, KeyAxes.Entity);
        var low = StatisticalBattery.LowBitsUniformity(source, KeyAxes.Entity);

        const double AllInOneInterval = (double)StatisticalBattery.SampleSize * (StatisticalBattery.IntervalCount - 1);
        Assert.True(high.Passed, high.ToString());
        Assert.Equal(AllInOneInterval, low.Statistic, tolerance: 1e-3);
        Assert.False(low.Passed, low.ToString());
    }

    [Fact]
    public void NeighborCorrelation_SourceThatIgnoresTheThirdWord_IsRejectedAlongIt()
    {
        var keyed = KeyedBatteryRun.KeyedSource();

        var measurement = StatisticalBattery.NeighborCorrelation(
            key => keyed(key with { ThirdWord = 0 }), KeyAxes.ThirdWord);

        Assert.False(measurement.Passed, measurement.ToString());
    }

    // Each axis alone changes the difference, so only the diagonal can see this defect.
    [Fact]
    public void NeighborCorrelation_SourceThatSeesOnlyADifference_IsRejectedOnlyOnTheDiagonal()
    {
        var keyed = KeyedBatteryRun.KeyedSource();
        RollSource source = key => keyed(key with { Entity = key.Entity - key.Day, Day = 0 });

        var alongOne = StatisticalBattery.NeighborCorrelation(source, KeyAxes.Entity);
        var diagonal = StatisticalBattery.NeighborCorrelation(source, KeyAxes.Entity | KeyAxes.Day);

        Assert.True(alongOne.Passed, alongOne.ToString());
        Assert.False(diagonal.Passed, diagonal.ToString());
    }

    [Fact]
    public void NeighborCorrelation_OppositeNeighbors_IsRejected()
    {
        var measurement = StatisticalBattery.NeighborCorrelation(
            key => key.Day % 2 == 0 ? 0UL : ulong.MaxValue,
            KeyAxes.Day);

        Assert.Equal(1.0, measurement.Statistic, tolerance: 1e-9);
        Assert.False(measurement.Passed);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void Run_SameSeedTwice_GivesTheSameResult()
    {
        var second = StatisticalBattery.Run(KeyedBatteryRun.KeyedSource());

        Assert.Equal(keyedRun.Measurements, second);
    }

    // It times the machine and fails when the whole suite loads it, so it is run by hand
    // (decision D28; how to run it is in tests/suite-de-regresion.md).
    [Fact(Explicit = true)]
    public void Run_WholeBattery_FitsTheTimeBudget()
    {
        Assert.True(keyedRun.Elapsed < TimeBudget, $"The battery took {keyedRun.Elapsed}.");
    }

    // The defective source of the criteria: the roll is the key, with no mixing at all.
    private static ulong KeyItself(SampleKey key) => key.Entity + key.Day + key.Index + key.ThirdWord;

    private Measurement SharedMeasurement(string check, KeyAxes axes) =>
        Assert.Single(keyedRun.Measurements, measurement => measurement.Check == check && measurement.Axes == axes);
}
