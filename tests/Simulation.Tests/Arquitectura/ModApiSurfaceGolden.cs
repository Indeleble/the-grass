using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Arquitectura;

/// <summary>The reviewed copy of the surface of ModApi, headed by the version it belongs to (ADR-0021 D6).</summary>
internal static class ModApiSurfaceGolden
{
    private const string FileName = "modapi-superficie.txt";
    private const string VersionPrefix = "# version ";

    /// <summary>
    /// Fails unless the golden file records the given version and its lines equal the surface line by line,
    /// listing what was removed (-) and added (+).
    /// </summary>
    public static void AssertMatches(IReadOnlyList<string> goldenFile, IReadOnlyList<string> actual, string version)
    {
        var recorded = RecordedVersion(goldenFile);
        var golden = goldenFile.Skip(1).ToList();
        var differences = golden.Except(actual).Select(line => "- " + line)
            .Concat(actual.Except(golden).Select(line => "+ " + line))
            .ToList();

        if (differences.Count > 0)
        {
            var advice = recorded == version
                ? $"The public surface changed but ModApiInfo.Version is still {version}. Raise it and update"
                    + " the golden list and its version line (ADR-0021 D6):"
                : $"The public surface changed. Update the golden list and its version line to {version} (ADR-0021 D6):";
            Assert.Fail(advice + "\n" + string.Join('\n', differences));
        }

        Assert.True(
            recorded == version,
            $"The golden list records version {recorded} but ModApiInfo.Version is {version}."
            + " Update its version line (ADR-0021 D6).");
        Assert.Equal(golden, actual);
    }

    /// <summary>Path of the golden list in the source tree that contains the given directory.</summary>
    public static string Find(string startDirectory)
    {
        // The golden list is read from the source tree, so that the reviewed file is the one compared. It is
        // searched upwards from the build output: caller file paths are rewritten by deterministic builds.
        var found = SelfAndAncestors(new DirectoryInfo(startDirectory))
            .Select(root => Path.Combine(root.FullName, "tests", "Simulation.Tests", "Arquitectura", FileName))
            .FirstOrDefault(File.Exists);

        Assert.True(found is not null, $"No {FileName} in the source tree above {startDirectory}");
        return found;
    }

    private static IEnumerable<DirectoryInfo> SelfAndAncestors(DirectoryInfo directory)
    {
        for (var current = directory; current is not null; current = current.Parent)
        {
            yield return current;
        }
    }

    private static string RecordedVersion(IReadOnlyList<string> goldenFile)
    {
        Assert.True(
            goldenFile.Count > 0 && goldenFile[0].StartsWith(VersionPrefix, StringComparison.Ordinal),
            $"The golden list must start with the line \"{VersionPrefix}<ModApiInfo.Version>\" (ADR-0021 D6).");

        return goldenFile[0][VersionPrefix.Length..];
    }
}
