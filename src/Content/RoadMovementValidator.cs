using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>The conditions between movement parameters that no schema can write (CA-20).</summary>
public sealed class RoadMovementValidator : ICrossValidator
{
    public string Id => "road_movement.conditions";

    public IReadOnlyList<string> Reads => [RoadMovementBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var movement = tables[RoadMovementBinding.Name];
        var root = movement.Document.Root!;
        var report = new FileReport(movement.File, movement.Document);
        return Thresholds(root, report).Concat(RepeatedSubstrates(root, report));
    }

    // A path is not erased as soon as it appears, and a cut passage does not open with no water to cross.
    private static IEnumerable<ContentError> Thresholds(JsonNode root, FileReport report)
    {
        var creation = Number(root["paths"]!, "path_creation_use");
        var erasure = Number(root["paths"]!, "path_erasure_use");
        if (erasure >= creation)
        {
            yield return report.At(
                "/paths/path_erasure_use",
                $"path_erasure_use = {Text(erasure)} must be below path_creation_use = {Text(creation)}");
        }

        var wadeable = Number(root["wading"]!, "max_wadeable_depth_m");
        var hysteresis = Number(root, "water_hysteresis_m");
        if (hysteresis >= wadeable)
        {
            yield return report.At(
                "/water_hysteresis_m",
                $"water_hysteresis_m = {Text(hysteresis)} must be below max_wadeable_depth_m = {Text(wadeable)}");
        }
    }

    // Two factors for one substrate would leave it to the order of the file. A substrate without one is
    // accepted: a data mod can add substrates but cannot change this file.
    private static IEnumerable<ContentError> RepeatedSubstrates(JsonNode root, FileReport report)
    {
        const string List = "substrate_surface_factors";
        return root[List]!.AsArray()
            .GroupBy(item => item!["substrate"]!.GetValue<string>(), StringComparer.Ordinal)
            .Where(group => group.Skip(1).Any())
            .Select(group => report.At($"/{List}", $"'{group.Key}' has more than one surface factor"));
    }

    private static decimal Number(JsonNode node, string key) => node[key]!.GetValue<decimal>();

    private static string Text(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
