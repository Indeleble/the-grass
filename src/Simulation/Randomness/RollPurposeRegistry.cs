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

/// <summary>
/// The roll purposes of a game (ADR-0005): those of the game, validated once at start-up, and those the mods
/// declare while they are initialized. Declaring is not thread-safe.
/// </summary>
public sealed partial class RollPurposeRegistry
{
    private const string NamePattern = "[a-z][a-z0-9_]*";
    private const string VersionPattern = "(@([2-9]|[1-9][0-9]+))?";

    // Only looked up, never iterated.
    private readonly Dictionary<string, RollPurpose> _purposes = new(StringComparer.Ordinal);
    private readonly Dictionary<ulong, string> _textByHash = [];
    private readonly Func<string, ulong> _hash;

    private RollPurposeRegistry(Func<string, ulong> hash) => _hash = hash;

    /// <summary>
    /// Registers the declared text ids, each <c>&lt;system&gt;.&lt;purpose&gt;</c> with an optional version
    /// <c>@n</c>, n from 2. Throws <see cref="ArgumentException"/> on a malformed id and on two ids with
    /// the same hash, which includes one text declared twice.
    /// </summary>
    public static RollPurposeRegistry Validate(IEnumerable<string> textIds) =>
        Validate(textIds, static textId => StableHash.OfText(textId));

    /// <summary>Same validation with another hash, so that a collision can be provoked.</summary>
    internal static RollPurposeRegistry Validate(IEnumerable<string> textIds, Func<string, ulong> hash)
    {
        // Ordinal order, so that the error reported does not depend on the order of declaration.
        var sorted = textIds.Order(StringComparer.Ordinal).ToList();
        var registry = new RollPurposeRegistry(hash);
        foreach (var textId in sorted)
        {
            RejectMalformed(textId);
            registry.Add(textId);
        }

        return registry;
    }

    /// <summary>The purpose declared as <paramref name="textId"/>. Resolve it once, never inside a loop.</summary>
    public RollPurpose Get(string textId) =>
        _purposes.TryGetValue(textId, out var purpose)
            ? purpose
            : throw new KeyNotFoundException($"Roll purpose '{textId}' is not declared.");

    /// <summary>
    /// Declares <c>mod:&lt;modId&gt;/&lt;name&gt;</c>, the name with an optional version <c>@n</c>, n from 2.
    /// Throws <see cref="ArgumentException"/> on a malformed id or name, on a purpose declared twice and on
    /// the hash of a purpose already declared.
    /// </summary>
    public RollPurpose DeclareForMod(string modId, string name)
    {
        // Each half is checked on its own, so that neither can carry the separators of the prefix.
        if (!ModIdForm().IsMatch(modId) || !ModPurposeNameForm().IsMatch(name))
        {
            throw new ArgumentException(
                $"Mod '{modId}' cannot declare the roll purpose '{name}': an id is lowercase ASCII, digits and '_',"
                + " and a name is <purpose>[@n].",
                nameof(name));
        }

        var textId = $"mod:{modId}/{name}";
        if (_purposes.ContainsKey(textId))
        {
            throw new ArgumentException($"Mod '{modId}' declares the roll purpose '{textId}' twice.", nameof(name));
        }

        return Add(textId);
    }

    private RollPurpose Add(string textId)
    {
        var purpose = new RollPurpose(_hash(textId));
        if (!_textByHash.TryAdd(purpose.Hash, textId))
        {
            throw new ArgumentException(
                $"Roll purposes '{_textByHash[purpose.Hash]}' and '{textId}' have the same hash.", nameof(textId));
        }

        _purposes.Add(textId, purpose);
        return purpose;
    }

    private static void RejectMalformed(string textId)
    {
        if (!PurposeForm().IsMatch(textId))
        {
            throw new ArgumentException(
                $"Roll purpose '{textId}' is not of the form <system>.<purpose>[@n].", nameof(textId));
        }
    }

    // Names are content ids: lowercase ASCII and '_' (ADR-0007). \z, because $ accepts a final newline.
    [GeneratedRegex(@"\A" + NamePattern + @"\." + NamePattern + VersionPattern + @"\z", RegexOptions.CultureInvariant)]
    private static partial Regex PurposeForm();

    [GeneratedRegex(@"\A" + NamePattern + VersionPattern + @"\z", RegexOptions.CultureInvariant)]
    private static partial Regex ModPurposeNameForm();

    // The id of the mod manifest (ADR-0021 D4), which unlike a content id may start with a digit.
    [GeneratedRegex(@"\A[a-z0-9_]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex ModIdForm();
}
