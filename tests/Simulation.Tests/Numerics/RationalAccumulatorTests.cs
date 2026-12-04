using System;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class RationalAccumulatorTests
{
    // The calendar factor k of the time specification, rule 4.
    private static readonly Ratio CalendarFactor = new(1461, 240);

    // CA-N003-1. Only the first failing act is reported: ten million assertions would be too slow.
    [Fact]
    public void Take_UnitActsUpToTenMillion_DeliversFloorOfAccumulatedProduct()
    {
        var accumulator = default(RationalAccumulator);
        long delivered = 0;
        long? firstWrongAct = null;

        for (long act = 1; act <= 10_000_000 && firstWrongAct is null; act++)
        {
            delivered += accumulator.Take(1, CalendarFactor);
            if (delivered != act * 1461 / 240)
            {
                firstWrongAct = act;
            }
        }

        Assert.Null(firstWrongAct);
    }

    // CA-N003-1
    [Fact]
    public void Take_UnitActsUpToTenMillion_EachDeliversSixOrSeven()
    {
        var accumulator = default(RationalAccumulator);
        long? firstWrongAct = null;

        for (long act = 1; act <= 10_000_000 && firstWrongAct is null; act++)
        {
            if (accumulator.Take(1, CalendarFactor) is not (6 or 7))
            {
                firstWrongAct = act;
            }
        }

        Assert.Null(firstWrongAct);
    }

    // CA-N003-2
    [Fact]
    public void Take_OneBillionAtOnce_DeliversExactTotalWithoutRemainder()
    {
        var accumulator = default(RationalAccumulator);

        long delivered = accumulator.Take(1_000_000_000, CalendarFactor);

        Assert.Equal((6_087_500_000L, 0L), (delivered, accumulator.Remainder));
    }

    // CA-N003-3
    [Fact]
    public void Constructor_FromRemainderMidSeries_ContinuesTheSameSequence()
    {
        var original = default(RationalAccumulator);
        TakeSeries(ref original, 1000);

        var rebuilt = new RationalAccumulator(original.Remainder, CalendarFactor);

        Assert.Equal(TakeSeries(ref original, 1000), TakeSeries(ref rebuilt, 1000));
    }

    // CA-N003-3. The reduced denominator of 1461/240 is 80.
    [Theory]
    [InlineData(0L)]
    [InlineData(79L)]
    public void Constructor_RemainderAtTheEdgesOfTheRange_IsKept(long remainder)
    {
        var accumulator = new RationalAccumulator(remainder, CalendarFactor);

        Assert.Equal(remainder, accumulator.Remainder);
    }

    // CA-N003-3, CA-N003-5
    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(-1L)]
    [InlineData(80L)]
    [InlineData(long.MaxValue)]
    public void Constructor_RemainderOutOfRange_ThrowsArgumentOutOfRangeException(long remainder)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RationalAccumulator(remainder, CalendarFactor));
    }

    // CA-N003-3. A save taken during a pause only knows the zero factor, not the one that left the remainder.
    [Theory]
    [InlineData(0L)]
    [InlineData(79L)]
    [InlineData(long.MaxValue)]
    public void Constructor_ZeroFactor_KeepsAnyNonNegativeRemainder(long remainder)
    {
        var fromDefault = new RationalAccumulator(remainder, default);
        var fromZeroOverOne = new RationalAccumulator(remainder, new Ratio(0, 1));

        Assert.Equal((remainder, remainder), (fromDefault.Remainder, fromZeroOverOne.Remainder));
    }

    // CA-N003-3, CA-N003-5
    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Constructor_NegativeRemainderWithZeroFactor_ThrowsArgumentOutOfRangeException(long remainder)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RationalAccumulator(remainder, default));
    }

    // CA-N003-3
    [Fact]
    public void Constructor_RebuiltDuringAPause_ContinuesTheSameSequenceAfterIt()
    {
        var original = default(RationalAccumulator);
        TakeSeries(ref original, 1000);

        var rebuilt = new RationalAccumulator(original.Remainder, default);
        rebuilt.Take(7, default);

        Assert.Equal(TakeSeries(ref original, 1000), TakeSeries(ref rebuilt, 1000));
    }

    // CA-N003-4. amount * 3 does not fit in a long but the quotient by 4 does.
    [Fact]
    public void Take_ProductWiderThanLong_IsExact()
    {
        var accumulator = default(RationalAccumulator);

        long delivered = accumulator.Take(long.MaxValue, new Ratio(3, 4));

        Assert.Equal((6_917_529_027_641_081_855L, 1L), (delivered, accumulator.Remainder));
    }

    // CA-N003-4. Largest product plus largest remainder: the widest intermediate value.
    [Fact]
    public void Take_LargestOperandsAndRemainder_IsExact()
    {
        var factor = new Ratio(long.MaxValue - 1, long.MaxValue);
        var accumulator = new RationalAccumulator(long.MaxValue - 1, factor);

        long delivered = accumulator.Take(long.MaxValue, factor);

        Assert.Equal((long.MaxValue - 1, long.MaxValue - 1), (delivered, accumulator.Remainder));
    }

    // CA-N003-4, CA-N003-5
    [Fact]
    public void Take_QuotientDoesNotFitInLong_ThrowsOverflowException()
    {
        var accumulator = default(RationalAccumulator);

        Assert.Throws<OverflowException>(() => accumulator.Take(long.MaxValue, new Ratio(2, 1)));
    }

    // CA-N003-4. A rejected act must not leave a half-applied remainder in the state.
    [Fact]
    public void Take_QuotientDoesNotFitInLong_KeepsTheRemainder()
    {
        var factor = new Ratio(5, 2);
        var accumulator = new RationalAccumulator(1, factor);

        Record.Exception(() => accumulator.Take(long.MaxValue, factor));

        Assert.Equal(1L, accumulator.Remainder);
    }

    // CA-N003-5
    [Fact]
    public void Default_HasZeroRemainder()
    {
        RationalAccumulator accumulator = default;

        Assert.Equal(0L, accumulator.Remainder);
    }

    // CA-N003-5
    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Take_NegativeAmount_ThrowsArgumentOutOfRangeException(long amount)
    {
        var accumulator = default(RationalAccumulator);

        Assert.Throws<ArgumentOutOfRangeException>(() => accumulator.Take(amount, CalendarFactor));
    }

    // CA-N003-5. An act never gives back, and a negative factor would also leave a negative remainder.
    [Fact]
    public void Take_NegativeFactor_ThrowsArgumentOutOfRangeException()
    {
        var accumulator = default(RationalAccumulator);

        Assert.Throws<ArgumentOutOfRangeException>(() => accumulator.Take(1, new Ratio(-1, 3)));
    }

    // CA-N003-5. Zero is the lower edge of the accepted amounts.
    [Fact]
    public void Take_ZeroAmount_DeliversNothingAndKeepsTheRemainder()
    {
        var accumulator = new RationalAccumulator(79, CalendarFactor);

        long delivered = accumulator.Take(0, CalendarFactor);

        Assert.Equal((0L, 79L), (delivered, accumulator.Remainder));
    }

    // CA-N003-6. A pending remainder that does not fit under the new denominator would turn into whole
    // units: 79 parts of 80 read as 79 halves would create 39 units out of nothing. 2 is the first rejected value.
    [Theory]
    [InlineData(79L, 0L)]
    [InlineData(79L, 5L)]
    [InlineData(2L, 0L)]
    public void Take_RemainderNotBelowTheNewDenominator_ThrowsAndKeepsTheRemainder(long remainder, long amount)
    {
        var accumulator = new RationalAccumulator(remainder, CalendarFactor);

        Assert.Throws<ArgumentOutOfRangeException>("factor", () => accumulator.Take(amount, new Ratio(1, 2)));
        Assert.Equal(remainder, accumulator.Remainder);
    }

    // CA-N003-6. Highest remainder that still fits under the new denominator.
    [Fact]
    public void Take_RemainderBelowTheNewDenominator_IsCarriedOver()
    {
        var accumulator = new RationalAccumulator(1, CalendarFactor);

        long delivered = accumulator.Take(1, new Ratio(1, 2));

        Assert.Equal((1L, 0L), (delivered, accumulator.Remainder));
    }

    // CA-N003-6. A zero factor, such as a zero efficiency, is a normal act whatever is pending.
    [Theory]
    [InlineData(0L, 5L)]
    [InlineData(1L, 0L)]
    [InlineData(79L, 5L)]
    [InlineData(79L, long.MaxValue)]
    public void Take_ZeroFactor_DeliversNothingAndKeepsTheRemainder(long remainder, long amount)
    {
        var accumulator = new RationalAccumulator(remainder, CalendarFactor);

        long delivered = accumulator.Take(amount, default);

        Assert.Equal((0L, remainder), (delivered, accumulator.Remainder));
    }

    // CA-N003-6. The pause must not disturb the series that was running.
    [Fact]
    public void Take_AfterAZeroFactorAct_ContinuesTheSameSequence()
    {
        var uninterrupted = default(RationalAccumulator);
        var paused = default(RationalAccumulator);
        TakeSeries(ref uninterrupted, 1000);
        TakeSeries(ref paused, 1000);

        paused.Take(7, new Ratio(0, 1));

        Assert.Equal(TakeSeries(ref uninterrupted, 1000), TakeSeries(ref paused, 1000));
    }

    // Determinism
    [Fact]
    public void Take_SameSeriesOfActs_GivesSameDeliveriesAndRemainders()
    {
        var first = default(RationalAccumulator);
        var second = default(RationalAccumulator);

        Assert.Equal(TakeSeries(ref first, 1000), TakeSeries(ref second, 1000));
    }

    private static (long Delivered, long Remainder)[] TakeSeries(ref RationalAccumulator accumulator, int acts)
    {
        var series = new (long Delivered, long Remainder)[acts];
        for (int act = 0; act < acts; act++)
        {
            // Varying amounts so that the series is not periodic in a trivial way.
            long delivered = accumulator.Take((act % 7) + 1, CalendarFactor);
            series[act] = (delivered, accumulator.Remainder);
        }

        return series;
    }
}
