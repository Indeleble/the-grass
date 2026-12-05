using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class KeyedRandomTests
{
    private const string Seed = "the-grass";
    private const string Founder = "partida.fundador";
    private const int ThreadCount = 8;
    private const int SampleSize = 1000;

    // Golden table: these values freeze every world. Changing any of them requires an ADR (ADR-0005).
    // They were produced by an independent Python implementation that first reproduces the official
    // xxHash64 vectors and the SplitMix64 vectors of SplitMix64Tests.
    [Theory]
    [InlineData(Seed, Founder, 1UL, 0UL, 0UL, 0U, 0x51ECBEE2F398FDAEUL)]
    [InlineData(Seed, Founder, 12UL, 0UL, 0UL, 0U, 0x1793CE034D63FFBDUL)]
    [InlineData(Seed, Founder, 1UL, 0UL, 0UL, 1U, 0x4FDDCEAEA11E2DB9UL)]
    [InlineData("", Founder, 1UL, 0UL, 0UL, 0U, 0x6FB6EC0CCC666B74UL)]
    [InlineData("Valle del Año", Founder, 1UL, 0UL, 0UL, 0U, 0x2518898BCD67FB3BUL)]
    [InlineData(Seed, "lifecycle.death", 7UL, 365UL, 0UL, 0U, 0xB54BD18CFEDC15E9UL)]
    [InlineData(Seed, "prueba.tres_palabras", 1UL, 2UL, 3UL, 0U, 0x250E872C7192885EUL)]
    [InlineData(Seed, "prueba.limites", ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, uint.MaxValue, 0x26F4DA02798C837CUL)]
    public void Bits_GoldenTable_MatchesBitForBit(
        string seed, string purpose, ulong a, ulong b, ulong c, uint index, ulong expected)
    {
        var random = RandomFor(seed);

        var bits = random.Bits(new RollKey(PurposeOf(purpose), a, b, c), index);

        Assert.Equal(expected, bits);
    }

    [Fact]
    public void Bits_WithoutIndex_IsTheFirstRoll()
    {
        var random = RandomFor(Seed);

        var bits = random.Bits(new RollKey(PurposeOf(Founder), 1UL));

        Assert.Equal(0x51ECBEE2F398FDAEUL, bits);
    }

    [Fact]
    public void FromText_HashesTheSeedTextWithTheStableHash()
    {
        var seed = WorldSeed.FromText(Seed);

        Assert.Equal(StableHash.OfText(Seed), seed.Value);
    }

    // Normalizing and trimming belong to the input layer (ADR-0009 D7).
    [Theory]
    [InlineData("valle", " valle ")]
    [InlineData("Año", "Año")]
    [InlineData("valle", "Valle")]
    public void FromText_DoesNotNormalizeTheSeedText(string first, string second)
    {
        var firstSeed = WorldSeed.FromText(first);
        var secondSeed = WorldSeed.FromText(second);

        Assert.NotEqual(firstSeed, secondSeed);
    }

    [Fact]
    public void Bits_RequestedInReverseOrder_GivesTheSameValues()
    {
        var keys = SampleRolls();
        var forward = Roll(RandomFor(Seed), keys);

        var backward = Roll(RandomFor(Seed), keys.AsEnumerable().Reverse().ToList());

        Assert.Equal(forward, backward.AsEnumerable().Reverse());
    }

    [Fact]
    public void Bits_RequestedFromSeveralThreads_GivesTheSameValues()
    {
        var keys = SampleRolls();
        var expected = Roll(RandomFor(Seed), keys);
        var shared = RandomFor(Seed);
        var results = new ulong[ThreadCount][];
        using var start = new Barrier(ThreadCount);

        var threads = Enumerable.Range(0, ThreadCount)
            .Select(slot => new Thread(() =>
            {
                start.SignalAndWait();
                results[slot] = Roll(shared, keys);
            }))
            .ToList();
        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());

        Assert.All(results, result => Assert.Equal(expected, result));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("b")]
    [InlineData("c")]
    [InlineData("purpose")]
    [InlineData("seed")]
    [InlineData("index")]
    public void Bits_KeysDifferingInOnlyOneComponent_GiveDifferentValues(string component)
    {
        var values = Enumerable.Range(0, SampleSize)
            .Select(variant => RollVarying(component, (uint)variant))
            .ToList();

        Assert.Equal(SampleSize, values.Distinct().Count());
    }

    [Fact]
    public void Bits_SameValueInAnotherWord_GivesADifferentValue()
    {
        var random = RandomFor(Seed);
        var purpose = PurposeOf(Founder);

        var values = new[]
        {
            random.Bits(new RollKey(purpose, A: 1UL)),
            random.Bits(new RollKey(purpose, B: 1UL)),
            random.Bits(new RollKey(purpose, C: 1UL)),
        };

        Assert.Equal(values.Length, values.Distinct().Count());
    }

    [Fact]
    public void Bits_RepeatedAfterOtherRolls_GivesTheSameValue()
    {
        var random = RandomFor(Seed);
        var key = new RollKey(PurposeOf(Founder), 1UL);
        var first = random.Bits(key);
        Roll(random, SampleRolls());

        var repeated = random.Bits(key);

        Assert.Equal(first, repeated);
    }

    // default(RollPurpose) is the one purpose that code outside the registry can write.
    [Theory]
    [InlineData(0UL, 0U)]
    [InlineData(1UL, 0U)]
    [InlineData(ulong.MaxValue, uint.MaxValue)]
    public void Bits_OfAnUnresolvedPurpose_Throws(ulong word, uint index)
    {
        var random = RandomFor(Seed);
        var key = new RollKey(default, word, word, word);

        var error = Assert.Throws<ArgumentException>(() => random.Bits(key, index));

        Assert.Equal("key", error.ParamName);
    }

    [Fact]
    public void Below_OfAnUnresolvedPurpose_Throws()
    {
        var random = RandomFor(Seed);

        var error = Assert.Throws<ArgumentException>(() => random.Below(default, 10UL));

        Assert.Equal("key", error.ParamName);
    }

    [Fact]
    public void Chance_OfAnUnresolvedPurpose_Throws()
    {
        var random = RandomFor(Seed);

        var error = Assert.Throws<ArgumentException>(() => random.Chance(default, 1UL, 2UL));

        Assert.Equal("key", error.ParamName);
    }

    // The real draws go through Bits, so they inherit the rejection.
    [Fact]
    public void Unit_OfAnUnresolvedPurpose_Throws()
    {
        var random = RandomFor(Seed);

        var error = Assert.Throws<ArgumentException>(() => random.Unit(default));

        Assert.Equal("key", error.ParamName);
    }

    // Structural guard: with no writable field there is no state to save.
    [Fact]
    public void KeyedRandom_HasNoWritableField()
    {
        const BindingFlags AllFields =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        var writable = typeof(KeyedRandom).GetFields(AllFields)
            .Where(field => !field.IsInitOnly && !field.IsLiteral);

        Assert.True(typeof(KeyedRandom).IsSealed);
        Assert.Empty(writable);
    }

    private static KeyedRandom RandomFor(string seed) => new(WorldSeed.FromText(seed));

    private static RollPurpose PurposeOf(string text) => new(StableHash.OfText(text));

    private static List<(RollKey Key, uint Index)> SampleRolls() =>
        Enumerable.Range(0, SampleSize)
            .Select(i => (new RollKey(PurposeOf(Founder), (ulong)(i / 4)), (uint)(i % 4)))
            .ToList();

    private static ulong[] Roll(KeyedRandom random, IReadOnlyList<(RollKey Key, uint Index)> rolls) =>
        rolls.Select(roll => random.Bits(roll.Key, roll.Index)).ToArray();

    private static ulong RollVarying(string component, uint variant)
    {
        var seed = component == "seed" ? $"{Seed}-{variant}" : Seed;
        var purpose = component == "purpose" ? $"prueba.proposito_{variant}" : Founder;
        var key = new RollKey(
            PurposeOf(purpose),
            component == "a" ? variant : 0UL,
            component == "b" ? variant : 0UL,
            component == "c" ? variant : 0UL);
        return RandomFor(seed).Bits(key, component == "index" ? variant : 0U);
    }
}
