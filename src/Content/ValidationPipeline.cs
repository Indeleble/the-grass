using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace TheGrass.Content;

/// <summary>A table to validate: its data file and the text of the schema that describes it.</summary>
/// <param name="Table">The name of the table and of the list that holds its entries in the data file.</param>
/// <param name="Data">The data file.</param>
/// <param name="SchemaFile">The name of the schema file, for its errors.</param>
/// <param name="SchemaText">The JSON Schema.</param>
public sealed record TableSource(string Table, ContentFile Data, string SchemaFile, string SchemaText);

/// <summary>The three validation steps of ADR-0007: schema, references between tables and cross checks.</summary>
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
        var ordered = InRunningOrder(validators, names);

        var checks = byName.Values.Select(table => CheckSchema(table, names)).ToList();
        var wellFormed = checks.Where(check => check.Errors.Count == 0).ToList();
        var ids = wellFormed.ToDictionary(
            check => check.Source.Table,
            check => ReferenceValidator.IdsOf(check.Source.Table, check.Source.Data),
            StringComparer.Ordinal);
        var references = wellFormed
            .Select(check => (check.Source, Errors: ReferenceValidator.Check(check.Schema!, check.Source.Data, ids).ToList()))
            .ToList();
        var fit = references.Where(table => table.Errors.Count == 0)
            .ToDictionary(table => table.Source.Table, table => table.Source.Data, StringComparer.Ordinal);

        return
        [
            .. checks.SelectMany(check => check.Errors),
            .. references.SelectMany(table => table.Errors),
            .. ordered.Where(validator => validator.Reads.All(fit.ContainsKey))
                .SelectMany(validator => validator.Validate(
                    validator.Reads.ToImmutableSortedDictionary(name => name, name => fit[name], StringComparer.Ordinal))),
        ];
    }

    private static SchemaCheck CheckSchema(TableSource table, IReadOnlySet<string> names)
    {
        if (!JsoncReader.TryRead(table.SchemaFile, table.SchemaText, out var document, out var unreadable))
        {
            return new SchemaCheck(table, null, [unreadable]);
        }

        var schema = new SchemaTree(new ContentFile(table.SchemaFile, document));
        var validator = new SchemaValidator(table.SchemaText, table.SchemaFile);
        return new SchemaCheck(table, schema,
        [
            .. ReferenceValidator.MarkErrors(schema, names),
            .. validator.Validate(table.Data.File, table.Data.Document),
        ]);
    }

    // Topological, and among those ready to run, the first by the ordinal order of the ids.
    private static List<ICrossValidator> InRunningOrder(
        IReadOnlyList<ICrossValidator> validators, IReadOnlySet<string> tables)
    {
        var pending = validators.OrderBy(validator => validator.Id, StringComparer.Ordinal).ToList();
        RejectWhatCannotBeOrdered(pending, tables);
        var ordered = new List<ICrossValidator>();
        var done = new HashSet<string>(StringComparer.Ordinal);
        while (pending.Count > 0)
        {
            var next = pending.Find(validator => validator.RunsAfter.All(done.Contains))
                ?? throw new InvalidOperationException(ErrorMessages.ValidatorCycle(CycleAmong(pending)));
            pending.Remove(next);
            ordered.Add(next);
            done.Add(next.Id);
        }

        return ordered;
    }

    private static void RejectWhatCannotBeOrdered(List<ICrossValidator> sorted, IReadOnlySet<string> tables)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var validator in sorted)
        {
            if (!ids.Add(validator.Id))
            {
                throw new InvalidOperationException(ErrorMessages.RepeatedValidator(validator.Id));
            }
        }

        foreach (var validator in sorted)
        {
            if (validator.Reads.FirstOrDefault(table => !tables.Contains(table)) is { } table)
            {
                throw new InvalidOperationException(ErrorMessages.ValidatorReadsUnknownTable(validator.Id, table));
            }

            if (validator.RunsAfter.FirstOrDefault(other => !ids.Contains(other)) is { } other)
            {
                throw new InvalidOperationException(ErrorMessages.ValidatorAfterUnknownOne(validator.Id, other));
            }
        }
    }

    /// <param name="stuck">Validators none of which can run: each waits for another of them.</param>
    /// <returns>One cycle, from its first id in ordinal order and back to it.</returns>
    private static IEnumerable<string> CycleAmong(List<ICrossValidator> stuck)
    {
        var byId = stuck.ToDictionary(validator => validator.Id, StringComparer.Ordinal);
        var path = new List<string>();

        // Following what each one waits for ends up going round.
        var id = stuck[0].Id;
        while (!path.Contains(id))
        {
            path.Add(id);
            id = byId[id].RunsAfter.Where(byId.ContainsKey).Min(StringComparer.Ordinal)!;
        }

        var cycle = path[path.IndexOf(id)..];
        var start = cycle.IndexOf(cycle.Min(StringComparer.Ordinal)!);
        return cycle.Skip(start).Concat(cycle.Take(start + 1));
    }

    /// <summary>The first step on one table.</summary>
    private sealed record SchemaCheck(TableSource Source, SchemaTree? Schema, IReadOnlyList<ContentError> Errors);
}
