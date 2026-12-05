using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace TheGrass.Content;

/// <summary>A table to validate: its data file and the text of the schema that describes it.</summary>
/// <param name="Table">The name of the table and of the list that holds its entries in the data file.</param>
/// <param name="Data">
/// The data file; null if it could not be read. Its table still exists, but nothing that reads it runs.
/// </param>
/// <param name="SchemaFile">The name of the schema file, for its errors.</param>
/// <param name="SchemaText">The JSON Schema.</param>
public sealed record TableSource(string Table, ContentFile? Data, string SchemaFile, string SchemaText);

/// <summary>
/// The three validation steps of ADR-0007: schema, references between tables and cross checks. The first one
/// also asks every table for its entry list and ids, which the other two rely on.
/// </summary>
public static class ValidationPipeline
{
    /// <returns>
    /// Every error found: those of schema, then those of references, each by table name, then those of the
    /// cross checks in the order they run. A step that reads a table with errors is left out; the rest run.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The validators cannot be ordered: a repeated id, an unknown table or validator, or a cycle.
    /// </exception>
    public static IReadOnlyList<ContentError> Validate(
        IReadOnlyList<TableSource> tables, IReadOnlyList<ICrossValidator> validators)
    {
        ArgumentNullException.ThrowIfNull(tables);
        ArgumentNullException.ThrowIfNull(validators);

        // Sorted, so that nothing depends on the order the tables arrive in.
        var byName = tables.ToImmutableSortedDictionary(table => table.Table, table => table, StringComparer.Ordinal);
        var names = byName.Keys.ToHashSet(StringComparer.Ordinal);

        // Before any step: validators that cannot run stop the start, whatever the data holds.
        var ordered = ValidatorOrder.Of(validators, names);
        var schemas = byName.Values.Select(table => CheckSchema(table, names)).ToList();
        var references = CheckReferences(
            [.. schemas.Where(check => check.Errors.Count == 0 && check.Source.Data is not null)]);
        var fit = references.Where(check => check.Errors.Count == 0)
            .ToDictionary(check => check.Source.Table, check => check.Source.Data!, StringComparer.Ordinal);

        return
        [
            .. schemas.SelectMany(check => check.Errors),
            .. references.SelectMany(check => check.Errors),
            .. CrossCheck(ordered, fit),
        ];
    }

    private static TableCheck CheckSchema(TableSource table, IReadOnlySet<string> names)
    {
        if (!JsoncReader.TryRead(table.SchemaFile, table.SchemaText, out var document, out var unreadable))
        {
            return new TableCheck(table, null, [unreadable]);
        }

        var validator = new SchemaValidator(table.SchemaText, table.SchemaFile);
        if (validator.UnusableSchema is { } unusable)
        {
            // Nothing in it can be read, and its fault does not depend on the data file.
            return new TableCheck(table, null, [unusable]);
        }

        var schema = new SchemaTree(new ContentFile(table.SchemaFile, document));
        return new TableCheck(table, schema,
        [
            .. ReferenceValidator.MarkErrors(schema, names),
            .. table.Data is { } data ? DataErrors(table.Table, validator, data) : [],
        ]);
    }

    // The entry list is asked for only of a file its schema accepts, so that nothing is reported twice.
    private static IReadOnlyList<ContentError> DataErrors(string table, SchemaValidator validator, ContentFile data)
    {
        var errors = validator.Validate(data.File, data.Document);
        return errors.Count > 0 ? errors : [.. EntryListValidator.Check(table, data)];
    }

    /// <param name="wellFormed">The tables without errors of schema: the only ones that can be read.</param>
    private static List<TableCheck> CheckReferences(IReadOnlyList<TableCheck> wellFormed)
    {
        var ids = wellFormed.ToDictionary(
            check => check.Source.Table,
            check => ReferenceValidator.IdsOf(check.Source.Table, check.Source.Data!),
            StringComparer.Ordinal);
        return
        [
            .. wellFormed.Select(check => check with
            {
                Errors = [.. ReferenceValidator.Check(check.Schema!, check.Source.Data!, ids)],
            }),
        ];
    }

    /// <param name="ordered">The validators in the order they run.</param>
    /// <param name="fit">The data of the tables without errors, by name.</param>
    private static IEnumerable<ContentError> CrossCheck(
        IEnumerable<ICrossValidator> ordered, Dictionary<string, ContentFile> fit) =>
        ordered
            .Where(validator => validator.Reads.All(fit.ContainsKey))
            .SelectMany(validator => validator.Validate(
                validator.Reads.ToImmutableSortedDictionary(name => name, name => fit[name], StringComparer.Ordinal)));

    /// <summary>What one step has found in one table. The schema is null if it cannot be read.</summary>
    private sealed record TableCheck(TableSource Source, SchemaTree? Schema, IReadOnlyList<ContentError> Errors);
}
