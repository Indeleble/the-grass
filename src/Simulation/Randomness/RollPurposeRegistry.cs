using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Randomness;

/// <summary>Roll purposes of the partida system.</summary>
public static class PartidaRollPurposes
{
    /// <summary>Rolls of a founder. Word A of the key is the founder index; B and C are unused.</summary>
    public const string Founder = "";
}

/// <summary>The roll purposes of a game, validated once at start-up (ADR-0005).</summary>
public sealed class RollPurposeRegistry
{
    public static RollPurposeRegistry Validate(IEnumerable<string> textIds) =>
        throw new NotImplementedException();

    /// <summary>Same validation with another hash, so that a collision can be provoked.</summary>
    public static RollPurposeRegistry Validate(IEnumerable<string> textIds, Func<string, ulong> hash) =>
        throw new NotImplementedException();

    /// <summary>The purpose declared as <paramref name="textId"/>. Resolve it once, never inside a loop.</summary>
    public RollPurpose Get(string textId) => throw new NotImplementedException();
}
