namespace TheGrass.ModApi;

/// <summary>A kind of roll of one mod, given out by the game when the mod registers its name.</summary>
public readonly record struct ModRollPurpose(ulong Hash);

/// <summary>
/// Keyed randomness of a mod (ADR-0021 D7, ADR-0005). The same purpose, subject words and index always give
/// the same roll in a game. A purpose the mod has not registered is rejected with an exception.
/// </summary>
public interface IModRandom
{
    /// <summary>The 64 bits of roll <paramref name="index"/> of a key.</summary>
    ulong Bits(ModRollPurpose purpose, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0);

    /// <summary>Integer in [0, <paramref name="bound"/>).</summary>
    ulong Below(ModRollPurpose purpose, ulong bound, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0);

    /// <summary>True with probability <paramref name="numerator"/>/<paramref name="denominator"/>.</summary>
    bool Chance(
        ModRollPurpose purpose,
        ulong numerator,
        ulong denominator,
        ulong a = 0,
        ulong b = 0,
        ulong c = 0,
        uint index = 0);
}
