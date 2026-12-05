using System;
using TheGrass.ModApi;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Mods;

/// <summary>The randomness of one mod, over the keyed randomness of the game (ADR-0021 D7).</summary>
public sealed class ModRandom : IModRandom
{
    public ModRandom(KeyedRandom random, RollPurposeRegistry purposes, string modId)
    {
    }

    public ModRollPurpose RegisterRollPurpose(string name) => throw new NotImplementedException();

    public ulong Bits(ModRollPurpose purpose, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0) =>
        throw new NotImplementedException();

    public ulong Below(ModRollPurpose purpose, ulong bound, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0) =>
        throw new NotImplementedException();

    public bool Chance(
        ModRollPurpose purpose,
        ulong numerator,
        ulong denominator,
        ulong a = 0,
        ulong b = 0,
        ulong c = 0,
        uint index = 0) => throw new NotImplementedException();
}
