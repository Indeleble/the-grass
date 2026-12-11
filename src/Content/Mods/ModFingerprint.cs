using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace TheGrass.Content.Mods;

/// <summary>
/// The fingerprint of the content of a mod: SHA-256 over (relative path, length, SHA-256 of the bytes) of every
/// file the game loads, in ordinal order of the paths (ADR-0021 D9).
/// </summary>
public static class ModFingerprint
{
    // [PREGUNTA: aplicada la recomendada — the private dependencies of the assembly are every .dll of the folder]
    private const string LibraryExtension = ".dll";

    /// <summary>Only for a mod with a sound manifest.</summary>
    public static byte[] Of(DiscoveredMod mod)
    {
        ArgumentNullException.ThrowIfNull(mod);
        var manifest = mod.Manifest
            ?? throw new ArgumentException($"Mod '{mod.Id}' has no manifest.", nameof(mod));
        using var all = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var (relative, path) in LoadedFiles(mod.Folder, manifest))
        {
            Append(all, relative, File.ReadAllBytes(path));
        }

        return all.GetHashAndReset();
    }

    private static IEnumerable<(string Relative, string Path)> LoadedFiles(string folder, ModManifest manifest)
    {
        var declared = new[] { manifest.Assembly, manifest.Pck ?? manifest.Id + ".pck" }
            .OfType<string>()
            .Select(relative => Path.GetFullPath(Path.Combine(folder, relative)))
            .ToHashSet(StringComparer.Ordinal);
        return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(path => (Relative: Path.GetRelativePath(folder, path).Replace('\\', '/'), Path: path))
            .Where(file => IsLoaded(file.Relative) || declared.Contains(Path.GetFullPath(file.Path)))
            .OrderBy(file => file.Relative, StringComparer.Ordinal);
    }

    private static bool IsLoaded(string relative)
    {
        if (relative.Split('/').Any(name => name.StartsWith('.')))
        {
            return false;
        }

        return relative == ModDiscovery.ManifestFile
            || relative.StartsWith(ModDiscovery.DataFolder + "/", StringComparison.Ordinal)
            || relative.EndsWith(LibraryExtension, StringComparison.Ordinal);
    }

    // Lengths go in front of what varies, so that two different lists never give the same bytes.
    private static void Append(IncrementalHash all, string relative, byte[] content)
    {
        var name = Encoding.UTF8.GetBytes(relative);
        all.AppendData(BitConverter.GetBytes(name.Length));
        all.AppendData(name);
        all.AppendData(BitConverter.GetBytes(content.LongLength));
        all.AppendData(SHA256.HashData(content));
    }
}
