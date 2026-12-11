using System;
using System.Collections.Generic;

namespace TheGrass.Content.Mods;

/// <summary>What a mod brings, deduced from its folder (ADR-0021 D4).</summary>
[Flags]
public enum ModKinds
{
    None = 0,
    Data = 1,
    Code = 2,
    Resources = 4,
}

/// <summary>One mod of the list. Without a manifest it is in error, and <see cref="Errors"/> says why.</summary>
public sealed record DiscoveredMod(
    string Id, string Folder, ModManifest? Manifest, ModKinds Kinds, IReadOnlyList<ContentError> Errors);

public static class ModDiscovery
{
    /// <param name="modsFolder">The folder that holds one folder per mod.</param>
    /// <param name="activeIds">The active mods, in the order of the player.</param>
    public static IReadOnlyList<DiscoveredMod> Discover(string modsFolder, IReadOnlyList<string> activeIds) =>
        throw new NotImplementedException();
}
