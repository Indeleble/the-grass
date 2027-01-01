using System;
using System.Collections.Generic;
using System.Globalization;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>The lines of a baseline that may only shrink: a key, which can hold spaces, and a figure.</summary>
internal static class BaselineLines
{
    /// <summary>The figure of each key; malformed, repeated and unsorted lines are added to the failures.</summary>
    public static Dictionary<string, int> Read(string path, IEnumerable<string> lines, List<string> failures)
    {
        var recorded = new Dictionary<string, int>(StringComparer.Ordinal);
        var previous = string.Empty;

        foreach (var line in lines)
        {
            // The key holds spaces, so the figure is whatever follows the last one.
            var cut = line.LastIndexOf(' ');

            if (cut < 0 || !int.TryParse(line[(cut + 1)..], CultureInfo.InvariantCulture, out var figure)
                || !recorded.TryAdd(line[..cut], figure))
            {
                failures.Add($"{path}: \"{line}\" is malformed or repeated.");
                continue;
            }

            if (string.CompareOrdinal(line[..cut], previous) < 0)
            {
                failures.Add($"{path}: \"{line}\" is out of order: it goes before \"{previous}\".");
            }

            previous = line[..cut];
        }

        return recorded;
    }
}
