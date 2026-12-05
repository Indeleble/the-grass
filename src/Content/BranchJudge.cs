using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;

namespace TheGrass.Content;

/// <summary>Asks the validation library whether one subschema of a file holds for a value.</summary>
internal sealed class BranchJudge(ContentFile file)
{
    private readonly EvaluationOptions _options = new();
    private readonly Dictionary<string, JsonSchema> _probes = new(StringComparer.Ordinal);
    private JsonSchema? _whole;

    /// <returns>Null if the library cannot tell, as with a "$ref" that leads nowhere.</returns>
    public bool? Holds(Subschema subschema, JsonNode? value)
    {
        try
        {
            return ProbeOf(subschema).Evaluate(value, _options).IsValid;
        }
        catch (Exception exception) when (exception is JsonException or JsonSchemaException or ArgumentException)
        {
            // The schema is at fault, and the checks of the schemas report it.
            return null;
        }
    }

    // Through a "$ref" from outside, so that the references inside the subschema still resolve.
    private JsonSchema ProbeOf(Subschema subschema)
    {
        if (!_probes.TryGetValue(subschema.Pointer, out var probe))
        {
            var reference = new JsonObject { ["$ref"] = $"{Whole().BaseUri.AbsoluteUri}#{Fragment(subschema.Pointer)}" };
            probe = JsonSchema.FromText(reference.ToJsonString());
            _probes.Add(subschema.Pointer, probe);
        }

        return probe;
    }

    private JsonSchema Whole()
    {
        if (_whole is null)
        {
            _whole = JsonSchema.FromText(file.Document.Root!.ToJsonString());
            _options.SchemaRegistry.Register(_whole);
        }

        return _whole;
    }

    private static string Fragment(string pointer) =>
        string.Concat(pointer.Split('/').Skip(1).Select(segment => "/" + Uri.EscapeDataString(segment)));
}
