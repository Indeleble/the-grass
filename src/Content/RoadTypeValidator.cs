using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>The conditions between a road type and the limits of the network that no schema can write (CA-20).</summary>
public sealed class RoadTypeValidator : ICrossValidator
{
    public string Id => "road_types.conditions";

    public IReadOnlyList<string> Reads => [RoadTypeBinding.Name, RoadLimitsBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var types = tables[RoadTypeBinding.Name];
        var walkable = Number(tables[RoadLimitsBinding.Name].Document.Root!, "max_walkable_slope_deg");
        var report = new FileReport(types.File, types.Document);
        var list = types.Document.Root![RoadTypeBinding.Name]!.AsArray();
        string? footbridge = null;
        for (var i = 0; i < list.Count; i++)
        {
            var id = list[i]![EntryListValidator.Id]!.GetValue<string>();
            var entry = $"/{RoadTypeBinding.Name}/{i}";
            foreach (var (key, statement) in Faults(list[i]!, walkable))
            {
                yield return report.At(
                    JsonPointerText.Child(entry, key), $"'{id}': {key} = {Text(Number(list[i]!, key))} {statement}");
            }

            if (!RoadTypeBinding.IsMarkedAsFootbridge(list[i]!))
            {
                continue;
            }

            if (footbridge is not null)
            {
                yield return report.At(
                    JsonPointerText.Child(entry, "footbridge"),
                    $"'{id}': footbridge is already marked on '{footbridge}'; at most one road type may be");
            }

            footbridge ??= id;
        }
    }

    private static IEnumerable<(string Key, string Statement)> Faults(JsonNode type, decimal walkableSlopeDeg)
    {
        var halfWidth = Number(type, "max_width_m") / 2;
        if (Number(type, "min_curve_radius_m") <= halfWidth)
        {
            yield return ("min_curve_radius_m", $"must be above max_width_m / 2 = {Text(halfWidth)}");
        }

        if (Number(type, "max_slope_deg") > walkableSlopeDeg)
        {
            yield return ("max_slope_deg", $"must be at most max_walkable_slope_deg = {Text(walkableSlopeDeg)}");
        }

        var maxWidth = Number(type, "max_width_m");
        if (Number(type, "min_width_m") > maxWidth)
        {
            yield return ("min_width_m", $"must be at most max_width_m = {Text(maxWidth)}");
        }
    }

    private static decimal Number(JsonNode node, string key) => node[key]!.GetValue<decimal>();

    private static string Text(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
