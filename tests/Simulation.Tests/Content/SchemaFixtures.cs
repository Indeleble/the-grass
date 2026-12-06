namespace TheGrass.Simulation.Tests.Content;

/// <summary>In-memory content files for the schema tests. The line numbers matter: tests assert them.</summary>
internal static class SchemaFixtures
{
    public const string File = "resources.jsonc";

    public const string Schema = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "type": "object",
          "required": ["$schema", "schema_version", "resources"],
          "additionalProperties": false,
          "properties": {
            "$schema": { "type": "string" },
            "schema_version": { "type": "integer" },
            "resources": { "type": "array", "items": { "$ref": "#/$defs/resource" } }
          },
          "$defs": {
            "resource": {
              "type": "object",
              "required": ["id", "unit", "mass_g"],
              "additionalProperties": false,
              "properties": {
                "id": { "type": "string", "pattern": "^[a-z_]+$" },
                "unit": { "enum": ["kg", "l"] },
                "mass_g": { "type": "integer", "minimum": 1, "maximum": 1000 },
                "potable": { "type": "boolean" },
                "tags": { "type": "array", "items": { "type": "string" } }
              }
            }
          }
        }
        """;

    public const string Valid = """
        {
          "$schema": "resources.schema.json",
          "schema_version": 1,
          "resources": [
            // limits of the range are valid
            { "id": "firewood", "unit": "kg", "mass_g": 1, "tags": ["wood"] },
            { "id": "water", "unit": "l", "mass_g": 1000, "potable": true },
          ],
        }
        """;

    public const string TenErrors = """
        {
          "$schema": "resources.schema.json",
          "schema_version": 1,
          "resources": [
            { "id": "firewood", "unit": "kg",
              "mass_g": "much" },
            { "id": "water", "unit": "gallon",
              "mass_g": 0 },
            { "id": "stone", "unit": "kg",
              "mass_g": 1001 },
            { "id": "adobe",
              "mass_g": 5,
              "mass_k": 5 },
            { "id": "millet", "unit": "kg", "mass_g": 5,
              "potable": "si",
              "tags": ["grain", 7] },
            { "unit": "kg", "mass_g": 2.5 },
          ],
        }
        """;

    public static readonly string[] TenErrorsExpected =
    [
        "resources.jsonc:6 [resources.firewood.mass_g] invalid type",
        "resources.jsonc:7 [resources.water.unit] value outside the allowed set",
        "resources.jsonc:8 [resources.water.mass_g] value below the minimum",
        "resources.jsonc:10 [resources.stone.mass_g] value above the maximum",
        "resources.jsonc:11 [resources.adobe.unit] required key is missing",
        "resources.jsonc:13 [resources.adobe.mass_k] key not allowed",
        "resources.jsonc:15 [resources.millet.potable] invalid type",
        "resources.jsonc:16 [resources.millet.tags.1] invalid type",
        // An entry without an ID is named by its position.
        "resources.jsonc:17 [resources.5.id] required key is missing",
        "resources.jsonc:17 [resources.5.mass_g] invalid type",
    ];
}
