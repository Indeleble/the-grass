namespace TheGrass.Content;

/// <summary>Spanish texts for the modder, with the technical text of the validator in parentheses (ADR-0007).</summary>
internal static class ErrorMessages
{
    public const string RootIsNotAnObject = "el archivo debe ser un objeto con «$schema» y «version_esquema»";
    public const string SchemaReferenceAbsent = "falta «$schema»";
    public const string SchemaReferenceInvalid = "«$schema» debe ser un texto no vacío";
    public const string SchemaVersionAbsent = "falta «version_esquema», un número entero";
    public const string SchemaVersionInvalid = "«version_esquema» debe ser un número entero";

    public static string ForKeyword(string keyword, string technicalText)
    {
        var reason = keyword switch
        {
            "required" => "falta la clave obligatoria",
            "type" => "tipo no válido",
            "enum" => "valor fuera del conjunto permitido",
            "minimum" => "valor menor que el mínimo",
            "maximum" => "valor mayor que el máximo",
            "additionalProperties" => "clave no permitida",
            _ => $"no cumple la regla «{keyword}» del esquema",
        };
        return $"{reason} ({technicalText})";
    }

    /// <summary>For failures the validator does not explain, such as "not".</summary>
    public static string Unexplained(string schemaPath) => $"no cumple el esquema ({schemaPath})";
}
