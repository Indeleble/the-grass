using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

// The edges of Below and Chance are tested with chosen bits instead of searching for keys that give them.
[assembly: InternalsVisibleTo("TheGrass.Simulation.Tests")]

namespace TheGrass.Simulation.Randomness;

/// <summary>Stateless source of randomness of a game (ADR-0005). Immutable, so safe to share across threads.</summary>
public sealed class KeyedRandom(WorldSeed seed)
{
    // Canonical key layout, frozen by ADR-0005: purpose and three subject words.
    private const int KeyBytes = 4 * sizeof(ulong);

    private readonly WorldSeed _seed = seed;

    /// <summary>The 64 bits of roll <paramref name="index"/> of a key.</summary>
    public ulong Bits(in RollKey key, uint index = 0) => SplitMix64.Output(HashOf(key), index);

    /// <summary>Integer in [0, <paramref name="bound"/>).</summary>
    public ulong Below(in RollKey key, ulong bound, uint index = 0) => throw new NotImplementedException();

    /// <summary>True with probability <paramref name="numerator"/>/<paramref name="denominator"/>.</summary>
    public bool Chance(in RollKey key, ulong numerator, ulong denominator, uint index = 0) =>
        throw new NotImplementedException();

    internal static ulong Reduce(ulong bits, ulong bound) => throw new NotImplementedException();

    internal static bool Succeeds(ulong bits, ulong numerator, ulong denominator) =>
        throw new NotImplementedException();

    private ulong HashOf(in RollKey key)
    {
        Span<byte> bytes = stackalloc byte[KeyBytes];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, key.Purpose.Hash);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[8..], key.A);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[16..], key.B);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[24..], key.C);
        return XxHash64.Hash(bytes, _seed.Value);
    }
}
