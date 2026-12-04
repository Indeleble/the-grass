using System;
using System.Buffers.Binary;

namespace TheGrass.Simulation.Randomness;

/// <summary>Stateless source of randomness of a game (ADR-0005). Immutable, so safe to share across threads.</summary>
public sealed class KeyedRandom(WorldSeed seed)
{
    // Canonical key layout, frozen by ADR-0005: purpose and three subject words.
    private const int KeyBytes = 4 * sizeof(ulong);

    private readonly WorldSeed _seed = seed;

    /// <summary>The 64 bits of roll <paramref name="index"/> of a key.</summary>
    public ulong Bits(in RollKey key, uint index = 0) => SplitMix64.Output(HashOf(key), index);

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
