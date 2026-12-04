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
        "recursos.jsonc:6 [recursos.lena.masa_g] tipo no válido",
        "recursos.jsonc:7 [recursos.agua.unidad] valor fuera del conjunto permitido",
        "recursos.jsonc:8 [recursos.agua.masa_g] valor menor que el mínimo",
        "recursos.jsonc:10 [recursos.piedra.masa_g] valor mayor que el máximo",
        "recursos.jsonc:11 [recursos.adobe.unidad] falta la clave obligatoria",
        "recursos.jsonc:13 [recursos.adobe.masa_k] clave no permitida",
        "recursos.jsonc:15 [recursos.mijo.potable] tipo no válido",
        "recursos.jsonc:16 [recursos.mijo.etiquetas.1] tipo no válido",
        // An entry without an ID is named by its position.
        "recursos.jsonc:17 [recursos.5.id] falta la clave obligatoria",
        "recursos.jsonc:17 [recursos.5.masa_g] tipo no válido",
    ];
}
