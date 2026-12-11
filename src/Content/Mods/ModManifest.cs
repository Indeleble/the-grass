using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content.Mods;

/// <summary>A version MAJOR.MINOR.PATCH.</summary>
public readonly record struct ModVersion(int Major, int Minor, int Patch) : IComparable<ModVersion>
{
    /// <summary>Throws <see cref="FormatException"/> unless the text is three numbers with dots between.</summary>
    public static ModVersion Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var parts = text.Split('.');
        return parts.Length == 3
            ? new ModVersion(Number(parts[0]), Number(parts[1]), Number(parts[2]))
            : throw new FormatException($"'{text}' is not MAJOR.MINOR.PATCH.");
    }

    public int CompareTo(ModVersion other) =>
        (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));

    public static bool operator <(ModVersion left, ModVersion right) => left.CompareTo(right) < 0;

    public static bool operator >(ModVersion left, ModVersion right) => left.CompareTo(right) > 0;

    public static bool operator <=(ModVersion left, ModVersion right) => left.CompareTo(right) <= 0;

    public static bool operator >=(ModVersion left, ModVersion right) => left.CompareTo(right) >= 0;

    private static int Number(string text) => int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
}

/// <summary>A mod another one needs, with the oldest version that serves, if it asks for one.</summary>
public sealed record ModDependency(string Id, ModVersion? VersionMin);

/// <summary>What <c>mod.jsonc</c> says (ADR-0021 D4).</summary>
public sealed record ModManifest(
    string Id,
    string Name,
    ModVersion Version,
    ModVersion ModApiMin,
    ModVersion ModApiMaxExcl,
    IReadOnlyList<ModDependency> Requires)
{
    public string Author { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    /// <summary>The assembly as written, relative to the folder of the mod; null if it declares none.</summary>
    public string? Assembly { get; init; }

    /// <summary>The package of resources as written; null if it declares none.</summary>
    public string? Pck { get; init; }

    private static readonly SchemaValidator Schema = new(SchemaText(), "mod.schema.json");

    /// <param name="file">The name of the file in the errors.</param>
    /// <param name="text">Its content.</param>
    /// <param name="manifest">Null when there are errors.</param>
    /// <returns>Every error of the file.</returns>
    internal static IReadOnlyList<ContentError> Read(string file, string text, out ModManifest? manifest)
    {
        manifest = null;
        if (!JsoncReader.TryRead(file, text, out var document, out var syntax))
        {
            return [syntax];
        }

        var errors = Schema.Validate(file, document);
        if (errors.Count == 0)
        {
            manifest = From((JsonObject)document.Root!);
        }

        return errors;
    }

    private static ModManifest From(JsonObject root)
    {
        var min = ModVersion.Parse(Text(root, "modapi_min")!);
        var max = Text(root, "modapi_max_excl") is { } written
            ? ModVersion.Parse(written)
            : new ModVersion(min.Major + 1, 0, 0);
        var requires = (root["requires"] as JsonArray)?.Cast<JsonObject>().Select(entry => new ModDependency(
            Text(entry, "id")!,
            Text(entry, "version_min") is { } version ? ModVersion.Parse(version) : null));
        return new ModManifest(
            Text(root, "id")!, Text(root, "name")!, ModVersion.Parse(Text(root, "version")!), min, max,
            requires?.ToArray() ?? [])
        {
            Author = Text(root, "author") ?? string.Empty,
            Description = Text(root, "description") ?? string.Empty,
            Assembly = Text(root, "assembly"),
            Pck = Text(root, "pck"),
        };
    }

    private static string? Text(JsonObject node, string key) => node[key]?.GetValue<string>();

    private static string SchemaText()
    {
        using var stream = typeof(ModManifest).Assembly.GetManifestResourceStream("mod.schema.json")
            ?? throw new InvalidOperationException("The schema of mod.jsonc is not in the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
