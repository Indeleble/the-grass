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

    public IReadOnlyList<string> Reads => [RoadMovementBinding.Name, SubstrateBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var movement = tables[RoadMovementBinding.Name];
        var root = movement.Document.Root!;
        var report = new FileReport(movement.File, movement.Document);
        return Thresholds(root, report).Concat(Substrates(root, report, tables[SubstrateBinding.Name]));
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

    // Every substrate of the catalogue can be walked on: one factor each.
    private static IEnumerable<ContentError> Substrates(JsonNode root, FileReport report, ContentFile substrates)
    {
        const string List = "substrate_surface_factors";
        var written = root[List]!.AsArray().Select(item => item!["substrate"]!.GetValue<string>()).ToList();
        return substrates.Document.Root![SubstrateBinding.Name]!.AsArray()
            .Select(entry => entry![EntryListValidator.Id]!.GetValue<string>())
            .Select(id => (Id: id, Count: written.Count(substrate => substrate == id)))
            .Where(substrate => substrate.Count != 1)
            .Select(substrate => report.At(
                $"/{List}", $"'{substrate.Id}' needs exactly one surface factor, and has {substrate.Count}"));
    }

    private static decimal Number(JsonNode node, string key) => node[key]!.GetValue<decimal>();

    private static string Text(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
