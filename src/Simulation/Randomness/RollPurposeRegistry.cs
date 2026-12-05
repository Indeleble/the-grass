using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TheGrass.Simulation.Randomness;

/// <summary>Roll purposes of the partida system.</summary>
public static class PartidaRollPurposes
{
    /// <summary>Rolls of a founder. Word A of the key is the founder index; B and C are unused.</summary>
    public const string Founder = "partida.fundador";
}

/// <summary>The roll purposes of a game, validated once at start-up (ADR-0005).</summary>
public sealed partial class RollPurposeRegistry
{
    // Only looked up, never iterated.
    private readonly Dictionary<string, RollPurpose> _purposes;

    private RollPurposeRegistry(Dictionary<string, RollPurpose> purposes) => _purposes = purposes;

    /// <summary>
    /// Registers the declared text ids, each <c>&lt;system&gt;.&lt;purpose&gt;</c> with an optional version
    /// <c>@n</c>, n from 2. Throws <see cref="ArgumentException"/> on a malformed id and on two ids with
    /// the same hash, which includes one text declared twice.
    /// </summary>
    public static RollPurposeRegistry Validate(IEnumerable<string> textIds) =>
        Validate(textIds, static textId => StableHash.OfText(textId));

    /// <summary>Same validation with another hash, so that a collision can be provoked.</summary>
    public static RollPurposeRegistry Validate(IEnumerable<string> textIds, Func<string, ulong> hash)
    {
        // Ordinal order, so that the error reported does not depend on the order of declaration.
        var sorted = textIds.Order(StringComparer.Ordinal).ToList();
        var purposes = new Dictionary<string, RollPurpose>(StringComparer.Ordinal);
        var textByHash = new Dictionary<ulong, string>();
        foreach (var textId in sorted)
        {
            RejectMalformed(textId);
            var purpose = new RollPurpose(hash(textId));
            if (!textByHash.TryAdd(purpose.Hash, textId))
            {
                throw new ArgumentException(
                    $"Roll purposes '{textByHash[purpose.Hash]}' and '{textId}' have the same hash.",
                    nameof(textIds));
            }

            purposes.Add(textId, purpose);
        }

        return new RollPurposeRegistry(purposes);
    }

    /// <summary>The purpose declared as <paramref name="textId"/>. Resolve it once, never inside a loop.</summary>
    public RollPurpose Get(string textId) =>
        _purposes.TryGetValue(textId, out var purpose)
            ? purpose
            : throw new KeyNotFoundException($"Roll purpose '{textId}' is not declared.");

    /// <summary>Declares the roll purpose <paramref name="name"/> of a mod, after those of the game.</summary>
    public RollPurpose DeclareForMod(string modId, string name) => throw new NotImplementedException();

    private static void RejectMalformed(string textId)
    {
        if (!PurposeForm().IsMatch(textId))
        {
            throw new ArgumentException(
                $"Roll purpose '{textId}' is not of the form <system>.<purpose>[@n].", nameof(textId));
        }
    }

    // Both names are content ids: lowercase ASCII and '_' (ADR-0007). \z, because $ accepts a final newline.
    [GeneratedRegex(@"\A[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*(@([2-9]|[1-9][0-9]+))?\z", RegexOptions.CultureInvariant)]
    private static partial Regex PurposeForm();
}
