using System;
using System.Collections.Generic;

namespace TheGrass.Content.Mods;

/// <summary>A version MAJOR.MINOR.PATCH.</summary>
public readonly record struct ModVersion(int Major, int Minor, int Patch) : IComparable<ModVersion>
{
    public static ModVersion Parse(string text) => throw new NotImplementedException();

    public int CompareTo(ModVersion other) => throw new NotImplementedException();

    public static bool operator <(ModVersion left, ModVersion right) => left.CompareTo(right) < 0;

    public static bool operator >(ModVersion left, ModVersion right) => left.CompareTo(right) > 0;

    public static bool operator <=(ModVersion left, ModVersion right) => left.CompareTo(right) <= 0;

    public static bool operator >=(ModVersion left, ModVersion right) => left.CompareTo(right) >= 0;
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
}
