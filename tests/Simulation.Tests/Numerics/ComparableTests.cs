using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class ComparableTests
{
    // First integer that a double cannot hold, so any detour through floating point shows up.
    private const long BeyondDoublePrecision = 9_007_199_254_740_993L;
    private const int ShuffleSeed = 20261204;

    private static readonly string[] MagnitudeNames =
        [nameof(Volume), nameof(Mass), nameof(WaterVolume), nameof(Duration)];

    private static readonly long[] UnsortedAmounts =
    [
        0, long.MaxValue, -1, BeyondDoublePrecision, long.MinValue, 60_000, 1, BeyondDoublePrecision - 1, -60_000,
    ];

    private static readonly long[] SortedAmounts =
    [
        long.MinValue, -60_000, -1, 0, 1, 60_000, BeyondDoublePrecision - 1, BeyondDoublePrecision, long.MaxValue,
    ];

    public static TheoryData<string> Magnitudes => [.. MagnitudeNames];

    public static TheoryData<string, long, long> ComparedPairs
    {
        get
        {
            (long Left, long Right)[] pairs =
            [
                (1, 2),
                (2, 1),
                (2, 2),
                (-1, 0),
                (BeyondDoublePrecision - 1, BeyondDoublePrecision),
                (long.MinValue, long.MaxValue),
                (long.MaxValue, long.MinValue),
                (long.MinValue, long.MinValue),
                (long.MaxValue, long.MaxValue),
            ];
            var data = new TheoryData<string, long, long>();
            foreach (var magnitude in MagnitudeNames)
            {
                foreach (var (left, right) in pairs)
                {
                    data.Add(magnitude, left, right);
                }
            }

            return data;
        }
    }

    // CA-N014-1
    [Theory]
    [MemberData(nameof(ComparedPairs))]
    public void CompareTo_Magnitude_AgreesWithItsOperators(string magnitude, long left, long right)
    {
        var (sign, less, greater) = Compare(magnitude, left, right);

        Assert.Equal((less, greater, !less && !greater), (sign < 0, sign > 0, sign == 0));
    }

    // CA-N014-2
    [Theory]
    [MemberData(nameof(Magnitudes))]
    public void DefaultComparer_Magnitude_OrdersByAmountInTheSmallestUnit(string magnitude)
    {
        var orderings = Order(magnitude, UnsortedAmounts);

        Assert.Equal(SortedAmounts, orderings.Sorted);
        Assert.Equal(SortedAmounts, orderings.OrderedBy);
        Assert.Equal(long.MaxValue, orderings.Max);
    }

    // CA-N014-3. Each pair is (larger, smaller). Neighbours near long.MaxValue are equal as
    // doubles, and their cross products only fit in 128 bits.
    [Theory]
    [InlineData(1L, 3L, 333_333_333L, 1_000_000_000L)]
    [InlineData(-333_333_333L, 1_000_000_000L, -1L, 3L)]
    [InlineData(1L, 2L, -1L, 2L)]
    [InlineData(long.MaxValue - 1, long.MaxValue, long.MaxValue - 2, long.MaxValue - 1)]
    [InlineData(long.MaxValue - 1, long.MaxValue - 2, long.MaxValue, long.MaxValue - 1)]
    [InlineData(-1L, 1L, long.MinValue, long.MaxValue)]
    [InlineData(long.MaxValue, 1L, long.MinValue, 1L)]
    [InlineData(long.MaxValue, 1L, 1L, long.MaxValue)]
    [InlineData(1L, long.MaxValue, long.MinValue, long.MaxValue)]
    public void CompareTo_Ratio_OrdersByExactValue(
        long largerNumerator,
        long largerDenominator,
        long smallerNumerator,
        long smallerDenominator)
    {
        var larger = new Ratio(largerNumerator, largerDenominator);
        var smaller = new Ratio(smallerNumerator, smallerDenominator);

        var signs = (Math.Sign(CompareAsComparable(larger, smaller)), Math.Sign(CompareAsComparable(smaller, larger)));

        Assert.Equal((1, -1), signs);
    }

    // CA-N014-3
    [Theory]
    [InlineData(2L, 4L, 1L, 2L)]
    [InlineData(-1L, 2L, 1L, -2L)]
    [InlineData(long.MaxValue, long.MaxValue, 1L, 1L)]
    [InlineData(long.MinValue, long.MaxValue, long.MinValue, long.MaxValue)]
    public void CompareTo_RatiosOfTheSameValue_ReturnsZero(
        long firstNumerator,
        long firstDenominator,
        long secondNumerator,
        long secondDenominator)
    {
        var first = new Ratio(firstNumerator, firstDenominator);
        var second = new Ratio(secondNumerator, secondDenominator);

        var comparison = CompareAsComparable(first, second);

        Assert.Equal(0, comparison);
    }

    // CA-N014-3
    [Fact]
    public void CompareTo_DefaultRatioAndConstructedZero_ReturnsZero()
    {
        Ratio unassigned = default;
        var constructed = new Ratio(0, 5);

        var comparisons = (CompareAsComparable(unassigned, constructed), CompareAsComparable(constructed, unassigned));

        Assert.Equal((0, 0), comparisons);
    }

    // CA-N014-3. The analyzers require the operators on any comparable type (CA1036).
    [Theory]
    [InlineData(1L, 3L, 333_333_333L, 1_000_000_000L)]
    [InlineData(333_333_333L, 1_000_000_000L, 1L, 3L)]
    [InlineData(2L, 4L, 1L, 2L)]
    [InlineData(long.MaxValue - 1, long.MaxValue, long.MaxValue - 2, long.MaxValue - 1)]
    public void Operators_Ratio_AgreeWithCompareTo(
        long leftNumerator,
        long leftDenominator,
        long rightNumerator,
        long rightDenominator)
    {
        var left = new Ratio(leftNumerator, leftDenominator);
        var right = new Ratio(rightNumerator, rightDenominator);
        var sign = CompareAsComparable(left, right);

        var observed = ((left < right), (left > right), (left <= right), (left >= right));

        Assert.Equal(((sign < 0), (sign > 0), (sign <= 0), (sign >= 0)), observed);
    }

    // CA-N014-3
    [Fact]
    public void Sort_Ratios_OrdersByExactValue()
    {
        List<Ratio> ratios =
        [
            new(1, 3), new(long.MaxValue, 1), default, new(333_333_333, 1_000_000_000), new(long.MinValue, 1),
            new(-1, 3), new(1, 2),
        ];

        ratios.Sort();

        Assert.Equal(
            [
                new(long.MinValue, 1), new(-1, 3), default, new(333_333_333, 1_000_000_000), new(1, 3),
                new(1, 2), new(long.MaxValue, 1),
            ],
            ratios);
    }

    // Determinism: the starting order of the list does not change the sorted result.
    [Theory]
    [MemberData(nameof(Magnitudes))]
    public void Sort_SameMagnitudesInTwoStartingOrders_GivesTheSameResult(string magnitude)
    {
        long[] reversed = [.. UnsortedAmounts.Reverse()];
        long[] shuffled = Shuffled(UnsortedAmounts);

        var fromReversed = Order(magnitude, reversed).Sorted;
        var fromShuffled = Order(magnitude, shuffled).Sorted;

        Assert.Equal(fromReversed, fromShuffled);
    }

    // Determinism
    [Fact]
    public void Sort_SameRatiosInTwoStartingOrders_GivesTheSameResult()
    {
        Ratio[] ratios =
        [
            new(1, 3), new(2, 4), default, new(1, 2), new(long.MaxValue - 1, long.MaxValue),
            new(long.MaxValue - 2, long.MaxValue - 1), new(-1, 3),
        ];
        Ratio[] reversed = [.. ratios.Reverse()];
        Ratio[] shuffled = Shuffled(ratios);

        Array.Sort(reversed);
        Array.Sort(shuffled);

        Assert.Equal(reversed, shuffled);
    }

    private static T[] Shuffled<T>(T[] values)
    {
        T[] copy = [.. values];
        new Random(ShuffleSeed).Shuffle(copy);

        return copy;
    }

    // Goes through the interface so that the test does not compile if a type stops implementing it.
    private static int CompareAsComparable<T>(T left, T right)
        where T : IComparable<T> => left.CompareTo(right);

    private static (int Sign, bool Less, bool Greater) Compare(string magnitude, long left, long right)
    {
        switch (magnitude)
        {
            case nameof(Volume):
                {
                    Volume first = new(left), second = new(right);
                    return (CompareAsComparable(first, second), (first < second), (first > second));
                }

            case nameof(Mass):
                {
                    Mass first = new(left), second = new(right);
                    return (CompareAsComparable(first, second), (first < second), (first > second));
                }

            case nameof(WaterVolume):
                {
                    WaterVolume first = new(left), second = new(right);
                    return (CompareAsComparable(first, second), (first < second), (first > second));
                }

            case nameof(Duration):
                {
                    Duration first = new(left), second = new(right);
                    return (CompareAsComparable(first, second), (first < second), (first > second));
                }

            default:
                throw UnknownMagnitude(magnitude);
        }
    }

    private static Orderings Order(string magnitude, long[] amounts) => magnitude switch
    {
        nameof(Volume) => Order(amounts, amount => new Volume(amount), value => value.CubicCentimetres),
        nameof(Mass) => Order(amounts, amount => new Mass(amount), value => value.Grams),
        nameof(WaterVolume) => Order(amounts, amount => new WaterVolume(amount), value => value.TenthsOfLitre),
        nameof(Duration) => Order(amounts, amount => new Duration(amount), value => value.Milliseconds),
        _ => throw UnknownMagnitude(magnitude),
    };

    // Sort, OrderBy and Max without a comparer or selector: the calls that compile without
    // IComparable<T> and only fail when they run.
    private static Orderings Order<T>(long[] amounts, Func<long, T> create, Func<T, long> amountOf)
        where T : struct, IComparable<T>
    {
        List<T> values = [.. amounts.Select(create)];
        long[] orderedBy = [.. values.OrderBy(value => value).Select(amountOf)];
        long max = amountOf(values.Max());
        values.Sort();

        return new Orderings([.. values.Select(amountOf)], orderedBy, max);
    }

    private static ArgumentOutOfRangeException UnknownMagnitude(string magnitude) =>
        new(nameof(magnitude), magnitude, "Unknown magnitude.");

    private sealed record Orderings(long[] Sorted, long[] OrderedBy, long Max);
}
