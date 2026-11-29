// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
namespace Base;

/// <summary>
/// Seeded xorshift32. The simulation side of a spike must take its randomness from an injected Rng:
/// no System.Random, no DateTime, no global state.
/// </summary>
public struct Rng
{
    private uint _s;
    public Rng(uint seed) { _s = seed == 0 ? 0x1234567u : seed; }
    public uint Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s; }
    /// <summary>Uniform in [0, 1).</summary>
    public float NextFloat() => (Next() & 0xFFFFFF) / (float)0x1000000;
    /// <summary>Hash of an integer lattice point; stateless, for value noise.</summary>
    public static float Lattice(int x, int y, uint seed)
    {
        uint h = seed + (uint)x * 0x27D4EB2Du + (uint)y * 0x165667B1u;
        h ^= h >> 15; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; h ^= h >> 16;
        return (h & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f;
    }
}
