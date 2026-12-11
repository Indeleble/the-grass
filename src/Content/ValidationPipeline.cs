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
/// <param name="HasEntries">
/// False for a file of loose parameters: it has no entry list and no «x-ref» can name it.
/// </param>
public sealed record TableSource(
    string Table, ContentFile? Data, string SchemaFile, string SchemaText, bool HasEntries = true)
{
    /// <summary>True for presentation data: no other file may cite it.</summary>
    internal bool IsPresentation { get; init; }

    /// <summary>The schema with the other files it reads; null if it is given alone.</summary>
    internal LinkedSchema? Linked { get; init; }

    /// <returns>The same table with a schema that needs no other file, whose lines are then of no file.</returns>
    internal TableSource SelfContained() =>
        Linked is { IsBundle: true } linked ? this with { SchemaText = linked.TextOr(SchemaText), Linked = null } : this;
}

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
        var citable = byName.Values.Where(table => table.HasEntries)
            .Select(table => table.Table)
            .ToHashSet(StringComparer.Ordinal);
        var parameterFiles = names.Except(citable).ToHashSet(StringComparer.Ordinal);
        var presentation = byName.Values.Where(table => table.IsPresentation)
            .Select(table => table.Table)
            .ToHashSet(StringComparer.Ordinal);

        // Presentation data may cite the simulation's, never the other way round (ADR-0007, Decision 11).
        var fromSimulation = new ReferenceScope(citable, parameterFiles, presentation);
        var fromPresentation = fromSimulation with { OutOfReach = new HashSet<string>() };
        var schemas = byName.Values
            .Select(table => CheckSchema(table, table.IsPresentation ? fromPresentation : fromSimulation))
            .ToList();
        var references = CheckReferences(
            [.. schemas.Where(check => check.Errors.Count == 0 && check.Source.Data is not null)]);
        var fit = references.Where(check => check.Errors.Count == 0)
            .ToDictionary(check => check.Source.Table, check => check.Source.Data!, StringComparer.Ordinal);

        return
        [
            // Two tables may read the same other file, with the same faults.
            .. schemas.SelectMany(check => check.Errors).Distinct(),
            // Nor do two tables that are lists of one file find a broken reference twice.
            .. references.SelectMany(check => check.Errors).Distinct(),
            .. CrossCheck(ordered, fit),
        ];
    }

    private static TableCheck CheckSchema(TableSource table, ReferenceScope scope)
    {
        if (!JsoncReader.TryRead(table.SchemaFile, table.SchemaText, out var document, out var unreadable))
        {
            return new TableCheck(table, null, [unreadable]);
        }

        var linked = table.Linked
            ?? SchemaLinker.Link(new ContentFile(table.SchemaFile, document), SchemaLinker.NoOtherFiles);
        if (linked.Errors.Count > 0)
        {
            return new TableCheck(table, null, linked.Errors);
        }

        var validator = new SchemaValidator(linked.TextOr(table.SchemaText), table.SchemaFile);
        if (validator.UnusableSchema is { } unusable)
        {
            // Nothing in it can be read, and its fault does not depend on the data file.
            return new TableCheck(table, null, [unusable]);
        }

        // Typing reads the same document, and asks the schema what its times are.
        table.Data?.Document.DescribeWith(linked.File);
        var schema = new SchemaTree(linked.File);
        return new TableCheck(table, schema,
        [
            .. ReferenceValidator.MarkErrors(schema, scope).Select(linked.AtSource),
            // The faults of the schema do not wait for its data file to be readable.
            .. table.Data is { } data ? DataErrors(table, validator, data) : validator.WhyUnusable,
        ]);
    }

    // The entry list is asked for only of a file its schema accepts, so that nothing is reported twice.
    private static IReadOnlyList<ContentError> DataErrors(TableSource table, SchemaValidator validator, ContentFile data)
    {
        var errors = validator.Validate(data.File, data.Document);
        return errors.Count > 0 || !table.HasEntries ? errors : [.. EntryListValidator.Check(table.Table, data)];
    }

    /// <param name="wellFormed">The tables without errors of schema: the only ones that can be read.</param>
    private static List<TableCheck> CheckReferences(IReadOnlyList<TableCheck> wellFormed)
    {
        var ids = wellFormed.Where(check => check.Source.HasEntries).ToDictionary(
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
