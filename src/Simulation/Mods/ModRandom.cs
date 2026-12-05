using System;
using System.Collections.Generic;
using TheGrass.ModApi;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Mods;

/// <summary>
/// The randomness of one mod, over the keyed randomness of the game (ADR-0021 D7). The host creates one per
/// mod with its id, so that the mod neither chooses the prefix of its purposes nor sees the seed.
/// </summary>
public sealed class ModRandom(KeyedRandom random, RollPurposeRegistry purposes, string modId) : IModRandom
{
    // Only looked up, never iterated.
    private readonly HashSet<ulong> _registered = [];

    /// <summary>Registers <c>mod:&lt;id&gt;/&lt;name&gt;</c> as a purpose of this mod.</summary>
    public ModRollPurpose RegisterRollPurpose(string name)
    {
        var purpose = purposes.DeclareForMod(modId, name);
        _registered.Add(purpose.Hash);
        return new ModRollPurpose(purpose.Hash);
    }

    public ulong Bits(ModRollPurpose purpose, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0) =>
        random.Bits(KeyOf(purpose, a, b, c), index);

    public ulong Below(ModRollPurpose purpose, ulong bound, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0) =>
        random.Below(KeyOf(purpose, a, b, c), bound, index);

    public bool Chance(
        ModRollPurpose purpose,
        ulong numerator,
        ulong denominator,
        ulong a = 0,
        ulong b = 0,
        ulong c = 0,
        uint index = 0) => random.Chance(KeyOf(purpose, a, b, c), numerator, denominator, index);

    private RollKey KeyOf(ModRollPurpose purpose, ulong a, ulong b, ulong c) =>
        _registered.Contains(purpose.Hash)
            ? new RollKey(new RollPurpose(purpose.Hash), a, b, c)
            : throw new ArgumentException(
                $"Mod '{modId}' has not registered the roll purpose with hash {purpose.Hash}.", nameof(purpose));
}
