using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Resources;

namespace TheGrass.Content;

/// <summary>How the catalogue of resources is loaded from data/: its tags, its attributes and its resources.</summary>
public static class ResourceCatalogBinding
{
    /// <summary>The name of the table of resources, the one the state of resources is saved under.</summary>
    public const string Name = "resources";

    public const string TagsName = "resource_tags";

    public const string AttributesName = "resource_attributes";

    /// <summary>The data file of the three tables, relative to the content folder.</summary>
    public const string DataPath = "resources/resources.jsonc";

    /// <summary>The closed list of forms in which an amount goes back to the world (rule 6).</summary>
    public const string ReturnFormsName = "return_forms";

    public const string ReturnFormsPath = "resources/return_forms.jsonc";

    public static TableBinding ReturnForms =>
        TableBinding.Of(ReturnFormsName, ReturnFormsPath, new SchemaMigrations(1), (_, _) => new ReturnForm());

    public static IReadOnlyList<TableBinding> Tables =>
    [
        TableBinding.Of(TagsName, DataPath, new SchemaMigrations(1), (_, _) => new ResourceTag()),
        TableBinding.Of(
            AttributesName,
            DataPath,
            new SchemaMigrations(1),
            (entry, _) => new ResourceAttributeKind { IsDiscrete = Text(entry.Value, "kind") == "discrete" }),
        TableBinding.Of(Name, DataPath, new SchemaMigrations(1), Resource),
    ];

    private static ResourceDefinition Resource(SourceEntry entry, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryMass($"{entry.EntryPointer}/mass_per_unit_kg", out var mass, out var error))
        {
            errors.Add(error);

            // Any mass will do, as the table is discarded. It cannot be a resource in kg: those weigh 1.
            mass = new Mass(1);
        }

        return ResourceDefinition.Create(entry.TextId, Text(entry.Value, "unit"), mass) with
        {
            Tags = [.. entry.Value["tags"]!.AsArray().Select(tag => tag!.GetValue<string>())],
            Attributes = [.. entry.Value["attributes"]!.AsArray().Select((attribute, index) =>
                Attribute(entry, attribute!.AsObject(), $"{entry.EntryPointer}/attributes/{index}", errors))],
        };
    }

    // The cross check has asked each attribute for the values or the range of its kind, not for both.
    private static ResourceAttributeDefinition Attribute(
        SourceEntry entry, JsonObject attribute, string pointer, ICollection<ContentError> errors)
    {
        var id = Text(attribute, "id");
        if (attribute["values"] is JsonArray values)
        {
            return new DiscreteAttributeDefinition(id, values.Select(value => value!.GetValue<string>()));
        }

        return new ContinuousAttributeDefinition(
            id, Real(entry, $"{pointer}/min", errors), Real(entry, $"{pointer}/max", errors));
    }

    private static double Real(SourceEntry entry, string pointer, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryReal(pointer, out var real, out var error))
        {
            errors.Add(error);
        }

        return real;
    }

    private static string Text(JsonObject values, string name) => values[name]!.GetValue<string>();
}
