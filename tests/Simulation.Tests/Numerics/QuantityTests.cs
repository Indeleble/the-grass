using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class QuantityTests
{
    // First integer that a double cannot hold, so any detour through floating point shows up.
    private const long BeyondDoublePrecision = 9_007_199_254_740_993L;
    private const int ShuffleSeed = 20261204;

    private static readonly Type[] QuantityTypes =
        [typeof(Volume), typeof(Mass), typeof(WaterVolume), typeof(Duration)];

    public static TheoryData<string> Magnitudes => [.. QuantityTypes.Select(type => type.Name)];

    public static TheoryData<Type> MagnitudeTypes => [.. QuantityTypes];

    public static TheoryData<string, long, long> OrderedPairs => PerMagnitude(
        (1L, 2L),
        (2L, 2L),
        (2L, 1L),
        (-1L, 0L),
        (BeyondDoublePrecision - 1, BeyondDoublePrecision),
        (long.MinValue, long.MaxValue));

    public static TheoryData<string, long, long> OverflowingAdditions => PerMagnitude(
        (long.MaxValue, 1L),
        (long.MinValue, -1L));

    public static TheoryData<string, long, long> OverflowingSubtractions => PerMagnitude(
        (long.MinValue, 1L),
        (long.MaxValue, -1L),
        (0L, long.MinValue));

    // CA-N002-1
    [Theory]
    [MemberData(nameof(Magnitudes))]
    public void Add_SameMagnitude_IsExactToTheUnit(string magnitude)
    {
        var sum = Add(magnitude, BeyondDoublePrecision, 2);

        Assert.Equal(9_007_199_254_740_995L, sum);
    }

    // CA-N002-1
    [Theory]
    [MemberData(nameof(Magnitudes))]
    public void Subtract_SameMagnitude_IsExactToTheUnit(string magnitude)
    {
        var difference = Subtract(magnitude, BeyondDoublePrecision, 2);

        Assert.Equal(9_007_199_254_740_991L, difference);
    }

    // CA-N002-1
    [Theory]
    [MemberData(nameof(OrderedPairs))]
    public void Compare_SameMagnitude_OrdersByAmount(string magnitude, long left, long right)
    {
        var comparison = Compare(magnitude, left, right);

        Assert.Equal(((left < right), (left > right), (left <= right), (left >= right), (left == right)), comparison);
    }

    // CA-N002-1. "Mixing magnitudes does not compile" cannot be asserted at run time, so this
    // guards what would make it compile: a conversion, or an operator taking another type.
    [Theory]
    [MemberData(nameof(MagnitudeTypes))]
    public void Operators_OnlyAcceptTheirOwnMagnitude(Type magnitude)
    {
        var operators = magnitude
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.Name.StartsWith("op_", StringComparison.Ordinal))
            .ToList();

        Assert.DoesNotContain(operators, method => method.Name is "op_Implicit" or "op_Explicit");
        Assert.All(
            operators,
            method => Assert.All(method.GetParameters(), parameter => Assert.Equal(magnitude, parameter.ParameterType)));
    }

    // CA-N002-2
    [Theory]
    [MemberData(nameof(OverflowingAdditions))]
    public void Add_ResultOutsideLong_ThrowsOverflowException(string magnitude, long left, long right)
    {
        Assert.Throws<OverflowException>(() => Add(magnitude, left, right));
    }

    // CA-N002-2
    [Theory]
    [MemberData(nameof(OverflowingSubtractions))]
    public void Subtract_ResultOutsideLong_ThrowsOverflowException(string magnitude, long left, long right)
    {
        Assert.Throws<OverflowException>(() => Subtract(magnitude, left, right));
    }

    // CA-N002-2
    [Theory]
    [MemberData(nameof(Magnitudes))]
    public void Add_ResultAtTheLimitsOfLong_DoesNotThrow(string magnitude)
    {
        var highest = Add(magnitude, long.MaxValue - 1, 1);
        var lowest = Subtract(magnitude, long.MinValue + 1, 1);

        Assert.Equal((long.MaxValue, long.MinValue), (highest, lowest));
    }

    // CA-N002-2. 2.88e16 cm3 is the volume of a 12 km map.
    [Fact]
    public void Add_VolumeOfATwelveKilometreMap_DoesNotOverflow()
    {
        var slice = new Volume(100_000_000_000_000L);
        Volume total = default;

        for (int i = 0; i < 288; i++)
        {
            total += slice;
        }

        Assert.Equal(new Volume(28_800_000_000_000_000L), total);
    }

    // CA-N002-3
    [Theory]
    [InlineData(0L, 0L)]
    [InlineData(1L, 100L)]
    [InlineData(-1L, -100L)]
    [InlineData(long.MaxValue / 100, 9_223_372_036_854_775_800L)]
    [InlineData(long.MinValue / 100, -9_223_372_036_854_775_800L)]
    public void ToVolume_WaterVolume_IsOneHundredCubicCentimetresPerUnit(long tenthsOfLitre, long cubicCentimetres)
    {
        var water = new WaterVolume(tenthsOfLitre);

        var volume = water.ToVolume();

        Assert.Equal(new Volume(cubicCentimetres), volume);
    }

    // CA-N002-3, CA-N002-5
    [Theory]
    [InlineData((long.MaxValue / 100) + 1)]
    [InlineData((long.MinValue / 100) - 1)]
    public void ToVolume_ResultOutsideLong_ThrowsOverflowException(long tenthsOfLitre)
    {
        var water = new WaterVolume(tenthsOfLitre);

        Assert.Throws<OverflowException>(() => water.ToVolume());
    }

    // CA-N002-4
    [Fact]
    public void Add_OneThousandFourHundredFortyMinutes_IsExactlyOneDay()
    {
        var minute = new Duration(60_000);
        Duration total = default;

        for (int i = 0; i < 1_440; i++)
        {
            total += minute;
        }

        Assert.Equal(new Duration(86_400_000), total);
    }

    // CA-N002-5
    [Theory]
    [MemberData(nameof(Magnitudes))]
    public void Default_IsZeroInItsUnit(string magnitude)
    {
        var isZero = DefaultEqualsZero(magnitude);

        Assert.True(isZero);
    }

    // CA-N002-5
    [Theory]
    [MemberData(nameof(Magnitudes))]
    public void Subtract_LargerFromSmaller_IsAValidNegativeAmount(string magnitude)
    {
        var difference = Subtract(magnitude, 3, 5);

        Assert.Equal(-2L, difference);
    }

    // Determinism: the order of the addends does not change the total.
    [Theory]
    [MemberData(nameof(Magnitudes))]
    public void Add_SameListInAnyOrder_GivesTheSameTotal(string magnitude)
    {
        long[] amounts = [BeyondDoublePrecision, -3, 1, 60_000, -BeyondDoublePrecision, 7, 28_800_000_000_000_000L];
        long[] reversed = [.. amounts.Reverse()];
        long[] shuffled = [.. amounts];
        new Random(ShuffleSeed).Shuffle(shuffled);

        var totals = new[] { amounts, reversed, shuffled }
            .Select(list => list.Aggregate(0L, (total, amount) => Add(magnitude, total, amount)));

        Assert.All(totals, total => Assert.Equal(28_800_000_000_060_005L, total));
    }

    private static TheoryData<string, long, long> PerMagnitude(params (long Left, long Right)[] pairs)
    {
        var data = new TheoryData<string, long, long>();
        foreach (var type in QuantityTypes)
        {
            foreach (var (left, right) in pairs)
            {
                data.Add(type.Name, left, right);
            }
        }

        return data;
    }

    private static long Add(string magnitude, long left, long right) => magnitude switch
    {
        nameof(Volume) => (new Volume(left) + new Volume(right)).CubicCentimetres,
        nameof(Mass) => (new Mass(left) + new Mass(right)).Grams,
        nameof(WaterVolume) => (new WaterVolume(left) + new WaterVolume(right)).TenthsOfLitre,
        nameof(Duration) => (new Duration(left) + new Duration(right)).Milliseconds,
        _ => throw UnknownMagnitude(magnitude),
    };

    private static long Subtract(string magnitude, long left, long right) => magnitude switch
    {
        nameof(Volume) => (new Volume(left) - new Volume(right)).CubicCentimetres,
        nameof(Mass) => (new Mass(left) - new Mass(right)).Grams,
        nameof(WaterVolume) => (new WaterVolume(left) - new WaterVolume(right)).TenthsOfLitre,
        nameof(Duration) => (new Duration(left) - new Duration(right)).Milliseconds,
        _ => throw UnknownMagnitude(magnitude),
    };

    private static (bool Less, bool Greater, bool LessOrEqual, bool GreaterOrEqual, bool Equal) Compare(
        string magnitude,
        long left,
        long right)
    {
        switch (magnitude)
        {
            case nameof(Volume):
                {
                    Volume first = new(left), second = new(right);
                    return ((first < second), (first > second), (first <= second), (first >= second), (first == second));
                }

            case nameof(Mass):
                {
                    Mass first = new(left), second = new(right);
                    return ((first < second), (first > second), (first <= second), (first >= second), (first == second));
                }

            case nameof(WaterVolume):
                {
                    WaterVolume first = new(left), second = new(right);
                    return ((first < second), (first > second), (first <= second), (first >= second), (first == second));
                }

            case nameof(Duration):
                {
                    Duration first = new(left), second = new(right);
                    return ((first < second), (first > second), (first <= second), (first >= second), (first == second));
                }

            default:
                throw UnknownMagnitude(magnitude);
        }
    }

    // Adding zero goes through the type's own arithmetic, not only through the generated equality.
    private static bool DefaultEqualsZero(string magnitude) => magnitude switch
    {
        nameof(Volume) => default(Volume) + new Volume(0) == new Volume(0),
        nameof(Mass) => default(Mass) + new Mass(0) == new Mass(0),
        nameof(WaterVolume) => default(WaterVolume) + new WaterVolume(0) == new WaterVolume(0),
        nameof(Duration) => default(Duration) + new Duration(0) == new Duration(0),
        _ => throw UnknownMagnitude(magnitude),
    };

    private static ArgumentOutOfRangeException UnknownMagnitude(string magnitude) =>
        new(nameof(magnitude), magnitude, "Unknown magnitude.");
}
