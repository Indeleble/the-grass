using System;
using System.Collections.Generic;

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
    /// Every error found. A step that reads a table with errors is left out; the rest run.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The validators cannot be ordered: a repeated id, an unknown table or validator, or a cycle.
    /// </exception>
    public static IReadOnlyList<ContentError> Validate(
        IReadOnlyList<TableSource> tables, IReadOnlyList<ICrossValidator> validators) =>
        throw new NotImplementedException();
}
