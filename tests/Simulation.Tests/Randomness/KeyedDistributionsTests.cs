using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class KeyedDistributionsTests
{
    private const string Seed = "the-grass";
    private const string Founder = "game.founder";
    private const int ThreadCount = 8;
    private const int SampleSize = 1000;
    private const double Scale = 4.5;
    private const double Shape = 2.0;

    // Golden table: these values freeze every world. A change in the distributions raises DetMath.Version
    // (ADR-0004 D11); a change in the bits of a key requires an ADR (ADR-0005).
    // Their keys are rows of the golden table of KeyedRandomTests. An independent Python implementation
    // (statistics.NormalDist, which is also AS 241, and math) gives the same Unit and at most 1 ulp apart
    // for the others.
    // The rows of game.founder (ADR-0026, M-5) were recomputed that way: the Python values of 4 of the 15 doubles are 1 ulp
    // from the frozen ones below, which are those of DetMath.
    [Theory]
    [InlineData(Seed, Founder, 1UL, 0UL, 0UL, 0U, 4.5, 2.0,
        0x3FEB003E0082C568UL, 0x3FF0296CDF12581DUL, 0x3FFDACAAF13D0B13UL)]
    [InlineData(Seed, Founder, 12UL, 0UL, 0UL, 0U, 4.5, 2.0,
        0x3FE4D0C9A5C9516FUL, 0x3FD8BEA0B8DE270EUL, 0x40079B9390371E91UL)]
    [InlineData(Seed, Founder, 1UL, 0UL, 0UL, 1U, 4.5, 2.0,
        0x3F9A50FD873498C0UL, 0xBFFF2B8C93EF179FUL, 0x4021389528592550UL)]
    [InlineData("", Founder, 1UL, 0UL, 0UL, 0U, 1.0, 1.0,
        0x3FEE68B51605DA62UL, 0x3FFA5C8820D46F75UL, 0x3FAA1C426FD3E970UL)]
    [InlineData("Valle del Año", Founder, 1UL, 0UL, 0UL, 0U, 70.0, 3.5,
        0x3FEA5F6531820DEEUL, 0x3FEDCD061395701FUL, 0x4045E34D9F35BE2EUL)]
    [InlineData(Seed, "lifecycle.death", 7UL, 365UL, 0UL, 0U, 70.0, 3.5,
        0x3FE6A97A319FDB82UL, 0x3FE18A079AACC684UL, 0x4049D3158223243CUL)]
    [InlineData(Seed, "prueba.tres_palabras", 1UL, 2UL, 3UL, 0U, 0.25, 1.5,
        0x3FC287439638C944UL, 0xBFF0F28240456BF0UL, 0x3FD8D35C9E4E3B7BUL)]
    [InlineData(Seed, "prueba.limites", ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, uint.MaxValue, 4.5, 2.0,
        0x3FC37A6D013CC640UL, 0xBFF06F3A8A392E81UL, 0x4018B2C31AFDE550UL)]
    public void KeyedDraws_GoldenTable_MatchBitForBit(
        string seed, string purpose, ulong a, ulong b, ulong c, uint index, double scale, double shape,
        ulong unit, ulong normal, ulong weibull)
    {
        var random = RandomFor(seed);
        var key = new RollKey(PurposeOf(purpose), a, b, c);

        var drawn = (
            BitsOf(random.Unit(key, index)),
            BitsOf(random.StandardNormal(key, index)),
            BitsOf(random.Weibull(key, scale, shape, index)));

        Assert.Equal((unit, normal, weibull), drawn);
    }

    [Fact]
    public void Unit_IsTheDistributionOfTheBitsOfTheSameKeyAndIndex()
    {
        var random = RandomFor(Seed);

        Assert.All(SampleRolls(), roll => Assert.Equal(
            BitsOf(Distributions.Unit(random.Bits(roll.Key, roll.Index))),
            BitsOf(random.Unit(roll.Key, roll.Index))));
    }

    [Fact]
    public void StandardNormal_IsTheDistributionOfTheBitsOfTheSameKeyAndIndex()
    {
        var random = RandomFor(Seed);

        Assert.All(SampleRolls(), roll => Assert.Equal(
            BitsOf(Distributions.StandardNormal(random.Bits(roll.Key, roll.Index))),
            BitsOf(random.StandardNormal(roll.Key, roll.Index))));
    }

    [Fact]
    public void Weibull_IsTheDistributionOfTheBitsOfTheSameKeyAndIndex()
    {
        var random = RandomFor(Seed);

        Assert.All(SampleRolls(), roll => Assert.Equal(
            BitsOf(Distributions.Weibull(random.Bits(roll.Key, roll.Index), Scale, Shape)),
            BitsOf(random.Weibull(roll.Key, Scale, Shape, roll.Index))));
    }

    // Strictly below the next double after roll 0 and not below roll 0 itself: only a roll equal to roll 0
    // does both, so UnitBelow cannot be drawing another index.
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(5UL)]
    [InlineData(8UL)]
    [InlineData(13UL)]
    public void RealDraws_WithoutIndex_AreTheFirstRoll(ulong subject)
    {
        var random = RandomFor(Seed);
        var key = KeyOf(subject);
        var first = random.Unit(key, 0U);

        var drawn = (
            random.Unit(key),
            random.StandardNormal(key),
            random.Weibull(key, Scale, Shape),
            random.UnitBelow(key, first),
            random.UnitBelow(key, Math.BitIncrement(first)));

        Assert.Equal(
            (first, random.StandardNormal(key, 0U), random.Weibull(key, Scale, Shape, 0U), false, true),
            drawn);
    }

    // The domain of the Weibull parameters is the one of the distribution; it is not repeated here.
    [Theory]
    [InlineData(0.0, Shape)]
    [InlineData(Scale, 0.5)]
    public void Weibull_ScaleOrShapeOutsideDomain_Throws(double scale, double shape)
    {
        var random = RandomFor(Seed);

        Assert.Throws<ArgumentOutOfRangeException>(() => random.Weibull(KeyOf(1), scale, shape));
    }

    [Fact]
    public void UnitBelow_ProbabilityZero_IsNeverTrue()
    {
        var random = RandomFor(Seed);

        Assert.All(SampleRolls(), roll => Assert.False(random.UnitBelow(roll.Key, 0.0, roll.Index)));
    }

    [Fact]
    public void UnitBelow_ProbabilityOne_IsAlwaysTrue()
    {
        var random = RandomFor(Seed);

        Assert.All(SampleRolls(), roll => Assert.True(random.UnitBelow(roll.Key, 1.0, roll.Index)));
    }

    // The comparison is strict: a probability equal to the roll fails and the next double succeeds.
    [Fact]
    public void UnitBelow_AroundTheRollOfTheSameKeyAndIndex_IsStrictlyBelow()
    {
        var random = RandomFor(Seed);

        Assert.All(SampleRolls(), roll =>
        {
            double unit = random.Unit(roll.Key, roll.Index);
            Assert.False(random.UnitBelow(roll.Key, unit, roll.Index));
            Assert.True(random.UnitBelow(roll.Key, Math.BitIncrement(unit), roll.Index));
        });
    }

    [Theory]
    [InlineData(-double.Epsilon)]
    [InlineData(-1.0)]
    [InlineData(1.0000000000000002)]
    [InlineData(2.0)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void UnitBelow_ProbabilityOutsideZeroToOne_Throws(double probability)
    {
        var random = RandomFor(Seed);

        Assert.Throws<ArgumentOutOfRangeException>(() => random.UnitBelow(KeyOf(1), probability));
    }

    [Fact]
    public void RealDraws_FromSeveralThreads_GiveTheSameBits()
    {
        var expected = DrawAll(RandomFor(Seed));
        var shared = RandomFor(Seed);
        var results = new List<(ulong, ulong, ulong, bool)>[ThreadCount];
        using var start = new Barrier(ThreadCount);

        var threads = Enumerable.Range(0, ThreadCount)
            .Select(slot => new Thread(() =>
            {
                start.SignalAndWait();
                results[slot] = DrawAll(shared);
            }))
            .ToList();
        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());

        Assert.All(results, result => Assert.Equal(expected, result));
    }

    private static KeyedRandom RandomFor(string seed) => new(WorldSeed.FromText(seed));

    private static RollPurpose PurposeOf(string text) => new(StableHash.OfText(text));

    private static RollKey KeyOf(ulong subject) => new(PurposeOf("prueba.reales"), subject);

    private static List<(RollKey Key, uint Index)> SampleRolls() =>
        Enumerable.Range(0, SampleSize)
            .Select(i => (KeyOf((ulong)(i / 4)), (uint)(i % 4)))
            .ToList();

    // An exception thrown inside a worker thread would end the test process, so this stays total: if the
    // draws are missing, the expected list fails first on the calling thread.
    private static List<(ulong, ulong, ulong, bool)> DrawAll(KeyedRandom random) =>
        SampleRolls()
            .Select(roll => (
                BitsOf(random.Unit(roll.Key, roll.Index)),
                BitsOf(random.StandardNormal(roll.Key, roll.Index)),
                BitsOf(random.Weibull(roll.Key, Scale, Shape, roll.Index)),
                random.UnitBelow(roll.Key, 0.5, roll.Index)))
            .ToList();

    private static ulong BitsOf(double value) => BitConverter.DoubleToUInt64Bits(value);
}
