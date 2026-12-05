using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>
/// Stable identity of a kind of roll: the stable hash of its text id (ADR-0005). Outside this assembly only
/// <see cref="RollPurposeRegistry"/> gives one with a hash, so that every purpose is declared and checked for
/// collisions; <c>default</c>, with hash 0, is the one a struct cannot forbid, so <see cref="KeyedRandom"/>
/// refuses to roll with it.
/// </summary>
public readonly record struct RollPurpose
{
    internal RollPurpose(ulong hash) => Hash = hash;

    public ulong Hash { get; }
}

/// <summary>
/// The rolls of one key with its H already computed, so that many rolls of a subject cost a single H
/// (ADR-0005). Each roll is the one <see cref="KeyedRandom"/> gives for that key and index; a real draw
/// applies <c>Distributions</c> to <see cref="Bits"/>. Only <see cref="KeyedRandom.BaseOf"/> gives one that
/// rolls: <c>default</c> throws.
/// </summary>
public readonly struct RollBase
{
    private readonly ulong _base;

    // Not a sentinel value of _base: every 64 bits are a possible H.
    private readonly bool _isHashed;

    internal RollBase(ulong hashOfKey)
    {
        _base = hashOfKey;
        _isHashed = true;
    }

    /// <summary>The 64 bits of roll <paramref name="index"/>.</summary>
    public ulong Bits(uint index = 0) =>
        _isHashed
            ? SplitMix64.Output(_base, index)
            : throw new InvalidOperationException($"A roll base comes from {nameof(KeyedRandom.BaseOf)}.");

    /// <summary>Integer in [0, <paramref name="bound"/>).</summary>
    public ulong Below(ulong bound, uint index = 0) => KeyedRandom.Reduce(Bits(index), bound);

    /// <summary>True with probability <paramref name="numerator"/>/<paramref name="denominator"/>.</summary>
    public bool Chance(ulong numerator, ulong denominator, uint index = 0) =>
        KeyedRandom.Succeeds(Bits(index), numerator, denominator);
}

/// <summary>
/// Canonical key of a roll: always a purpose and three subject words, 0 when unused. The purpose defines
/// what each word means and documents it next to its constant. A word holds a content id as the stable
/// hash of its text, an entity by its id, or an integer time; never a load integer, a position in a list
/// or real time (ADR-0005).
/// </summary>
public readonly record struct RollKey(RollPurpose Purpose, ulong A = 0, ulong B = 0, ulong C = 0);
