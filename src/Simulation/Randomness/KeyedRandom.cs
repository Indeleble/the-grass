using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Stateless source of randomness of a game (ADR-0005). Immutable, so safe to share across threads.</summary>
public sealed class KeyedRandom
{
    public KeyedRandom(WorldSeed seed)
    {
    }

    /// <summary>The 64 bits of roll <paramref name="index"/> of a key.</summary>
    public ulong Bits(in RollKey key, uint index = 0) => throw new NotImplementedException();
}
