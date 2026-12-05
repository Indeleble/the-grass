using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class KeyedRandomBaseTests
{
    private static readonly KeyedRandom Random = new(WorldSeed.FromText("the-grass"));

    private static readonly RollPurpose Founder = new(StableHash.OfText("partida.fundador"));

    // Two rows of the golden table of KeyedRandomTests, drawn through a base.
    [Theory]
    [InlineData(0U, 0x51ECBEE2F398FDAEUL)]
    [InlineData(1U, 0x4FDDCEAEA11E2DB9UL)]
    public void BaseOf_Bits_MatchesTheGoldenTable(uint index, ulong expected)
    {
        var rolls = Random.BaseOf(new RollKey(Founder, 1UL));

        Assert.Equal(expected, rolls.Bits(index));
    }

    [Fact]
    public void BaseOf_WithoutIndex_IsTheFirstRoll()
    {
        var rolls = Random.BaseOf(new RollKey(Founder, 1UL));

        Assert.Equal(0x51ECBEE2F398FDAEUL, rolls.Bits());
    }

    [Theory]
    [InlineData(0UL, 0UL, 0UL)]
    [InlineData(1UL, 2UL, 3UL)]
    [InlineData(ulong.MaxValue, ulong.MaxValue, ulong.MaxValue)]
    public void OneBase_Bits_AreThoseOfItsKeyAtEveryIndexInAnyOrder(ulong a, ulong b, ulong c)
    {
        var key = new RollKey(Founder, a, b, c);

        var rolls = Random.BaseOf(key);

        Assert.All(
            Indices().Concat(Indices().Reverse()),
            index => Assert.Equal(Random.Bits(key, index), rolls.Bits(index)));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(7UL)]
    [InlineData(ulong.MaxValue)]
    public void OneBase_Below_IsThatOfItsKey(ulong bound)
    {
        var key = new RollKey(Founder, 1UL, 2UL, 3UL);

        var rolls = Random.BaseOf(key);

        Assert.All(Indices(), index => Assert.Equal(Random.Below(key, bound, index), rolls.Below(bound, index)));
    }

    [Theory]
    [InlineData(0UL, 1UL)]
    [InlineData(1UL, 1UL)]
    [InlineData(1UL, 3UL)]
    [InlineData(ulong.MaxValue / 2, ulong.MaxValue)]
    public void OneBase_Chance_IsThatOfItsKey(ulong numerator, ulong denominator)
    {
        var key = new RollKey(Founder, 1UL, 2UL, 3UL);

        var rolls = Random.BaseOf(key);

        Assert.All(
            Indices(),
            index => Assert.Equal(
                Random.Chance(key, numerator, denominator, index),
                rolls.Chance(numerator, denominator, index)));
    }

    [Fact]
    public void BaseOf_OfAnUnresolvedPurpose_Throws()
    {
        var error = Assert.Throws<ArgumentException>(() => Random.BaseOf(default));

        Assert.Equal("key", error.ParamName);
    }

    // default(RollBase) would otherwise roll from base 0, the same silent values as an unresolved purpose.
    [Fact]
    public void DefaultBase_Bits_Throws() =>
        Assert.Throws<InvalidOperationException>(() => default(RollBase).Bits());

    [Fact]
    public void DefaultBase_Below_Throws() =>
        Assert.Throws<InvalidOperationException>(() => default(RollBase).Below(10UL));

    [Fact]
    public void DefaultBase_Chance_Throws() =>
        Assert.Throws<InvalidOperationException>(() => default(RollBase).Chance(1UL, 2UL));

    private static IEnumerable<uint> Indices() =>
        Enumerable.Range(0, 100).Select(i => (uint)i).Append(uint.MaxValue);
}
