using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>
/// What the schema cannot write of the decay of a resource (rule 2 of resources): what it turns into takes any
/// amount, has a value for each of its discrete attributes, and no chain of decays comes back to where it started.
/// </summary>
internal static class DecayValidator
{
    private const string Decay = "decay";

    public static IEnumerable<ContentError> Validate(FileReport report, IReadOnlyList<JsonObject> resources)
    {
        // The id check has already said that an id is repeated; the first one stands for it.
        var indexes = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < resources.Count; index++)
        {
            indexes.TryAdd(Text(resources[index], "id"), index);
        }

        return TargetFaults(report, resources, indexes).Concat(Cycles(report, resources, indexes));
    }

    private static IEnumerable<ContentError> TargetFaults(
        FileReport report, IReadOnlyList<JsonObject> resources, Dictionary<string, int> indexes)
    {
        for (var index = 0; index < resources.Count; index++)
        {
            // The reference check has already said that a target does not exist.
            if (resources[index][Decay] is not JsonObject decay
                || !indexes.TryGetValue(Text(decay, "into"), out var target))
            {
                continue;
            }

            var id = Text(resources[index], "id");
            if (Text(resources[target], "unit") == "piece")
            {
                yield return report.At(
                    PointerOfTarget(index),
                    $"resource '{id}' decays into '{Text(decay, "into")}', which is counted in pieces");
            }

            if (ValuesFault(decay, resources[target]) is { } fault)
            {
                yield return report.At(
                    $"{PointerOf(index)}/into_attributes",
                    $"resource '{id}' decays into '{Text(decay, "into")}' {fault}");
            }
        }
    }

    /// <returns>Why the values do not fix the variant of the target; null if they do.</returns>
    private static string? ValuesFault(JsonObject decay, JsonObject target)
    {
        var allowed = target["attributes"]!.AsArray()
            .Select(attribute => attribute!.AsObject())
            .Where(attribute => attribute["values"] is JsonArray)
            .ToDictionary(
                attribute => Text(attribute, "id"),
                attribute => attribute["values"]!.AsArray().Select(value => value!.GetValue<string>()).ToList(),
                StringComparer.Ordinal);

        var given = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in decay["into_attributes"]!.AsArray().Select(entry => entry!.AsObject()))
        {
            var (id, value) = (Text(entry, "id"), Text(entry, "value"));
            if (!allowed.TryGetValue(id, out var values) || !values.Contains(value))
            {
                return $"with '{id}' as '{value}', which it does not take";
            }

            if (!given.Add(id))
            {
                return $"with '{id}' twice";
            }
        }

        var missing = allowed.Keys.Where(id => !given.Contains(id)).Order(StringComparer.Ordinal).ToList();
        return missing.Count == 0 ? null : $"without a value for '{string.Join("', '", missing)}'";
    }

    // Each resource turns into one at most, so following the chain from each, once, finds every cycle in linear time.
    private static IEnumerable<ContentError> Cycles(
        FileReport report, IReadOnlyList<JsonObject> resources, Dictionary<string, int> indexes)
    {
        var done = new HashSet<string>(StringComparer.Ordinal);
        foreach (var start in indexes.Keys.Order(StringComparer.Ordinal))
        {
            var chain = new List<string>();
            var placeInChain = new Dictionary<string, int>(StringComparer.Ordinal);
            string? current = start;
            while (current is not null && !done.Contains(current) && placeInChain.TryAdd(current, chain.Count))
            {
                chain.Add(current);
                current = resources[indexes[current]][Decay] is JsonObject decay
                    && indexes.ContainsKey(Text(decay, "into"))
                        ? Text(decay, "into")
                        : null;
            }

            if (current is not null && placeInChain.TryGetValue(current, out var from))
            {
                yield return CycleError(report, chain[from..], indexes);
            }

            done.UnionWith(chain);
        }
    }

    // Told from its first member in ordinal order, whatever the one it was reached by.
    private static ContentError CycleError(
        FileReport report, List<string> cycle, Dictionary<string, int> indexes)
    {
        var first = cycle.IndexOf(cycle.Min(StringComparer.Ordinal)!);
        List<string> ordered = [.. cycle[first..], .. cycle[..first], cycle[first]];
        return report.At(
            PointerOfTarget(indexes[ordered[0]]), $"decay forms a cycle: {string.Join(" -> ", ordered)}");
    }

    private static string PointerOf(int index) => $"/{ResourceCatalogBinding.Name}/{index}/{Decay}";

    private static string PointerOfTarget(int index) => $"{PointerOf(index)}/into";

    private static string Text(JsonObject values, string name) => values[name]!.GetValue<string>();
}
