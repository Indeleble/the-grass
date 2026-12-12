using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TheGrass.Content;

/// <summary>English texts for the modder, with the technical text of the validator in parentheses (ADR-0007).</summary>
internal static class ErrorMessages
{
    public const string RootIsNotAnObject =
        $"the file must be an object with '{SchemaValidator.SchemaReference}' and '{SchemaValidator.SchemaVersion}'";
    public const string SchemaReferenceAbsent = $"'{SchemaValidator.SchemaReference}' is missing";
    public const string SchemaReferenceInvalid = $"'{SchemaValidator.SchemaReference}' must be a non-empty text";
    public const string SchemaVersionAbsent = $"'{SchemaValidator.SchemaVersion}' is missing, an integer";
    public const string SchemaVersionInvalid = $"'{SchemaValidator.SchemaVersion}' must be an integer";
    public const string NumericFieldWithoutClass = "'x-class' ('natural' or 'world') is missing on a numeric field";
    public const string UnknownClass = "'x-class' must be 'natural' or 'world'";
    public const string WorldFieldWithoutSuffix = "'x-class' is 'world': the name must end in '_world'";
    public const string SuffixOnNaturalField = "the name ends in '_world' but 'x-class' is 'natural'";
    public const string SuffixBeforeUnit = "'_world' goes last, after the unit";
    public const string FlowOfWorldClass = "a flow ('x-flow') is in natural units: 'x-class' must be 'natural'";
    public const string TimeFieldWithoutMark =
        "'x-flow' is missing on a field that ends in a unit of time: true for a rate, false for a duration";
    public const string TimeFieldMarkedBothWays = "'x-flow' is set as both true and false: the field is a rate or a duration";
    public const string UnknownClock = "'x-clock' must be 'game_day'";
    public const string ClockOutsideTime = "'x-clock' only applies to a field that ends in a unit of time";
    public const string CitationMarkOutsideText = "'x-cites' only applies to a field of type 'string'";
    public static string InvalidPattern(string pattern) => $"invalid expression in 'patternProperties' ('{pattern}')";
    public static string MarkNotBoolean(string mark) => $"'{mark}' must be true or false";
    public static string InvalidExpression(string technicalText) => $"invalid expression in the schema ({technicalText})";
    public const string SchemaWithoutOwner = "the schema does not declare its owner system";
    public const string RepeatedName = "repeated key";
    public const string NumberTooLarge = "number too large";
    public const string NotANumber = "must be a number";
    public const string NotAMultipleOfUnit = "not a multiple of the minimum unit";
    public const string AmountOutOfRange = "value out of the accepted range";
    public const string NotAFactor = "must be a number or a fraction 'n/d' with 'd' other than 0";
    public const string MissingKey = "required key is missing";

    public static string NestedTooDeep(int maximum) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"nested too deeply: a file allows at most {maximum} objects or lists inside one another, counting its root and, in a table, the entry list");

    public static string NewerSchemaVersion(long read, int expected) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"'{SchemaValidator.SchemaVersion}' {read} is newer than the known one: expected {expected}");

    public static string NoMigration(long read, int expected) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"there is no migration from '{SchemaValidator.SchemaVersion}' {read}: expected {expected}");

    /// <param name="read">The version of the file.</param>
    /// <param name="failingStep">The version the failing step starts from, or null if no step was running.</param>
    /// <param name="exception">What was thrown.</param>
    public static string MigrationFailed(long read, long? failingStep, Exception exception)
    {
        var step = failingStep is { } from
            ? string.Create(CultureInfo.InvariantCulture, $" at step {from}->{from + 1}")
            : string.Empty;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"the migration from '{SchemaValidator.SchemaVersion}' {read} failed{step} ({exception.GetType().Name}: {exception.Message.ReplaceLineEndings(" ")})");
    }

    /// <summary>The key and line of such an error are those of the migrated tree, which the file does not show.</summary>
    public static string InMigratedFile(string reason, long read) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{reason}; the file was migrated from '{SchemaValidator.SchemaVersion}' {read}");

    public static string BrokenReference(string reference) => $"cannot follow '$ref' inside the schema ({reference})";

    public static string ReferenceLoop(string reference) =>
        $"'$ref' that leads back to itself without passing through any data inside the schema ({reference})";

    /// <param name="firstFile">The file that already has the parameter.</param>
    /// <param name="firstLine">Its line there, which is that of the migrated tree if it was migrated.</param>
    /// <param name="firstMigratedFrom">The version that file was migrated from; null if it was not.</param>
    public static string RepeatedParameter(string firstFile, int firstLine, long? firstMigratedFrom)
    {
        var migration = firstMigratedFrom is { } read
            ? string.Create(CultureInfo.InvariantCulture, $", which was migrated from '{SchemaValidator.SchemaVersion}' {read}")
            : string.Empty;
        return string.Create(
            CultureInfo.InvariantCulture, $"repeated parameter: already in {firstFile}:{firstLine}{migration}");
    }

    public static string UnknownCitation(string key) => $"the cited key '{key}' does not exist";

    public static string IdAlreadyExists(string operation, string layer) =>
        $"'{operation}' in layer '{layer}': the ID already exists";

    public static string IdAbsent(string operation, string layer) =>
        $"'{operation}' in layer '{layer}': the ID does not exist";

    public static string ChangeWithoutId(string operation, string layer, int position) =>
        string.Create(CultureInfo.InvariantCulture, $"'{operation}' in layer '{layer}', change {position}: {EntryWithoutId}");

    public const string FileAbsent = "the file is missing";
    public const string NotUtf8 = "the file is not in UTF-8";
    public const string UnclaimedFile = "no loader reads this file";
    public const string EntryListAbsent = "the table's entry list is missing";
    public const string EntryWithoutId = "the entry needs a non-empty text 'id'";
    public const string RepeatedId = "repeated ID";

    public static string NotASchema(string technicalText) => $"the file is not a valid JSON Schema ({technicalText})";

    public static string TableRejected(string technicalText) => $"the table cannot be built ({technicalText})";

    /// <summary>For a name given as a table that is none: it may be that of a file of parameters.</summary>
    public static string NoSuchTable(string name, IReadOnlySet<string> parameterFiles) => parameterFiles.Contains(name)
        ? $"'{name}' is a parameter file, not a table"
        : $"the table '{name}' does not exist";

    public static string UnusableTableSchema(string table, string detail) =>
        $"the schema of table '{table}' cannot be used: {detail}";

    public static string ListRuleUnderCondition(string keyword) =>
        $"the list rule under '{keyword}' at the root does not apply to layers: write it in 'properties' or under 'allOf'";

    public static string SchemaWithoutEntries(string table) =>
        $"it must describe the list entries in 'properties.{table}.items'";

    public static string ReferenceToPresentation(string table) =>
        $"'{table}' is a presentation table, which simulation data cannot cite";

    public const string ReferenceMarkNotATable = "'x-ref' must be the name of a table";
    public const string ReferenceMarkOutsideText = "'x-ref' only applies to a field of type 'string'";

    public static string UnknownReference(string id, IReadOnlyList<string> tables)
    {
        var targets = tables.Count == 1
            ? $"the table '{tables[0]}'"
            : $"the tables {string.Join(", ", tables.Select(table => $"'{table}'"))}";
        return $"the ID '{id}' does not exist in {targets}";
    }

    public static string RepeatedValidator(string validator) => $"there are two validators with the ID '{validator}'";

    public static string ValidatorReadsUnknownTable(string validator, string table) =>
        $"the validator '{validator}' reads the table '{table}', which does not exist";

    public static string ValidatorAfterUnknownOne(string validator, string other) =>
        $"the validator '{validator}' goes after '{other}', which does not exist";

    /// <param name="cycle">Each validator goes after the next one; the last repeats the first.</param>
    public static string ValidatorCycle(IEnumerable<string> cycle) =>
        $"cycle between validators: {string.Join(" -> ", cycle.Select(validator => $"'{validator}'"))}";

    public static string ForKeyword(string keyword, string technicalText)
    {
        var reason = keyword switch
        {
            "required" => MissingKey,
            "type" => "invalid type",
            "enum" => "value outside the allowed set",
            "minimum" => "value below the minimum",
            "maximum" => "value above the maximum",
            "additionalProperties" => "key not allowed",
            _ => $"does not meet the rule '{keyword}' of the schema",
        };
        return $"{reason} ({technicalText})";
    }

    /// <summary>For failures the validator does not explain, such as "not".</summary>
    public static string Unexplained(string schemaPath) => $"does not meet the schema ({schemaPath})";
}
