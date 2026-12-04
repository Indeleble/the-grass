using System;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class XxHash64Tests
{
    // Official vectors: Cyan4973/xxHash, tag v0.8.2, cli/xsum_sanity_check.c
    // (XSUM_XXH64_testdata, XSUM_fillTestBuffer and its PRIME32 / PRIME64).
    private const ulong SanityPrime32 = 2654435761UL;
    private const ulong SanityPrime64 = 11400714785074694797UL;

    [Theory]
    [InlineData(0, 0UL, 0xEF46DB3751D8E999UL)]
    [InlineData(0, SanityPrime32, 0xAC75FDA2929B17EFUL)]
    [InlineData(1, 0UL, 0xE934A84ADB052768UL)]
    [InlineData(1, SanityPrime32, 0x5014607643A9B4C3UL)]
    [InlineData(4, 0UL, 0x9136A0DCA57457EEUL)]
    [InlineData(14, 0UL, 0x8282DCC4994E35C8UL)]
    [InlineData(14, SanityPrime32, 0xC3BD6BF63DEB6DF0UL)]
    [InlineData(222, 0UL, 0xB641AE8CB691C174UL)]
    [InlineData(222, SanityPrime32, 0x20CB8AB7AE10C14AUL)]
    public void Hash_OfficialSanityVector_MatchesBitForBit(int length, ulong seed, ulong expected)
    {
        var input = SanityBuffer(length);

        var hash = XxHash64.Hash(input, seed);

        Assert.Equal(expected, hash);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(7)]
    public void Hash_SliceAtUnalignedOffset_MatchesOfficialVector(int offset)
    {
        var shifted = new byte[offset + 222];
        SanityBuffer(222).CopyTo(shifted, offset);

        var hash = XxHash64.Hash(shifted.AsSpan(offset), 0);

        Assert.Equal(0xB641AE8CB691C174UL, hash);
    }

    private static byte[] SanityBuffer(int length)
    {
        var buffer = new byte[length];
        var generator = SanityPrime32;
        for (var i = 0; i < length; i++)
        {
            buffer[i] = (byte)(generator >> 56);
            generator = unchecked(generator * SanityPrime64);
        }

        return buffer;
    }
}
