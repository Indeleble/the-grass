using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>What the schema of the catalogue of resources cannot write (rules 2 and 4 of resources).</summary>
public sealed class ResourceCrossValidator : ICrossValidator
{
    private const string SoilSubstrates = "soil_substrates";

    public string Id => "resources.catalogue";

    public IReadOnlyList<string> Reads =>
        [ResourceCatalogBinding.Name, ResourceCatalogBinding.AttributesName, SubstrateBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var catalogue = tables[ResourceCatalogBinding.Name];
        var report = new FileReport(catalogue.File, catalogue.Document);
        var declared = EntriesOf(tables[ResourceCatalogBinding.AttributesName], ResourceCatalogBinding.AttributesName)
            .ToDictionary(entry => Text(entry, "id"), StringComparer.Ordinal);
        var soils = EntriesOf(tables[SubstrateBinding.Name], SubstrateBinding.Name)
            .Where(substrate => Text(substrate, "type") == "soil")
            .Select(substrate => Text(substrate, "id"))
            .ToHashSet(StringComparer.Ordinal);

        var resources = EntriesOf(catalogue, ResourceCatalogBinding.Name).ToList();

        return resources
            .SelectMany((resource, index) =>
            {
                var pointer = $"/{ResourceCatalogBinding.Name}/{index}";
                return Mass(report, resource, pointer).Concat(Attributes(report, resource, pointer, declared, soils));
            })
            .Concat(DecayValidator.Validate(report, resources));
    }

    // A kilogram weighs a kilogram: a universal constant, not balance.
    private static IEnumerable<ContentError> Mass(FileReport report, JsonObject resource, string pointer)
    {
        if (Text(resource, "unit") == "kg" && resource["mass_per_unit_kg"]!.GetValue<decimal>() != 1)
        {
            yield return report.At(
                $"{pointer}/mass_per_unit_kg",
                $"resource '{Text(resource, "id")}' is measured in kg: its mass per unit must be 1");
        }
    }

    private static IEnumerable<ContentError> Attributes(
        FileReport report,
        JsonObject resource,
        string pointer,
        Dictionary<string, JsonObject> declared,
        HashSet<string> soils)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var attributes = resource["attributes"]!.AsArray();
        for (var index = 0; index < attributes.Count; index++)
        {
            var attribute = attributes[index]!.AsObject();
            var id = Text(attribute, "id");

            // The reference check has already said that an attribute is not declared.
            if (!declared.TryGetValue(id, out var declaration))
            {
                continue;
            }

            var fault = seen.Add(id) ? Fault(attribute, declaration, soils) : "is declared twice";
            if (fault is not null)
            {
                yield return report.At(
                    $"{pointer}/attributes/{index}", $"attribute '{id}' of '{Text(resource, "id")}' {fault}");
            }
        }
    }

    /// <returns>Why the attribute does not agree with its declaration; null if it does.</returns>
    private static string? Fault(JsonObject attribute, JsonObject declaration, HashSet<string> soils) =>
        Text(declaration, "kind") == "discrete"
            ? DiscreteFault(attribute, declaration, soils)
            : ContinuousFault(attribute);

    private static string? ContinuousFault(JsonObject attribute)
    {
        if (attribute.ContainsKey("values") || !attribute.ContainsKey("min") || !attribute.ContainsKey("max"))
        {
            return "is continuous: it takes 'min' and 'max', and no values";
        }

        return attribute["min"]!.GetValue<decimal>() > attribute["max"]!.GetValue<decimal>()
            ? "has 'min' above 'max'"
            : null;
    }

    private static string? DiscreteFault(JsonObject attribute, JsonObject declaration, HashSet<string> soils)
    {
        if (!attribute.ContainsKey("values") || attribute.ContainsKey("min") || attribute.ContainsKey("max"))
        {
            return "is discrete: it takes 'values', and no range";
        }

        if (declaration["values_from"]?.GetValue<string>() != SoilSubstrates)
        {
            return null;
        }

        var unknown = attribute["values"]!.AsArray()
            .Select(value => value!.GetValue<string>())
            .Where(value => !soils.Contains(value))
            .ToList();
        return unknown.Count == 0 ? null : $"names '{string.Join("', '", unknown)}', no soil of the substrates";
    }

    private static IEnumerable<JsonObject> EntriesOf(ContentFile file, string table) =>
        file.Document.Root![table]!.AsArray().Select(entry => entry!.AsObject());

    private static string Text(JsonObject values, string name) => values[name]!.GetValue<string>();
}
