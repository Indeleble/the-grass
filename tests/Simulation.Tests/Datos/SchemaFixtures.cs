namespace TheGrass.Simulation.Tests.Datos;

/// <summary>In-memory content files for the schema tests. The line numbers matter: tests assert them.</summary>
internal static class SchemaFixtures
{
    public const string File = "recursos.jsonc";

    public const string Schema = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "type": "object",
          "required": ["$schema", "version_esquema", "recursos"],
          "additionalProperties": false,
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            "recursos": { "type": "array", "items": { "$ref": "#/$defs/recurso" } }
          },
          "$defs": {
            "recurso": {
              "type": "object",
              "required": ["id", "unidad", "masa_g"],
              "additionalProperties": false,
              "properties": {
                "id": { "type": "string", "pattern": "^[a-z_]+$" },
                "unidad": { "enum": ["kg", "l"] },
                "masa_g": { "type": "integer", "minimum": 1, "maximum": 1000 },
                "potable": { "type": "boolean" },
                "etiquetas": { "type": "array", "items": { "type": "string" } }
              }
            }
          }
        }
        """;

    public const string Valid = """
        {
          "$schema": "recursos.schema.json",
          "version_esquema": 1,
          "recursos": [
            // limits of the range are valid
            { "id": "lena", "unidad": "kg", "masa_g": 1, "etiquetas": ["madera"] },
            { "id": "agua", "unidad": "l", "masa_g": 1000, "potable": true },
          ],
        }
        """;

    public const string TenErrors = """
        {
          "$schema": "recursos.schema.json",
          "version_esquema": 1,
          "recursos": [
            { "id": "lena", "unidad": "kg",
              "masa_g": "mucha" },
            { "id": "agua", "unidad": "galon",
              "masa_g": 0 },
            { "id": "piedra", "unidad": "kg",
              "masa_g": 1001 },
            { "id": "adobe",
              "masa_g": 5,
              "masa_k": 5 },
            { "id": "mijo", "unidad": "kg", "masa_g": 5,
              "potable": "si",
              "etiquetas": ["grano", 7] },
            { "unidad": "kg", "masa_g": 2.5 },
          ],
        }
        """;

    public static readonly string[] TenErrorsExpected =
    [
        "recursos.jsonc:6 [recursos.lena.masa_g] invalid type",
        "recursos.jsonc:7 [recursos.agua.unidad] value outside the allowed set",
        "recursos.jsonc:8 [recursos.agua.masa_g] value below the minimum",
        "recursos.jsonc:10 [recursos.piedra.masa_g] value above the maximum",
        "recursos.jsonc:11 [recursos.adobe.unidad] required key is missing",
        "recursos.jsonc:13 [recursos.adobe.masa_k] key not allowed",
        "recursos.jsonc:15 [recursos.mijo.potable] invalid type",
        "recursos.jsonc:16 [recursos.mijo.etiquetas.1] invalid type",
        // An entry without an ID is named by its position.
        "recursos.jsonc:17 [recursos.5.id] required key is missing",
        "recursos.jsonc:17 [recursos.5.masa_g] invalid type",
    ];
}
