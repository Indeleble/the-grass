using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class BelowAndChanceTests
{
    private const string Seed = "the-grass";
    private const int SampleSize = 1000;

    // 1/365.25 written as an exact fraction (ADR-0004 D4).
    private const ulong DeathNumerator = 4;
    private const ulong DeathDenominator = 1461;

    // Smallest bits value that is not below 4/1461 of 2^64: ceil(4 * 2^64 / 1461).
    private const ulong DeathBoundary = 0x00B36D8397914269UL;

    // Vectors computed by hand: high 64 bits of the 128-bit product bits * bound.
    [Theory]
    [InlineData(0UL, 1UL, 0UL)]
    [InlineData(ulong.MaxValue, 1UL, 0UL)]
    [InlineData(0x7FFFFFFFFFFFFFFFUL, 2UL, 0UL)]
    [InlineData(0x8000000000000000UL, 2UL, 1UL)]
    [InlineData(ulong.MaxValue, 2UL, 1UL)]
    [InlineData(0UL, ulong.MaxValue, 0UL)]
    [InlineData(1UL, ulong.MaxValue, 0UL)]
    [InlineData(2UL, ulong.MaxValue, 1UL)]
    [InlineData(0x8000000000000000UL, ulong.MaxValue, 0x7FFFFFFFFFFFFFFFUL)]
    [InlineData(ulong.MaxValue, ulong.MaxValue, 0xFFFFFFFFFFFFFFFEUL)]
    public void Reduce_IsTheHighHalfOfTheProduct(ulong bits, ulong bound, ulong expected)
    {
        var value = KeyedRandom.Reduce(bits, bound);

        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(1461UL)]
    [InlineData(ulong.MaxValue)]
    public void Below_IsTheReducedBitsOfTheSameKeyAndIndex(ulong bound)
    {
        var random = NewRandom();

        foreach (var (key, index) in SampleRolls())
        {
            var value = random.Below(key, bound, index);

            Assert.True(value < bound);
            Assert.Equal(HighHalf(random.Bits(key, index), bound), value);
        }
    }

    [Fact]
    public void Below_WithoutIndex_IsTheFirstRoll()
    {
        var random = NewRandom();
        var key = KeyOf(1);

        var value = random.Below(key, ulong.MaxValue);

        Assert.Equal(random.Below(key, ulong.MaxValue, 0U), value);
    }

    [Fact]
    public void Below_ZeroBound_Throws()
    {
        var random = NewRandom();

        Assert.Throws<ArgumentOutOfRangeException>(() => random.Below(KeyOf(1), 0UL));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(DeathDenominator)]
    [InlineData(ulong.MaxValue)]
    public void Chance_ZeroNumerator_IsNeverTrue(ulong denominator)
    {
        var random = NewRandom();

        Assert.All(SampleRolls(), roll => Assert.False(random.Chance(roll.Key, 0UL, denominator, roll.Index)));
        Assert.False(KeyedRandom.Succeeds(0UL, 0UL, denominator));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(DeathDenominator)]
    [InlineData(ulong.MaxValue)]
    public void Chance_NumeratorEqualToDenominator_IsAlwaysTrue(ulong denominator)
    {
        var random = NewRandom();

        Assert.All(SampleRolls(), roll => Assert.True(random.Chance(roll.Key, denominator, denominator, roll.Index)));
        Assert.True(KeyedRandom.Succeeds(ulong.MaxValue, denominator, denominator));
    }

    [Theory]
    [InlineData(0UL, 0UL)]
    [InlineData(1UL, 0UL)]
    [InlineData(2UL, 1UL)]
    [InlineData(DeathDenominator + 1, DeathDenominator)]
    [InlineData(ulong.MaxValue, ulong.MaxValue - 1)]
    public void Chance_InvalidFraction_Throws(ulong numerator, ulong denominator)
    {
        var random = NewRandom();

        Assert.Throws<ArgumentOutOfRangeException>(() => random.Chance(KeyOf(1), numerator, denominator));
    }

    // A comparison in double cannot tell these neighbours apart from the boundary.
    [Theory]
    [InlineData(0UL, true)]
    [InlineData(DeathBoundary - 1, true)]
    [InlineData(DeathBoundary, false)]
    [InlineData(DeathBoundary + 1, false)]
    [InlineData(ulong.MaxValue, false)]
    public void Succeeds_AroundOneIn365Point25_ComparesExactly(ulong bits, bool expected)
    {
        var result = KeyedRandom.Succeeds(bits, DeathNumerator, DeathDenominator);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void DeathBoundary_IsTheExactFrontierIn128Bits()
    {
        var threshold = new BigInteger(DeathNumerator) << 64;

        Assert.True(new BigInteger(DeathBoundary - 1) * DeathDenominator < threshold);
        Assert.True(new BigInteger(DeathBoundary) * DeathDenominator >= threshold);
    }

    [Theory]
    [InlineData(1UL, 2UL)]
    [InlineData(DeathNumerator, DeathDenominator)]
    [InlineData(ulong.MaxValue / 2, ulong.MaxValue)]
    public void Chance_IsTheExactComparisonOfTheSameKeyAndIndex(ulong numerator, ulong denominator)
    {
        var random = NewRandom();

        foreach (var (key, index) in SampleRolls())
        {
            var result = random.Chance(key, numerator, denominator, index);

            var scaled = new BigInteger(random.Bits(key, index)) * denominator;
            Assert.Equal(scaled < (new BigInteger(numerator) << 64), result);
        }
    }

    [Fact]
    public void BelowAndChance_SameKeyAndIndex_GiveTheSameResult()
    {
        var first = RollAll(NewRandom());

        var second = RollAll(NewRandom());

        Assert.Equal(first, second);
    }

    private static KeyedRandom NewRandom() => new(WorldSeed.FromText(Seed));

    private static RollKey KeyOf(ulong subject) =>
        new(new RollPurpose(StableHash.OfText("prueba.enteros")), subject);

    private static List<(RollKey Key, uint Index)> SampleRolls() =>
        Enumerable.Range(0, SampleSize)
            .Select(i => (KeyOf((ulong)(i / 4)), (uint)(i % 4)))
            .ToList();

    private static List<(ulong Value, bool Success)> RollAll(KeyedRandom random) =>
        SampleRolls()
            .Select(roll => (
                random.Below(roll.Key, DeathDenominator, roll.Index),
                random.Chance(roll.Key, 1UL, 2UL, roll.Index)))
            .ToList();

    private static ulong HighHalf(ulong bits, ulong bound) => (ulong)((new BigInteger(bits) * bound) >> 64);
}
