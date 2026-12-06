using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TheGrass.Content;

/// <summary>Spanish texts for the modder, with the technical text of the validator in parentheses (ADR-0007).</summary>
internal static class ErrorMessages
{
    public const string RootIsNotAnObject =
        $"el archivo debe ser un objeto con «{SchemaValidator.SchemaReference}» y «{SchemaValidator.SchemaVersion}»";
    public const string SchemaReferenceAbsent = $"falta «{SchemaValidator.SchemaReference}»";
    public const string SchemaReferenceInvalid = $"«{SchemaValidator.SchemaReference}» debe ser un texto no vacío";
    public const string SchemaVersionAbsent = $"falta «{SchemaValidator.SchemaVersion}», un número entero";
    public const string SchemaVersionInvalid = $"«{SchemaValidator.SchemaVersion}» debe ser un número entero";
    public const string NumericFieldWithoutClass = "falta «x-clase» («natural» o «mundo») en un campo numérico";
    public const string UnknownClass = "«x-clase» debe ser «natural» o «mundo»";
    public const string WorldFieldWithoutSuffix = "«x-clase» es «mundo»: el nombre debe acabar en «_mundo»";
    public const string SuffixOnNaturalField = "el nombre acaba en «_mundo» pero «x-clase» es «natural»";
    public const string SuffixBeforeUnit = "«_mundo» va al final, tras la unidad";
    public const string FlowOfWorldClass = "un flujo («x-flujo») va en unidades naturales: «x-clase» debe ser «natural»";
    public const string TimeFieldWithoutMark =
        "falta «x-flujo» en un campo que acaba en una unidad de tiempo: true si es una tasa, false si es una duración";
    public const string TimeFieldMarkedBothWays = "«x-flujo» está como true y como false: el campo es una tasa o una duración";
    public const string CitationMarkOutsideText = "«x-cita» solo vale en un campo de tipo «string»";
    public static string InvalidPattern(string pattern) => $"expresión no válida en «patternProperties» («{pattern}»)";
    public static string MarkNotBoolean(string mark) => $"«{mark}» debe ser true o false";
    public static string InvalidExpression(string technicalText) => $"expresión no válida en el esquema ({technicalText})";
    public const string SchemaWithoutOwner = "el esquema no declara su sistema dueño";
    public const string RepeatedName = "clave repetida";
    public const string NumberTooLarge = "número demasiado grande";
    public const string NotANumber = "debe ser un número";
    public const string NotAMultipleOfUnit = "no es múltiplo de la unidad mínima";
    public const string AmountOutOfRange = "valor fuera del rango admitido";
    public const string NotAFactor = "debe ser un número o una fracción «n/d» con «d» distinto de 0";
    public const string MissingKey = "falta la clave obligatoria";

    public static string NestedTooDeep(int maximum) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"anidado demasiado: un archivo admite como mucho {maximum} objetos o listas uno dentro de otro, contando su raíz y, en una tabla, la lista de entradas");

    public static string NewerSchemaVersion(long read, int expected) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"«{SchemaValidator.SchemaVersion}» {read} es posterior a la conocida: se espera la {expected}");

    public static string NoMigration(long read, int expected) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"no hay migración desde «{SchemaValidator.SchemaVersion}» {read}: se espera la {expected}");

    /// <param name="read">The version of the file.</param>
    /// <param name="failingStep">The version the failing step starts from, or null if no step was running.</param>
    /// <param name="exception">What was thrown.</param>
    public static string MigrationFailed(long read, long? failingStep, Exception exception)
    {
        var step = failingStep is { } from
            ? string.Create(CultureInfo.InvariantCulture, $" en el paso {from}→{from + 1}")
            : string.Empty;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"la migración desde «{SchemaValidator.SchemaVersion}» {read} ha fallado{step} ({exception.GetType().Name}: {exception.Message.ReplaceLineEndings(" ")})");
    }

    /// <summary>The key and line of such an error are those of the migrated tree, which the file does not show.</summary>
    public static string InMigratedFile(string reason, long read) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{reason}; el archivo se migró desde «{SchemaValidator.SchemaVersion}» {read}");

    public static string BrokenReference(string reference) => $"no se puede seguir «$ref» dentro del esquema ({reference})";

    public static string ReferenceLoop(string reference) =>
        $"«$ref» que vuelve a sí mismo sin pasar por ningún dato dentro del esquema ({reference})";

    /// <param name="firstFile">The file that already has the parameter.</param>
    /// <param name="firstLine">Its line there, which is that of the migrated tree if it was migrated.</param>
    /// <param name="firstMigratedFrom">The version that file was migrated from; null if it was not.</param>
    public static string RepeatedParameter(string firstFile, int firstLine, long? firstMigratedFrom)
    {
        var migration = firstMigratedFrom is { } read
            ? string.Create(CultureInfo.InvariantCulture, $", que se migró desde «{SchemaValidator.SchemaVersion}» {read}")
            : string.Empty;
        return string.Create(
            CultureInfo.InvariantCulture, $"parámetro repetido: ya está en {firstFile}:{firstLine}{migration}");
    }

    public static string UnknownCitation(string key) => $"la clave citada «{key}» no existe";

    public static string IdAlreadyExists(string operation, string layer) =>
        $"«{operation}» en la capa «{layer}»: el ID ya existe";

    public static string IdAbsent(string operation, string layer) =>
        $"«{operation}» en la capa «{layer}»: el ID no existe";

    public static string ChangeWithoutId(string operation, string layer, int position) =>
        string.Create(CultureInfo.InvariantCulture, $"«{operation}» en la capa «{layer}», cambio {position}: {EntryWithoutId}");

    public const string FileAbsent = "falta el archivo";
    public const string NotUtf8 = "el archivo no está en UTF-8";
    public const string UnclaimedFile = "ningún cargador lee este archivo";
    public const string EntryListAbsent = "falta la lista de entradas de la tabla";
    public const string EntryWithoutId = "la entrada necesita un «id» de texto no vacío";
    public const string RepeatedId = "ID repetido";

    public static string NotASchema(string technicalText) => $"el archivo no es un JSON Schema válido ({technicalText})";

    public static string TableRejected(string technicalText) => $"la tabla no se puede construir ({technicalText})";

    /// <summary>For a name given as a table that is none: it may be that of a file of parameters.</summary>
    public static string NoSuchTable(string name, IReadOnlySet<string> parameterFiles) => parameterFiles.Contains(name)
        ? $"«{name}» es un archivo de parámetros, no una tabla"
        : $"la tabla «{name}» no existe";

    public static string UnusableTableSchema(string table, string detail) =>
        $"el esquema de la tabla «{table}» no se puede usar: {detail}";

    public static string ListRuleUnderCondition(string keyword) =>
        $"la regla de la lista bajo «{keyword}» en la raíz no se aplica a las capas: escríbela en «properties» o bajo «allOf»";

    public static string SchemaWithoutEntries(string table) =>
        $"debe describir las entradas de la lista en «properties.{table}.items»";

    public const string ReferenceMarkNotATable = "«x-ref» debe ser el nombre de una tabla";
    public const string ReferenceMarkOutsideText = "«x-ref» solo vale en un campo de tipo «string»";

    public static string UnknownReference(string id, IReadOnlyList<string> tables)
    {
        var targets = tables.Count == 1
            ? $"la tabla «{tables[0]}»"
            : $"las tablas {string.Join(", ", tables.Select(table => $"«{table}»"))}";
        return $"el ID «{id}» no existe en {targets}";
    }

    public static string RepeatedValidator(string validator) => $"hay dos validadores con el ID «{validator}»";

    public static string ValidatorReadsUnknownTable(string validator, string table) =>
        $"el validador «{validator}» lee la tabla «{table}», que no existe";

    public static string ValidatorAfterUnknownOne(string validator, string other) =>
        $"el validador «{validator}» va después de «{other}», que no existe";

    /// <param name="cycle">Each validator goes after the next one; the last repeats the first.</param>
    public static string ValidatorCycle(IEnumerable<string> cycle) =>
        $"ciclo entre validadores: {string.Join(" → ", cycle.Select(validator => $"«{validator}»"))}";

    public static string ForKeyword(string keyword, string technicalText)
    {
        var reason = keyword switch
        {
            "required" => MissingKey,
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
