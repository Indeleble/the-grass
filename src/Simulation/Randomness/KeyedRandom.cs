using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

// The tests reach what the game must not: the edges of Below and Chance with chosen bits, instead of searching
// for keys that give them, and purposes built from any hash, to provoke collisions.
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

    /// <summary>The rolls of a key, for a caller that draws several of them.</summary>
    public RollBase BaseOf(in RollKey key) => new(HashOf(key));

    /// <summary>Integer in [0, <paramref name="bound"/>).</summary>
    public ulong Below(in RollKey key, ulong bound, uint index = 0) => Reduce(Bits(key, index), bound);

    /// <summary>True with probability <paramref name="numerator"/>/<paramref name="denominator"/>.</summary>
    public bool Chance(in RollKey key, ulong numerator, ulong denominator, uint index = 0) =>
        Succeeds(Bits(key, index), numerator, denominator);

    // Multiply-high without rejection (ADR-0005): one roll per index, with a bias below bound / 2^64.
    internal static ulong Reduce(ulong bits, ulong bound)
    {
        ArgumentOutOfRangeException.ThrowIfZero(bound);
        return Math.BigMul(bits, bound, out _);
    }

    // The high half is below the numerator exactly when bits * denominator < numerator * 2^64.
    internal static bool Succeeds(ulong bits, ulong numerator, ulong denominator)
    {
        ArgumentOutOfRangeException.ThrowIfZero(denominator);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(numerator, denominator);
        return Reduce(bits, denominator) < numerator;
    }

    private ulong HashOf(in RollKey key)
    {
        // Hash 0 is default(RollPurpose): never resolved, and systems with the same words would share its rolls.
        if (key.Purpose.Hash == 0)
        {
            throw new ArgumentException("The key has no roll purpose: take it from the registry.", nameof(key));
        }

        Span<byte> bytes = stackalloc byte[KeyBytes];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, key.Purpose.Hash);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[8..], key.A);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[16..], key.B);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[24..], key.C);
        return XxHash64.Hash(bytes, _seed.Value);
    }
}
