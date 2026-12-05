using System;
using System.Diagnostics;
using System.Linq;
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
    [InlineData(KeyAxes.Entity)]
    [InlineData(KeyAxes.Day)]
    [InlineData(KeyAxes.Index)]
    [InlineData(KeyAxes.ThirdWord)]
    public void Uniformity_ConsecutiveKeys_IsWithinTolerance(KeyAxes axis)
    {
        var source = KeyedSource();

        var measurement = StatisticalBattery.Uniformity(source, axis);

        Assert.True(measurement.Passed, measurement.ToString());
    }

    [Theory]
    [InlineData(KeyAxes.Entity)]
    [InlineData(KeyAxes.Day)]
    [InlineData(KeyAxes.Index)]
    [InlineData(KeyAxes.ThirdWord)]
    public void LowBitsUniformity_ConsecutiveKeys_IsWithinTolerance(KeyAxes axis)
    {
        var source = KeyedSource();

        var measurement = StatisticalBattery.LowBitsUniformity(source, axis);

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
        var source = KeyedSource();

        var measurement = StatisticalBattery.NeighborCorrelation(source, axes);

        Assert.True(measurement.Passed, measurement.ToString());
    }

    [Fact]
    public void Run_WholeBattery_ChecksBothEndsOfTheBitsAndEveryAxisAndDiagonal()
    {
        var measurements = StatisticalBattery.Run(KeyedSource());

        var axes = Enum.GetValues<KeyAxes>();
        var diagonals = axes.SelectMany(first => axes.Where(second => second > first).Select(second => first | second));
        var expected = axes.Select(axis => (StatisticalBattery.HighBits, axis))
            .Concat(axes.Select(axis => (StatisticalBattery.LowBits, axis)))
            .Concat(axes.Concat(diagonals).Select(each => (StatisticalBattery.Correlation, each)));
        Assert.Equal(expected, measurements.Select(measurement => (measurement.Check, measurement.Axes)));
    }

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
        var keyed = KeyedSource();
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
        var keyed = KeyedSource();

        var measurement = StatisticalBattery.NeighborCorrelation(
            key => keyed(key with { ThirdWord = 0 }), KeyAxes.ThirdWord);

        Assert.False(measurement.Passed, measurement.ToString());
    }

    // Each axis alone changes the difference, so only the diagonal can see this defect.
    [Fact]
    public void NeighborCorrelation_SourceThatSeesOnlyADifference_IsRejectedOnlyOnTheDiagonal()
    {
        var keyed = KeyedSource();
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
    private static ulong KeyItself(SampleKey key) => key.Entity + key.Day + key.Index + key.ThirdWord;

    private static RollSource KeyedSource()
    {
        var random = new KeyedRandom(WorldSeed.FromText(Seed));
        var purpose = new RollPurpose(StableHash.OfText(Purpose));
        return key => random.Bits(new RollKey(purpose, key.Entity, key.Day, key.ThirdWord), key.Index);
    }
}
