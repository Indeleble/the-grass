namespace TheGrass.Simulation.Randomness;

/// <summary>
/// Stable identity of a kind of roll: the stable hash of its text id (ADR-0005). Outside this assembly only
/// <see cref="RollPurposeRegistry"/> gives one with a hash, so that every purpose is declared and checked for
/// collisions; <c>default</c>, with hash 0, is the one a struct cannot forbid.
/// </summary>
public readonly record struct RollPurpose
{
    internal RollPurpose(ulong hash) => Hash = hash;

    public ulong Hash { get; }
}

/// <summary>The rolls of one key, hashed once.</summary>
public readonly record struct RollBase
{
    public ulong Bits(uint index = 0) => throw new System.NotImplementedException();

    public ulong Below(ulong bound, uint index = 0) => throw new System.NotImplementedException();

    public bool Chance(ulong numerator, ulong denominator, uint index = 0) =>
        throw new System.NotImplementedException();
}

/// <summary>
/// Canonical key of a roll: always a purpose and three subject words, 0 when unused. The purpose defines
/// what each word means and documents it next to its constant. A word holds a content id as the stable
/// hash of its text, an entity by its id, or an integer time; never a load integer, a position in a list
/// or real time (ADR-0005).
/// </summary>
public readonly record struct RollKey(RollPurpose Purpose, ulong A = 0, ulong B = 0, ulong C = 0);
