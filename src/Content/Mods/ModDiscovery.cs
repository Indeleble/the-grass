using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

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

/// <summary>Reads the manifests of the active mods (ADR-0021 D5, step 1).</summary>
public static class ModDiscovery
{
    internal const string ManifestFile = "mod.jsonc";
    internal const string DataFolder = "data";

    // A mod under the origin of the base game could not be told from it.
    // [PREGUNTA: aplicada la recomendada — the id "base" is refused]
    private const string ReservedId = ContentLoader.BaseOrigin;

    /// <param name="modsFolder">The folder that holds one folder per mod.</param>
    /// <param name="activeIds">The active mods, in the order of the player.</param>
    public static IReadOnlyList<DiscoveredMod> Discover(string modsFolder, IReadOnlyList<string> activeIds)
    {
        ArgumentNullException.ThrowIfNull(modsFolder);
        ArgumentNullException.ThrowIfNull(activeIds);
        return [.. activeIds.Distinct(StringComparer.Ordinal).Select(id => Read(Path.Combine(modsFolder, id), id))];
    }

    private static DiscoveredMod Read(string folder, string id)
    {
        var file = $"{id}/{ManifestFile}";
        var path = Path.Combine(folder, ManifestFile);
        if (!File.Exists(path))
        {
            return Failed(id, folder, Error(file, FileReport.RootKey, ErrorMessages.FileAbsent));
        }

        var errors = ModManifest.Read(file, File.ReadAllText(path, Encoding.UTF8), out var manifest);
        if (manifest is null)
        {
            return new DiscoveredMod(id, folder, null, ModKinds.None, errors);
        }

        List<ContentError> faults = [.. Faults(file, folder, id, manifest)];
        return faults.Count > 0
            ? new DiscoveredMod(id, folder, null, ModKinds.None, faults)
            : new DiscoveredMod(id, folder, manifest, KindsOf(folder, manifest), []);
    }

    // What the schema cannot judge: it knows nothing of the folder.
    private static IEnumerable<ContentError> Faults(string file, string folder, string id, ModManifest manifest)
    {
        if (!string.Equals(manifest.Id, id, StringComparison.Ordinal))
        {
            yield return Error(file, "id", $"The id is not the name of the folder, '{id}'.");
        }
        else if (string.Equals(id, ReservedId, StringComparison.Ordinal))
        {
            yield return Error(file, "id", $"The id '{ReservedId}' is that of the game.");
        }

        if (manifest.Assembly is { } assembly && !IsFileOfTheMod(folder, assembly))
        {
            yield return Error(file, "assembly", $"'{assembly}' is not a file of the mod.");
        }

        if (manifest.Pck is { } pck && !IsFileOfTheMod(folder, pck))
        {
            yield return Error(file, "pck", $"'{pck}' is not a file of the mod.");
        }
    }

    private static bool IsFileOfTheMod(string folder, string relative)
    {
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, relative));
        return path.StartsWith(root, StringComparison.Ordinal) && File.Exists(path);
    }

    private static ModKinds KindsOf(string folder, ModManifest manifest)
    {
        var kinds = ModKinds.None;
        if (Directory.Exists(Path.Combine(folder, DataFolder)))
        {
            kinds |= ModKinds.Data;
        }

        if (manifest.Assembly is not null || File.Exists(Path.Combine(folder, manifest.Id + ".dll")))
        {
            kinds |= ModKinds.Code;
        }

        if (manifest.Pck is not null || File.Exists(Path.Combine(folder, manifest.Id + ".pck")))
        {
            kinds |= ModKinds.Resources;
        }

        return kinds;
    }

    private static DiscoveredMod Failed(string id, string folder, ContentError error) =>
        new(id, folder, null, ModKinds.None, [error]);

    private static ContentError Error(string file, string key, string reason) => new(file, null, key, reason);
}
